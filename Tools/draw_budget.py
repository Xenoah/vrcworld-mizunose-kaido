"""Static district mesh budget for the Unity importer. Run python Tools/draw_budget.py.

Reads the mesh stream once, without instantiating geo.Scene or touching Unity.
Requires NumPy. The only output is Reports/draw_budget.json.
"""
from pathlib import Path
import collections
import hashlib
import json
import math
import re
import struct
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
EDITORS = ROOT / "World/Assets/Editor"
BINARY = ROOT / "Source/district.bin"
LAYOUT = ROOT / "Source/layout.json"
LOADER = EDITORS / "Mizunose.cs"
PALETTE = EDITORS / "HidaPalette.cs"
CAMERA = EDITORS / "HidaReview.cs"
OUTPUT = ROOT / "Reports/draw_budget.json"
ASPECT = 16 / 9
LOD_BIAS = 1.0
CHANNELS = dict(position=12, uv0=8, color32=4, normal=12, tangent=16)


def match(pattern, source):
    found = re.search(pattern, source, re.S)
    if not found:
        raise ValueError("Recheck the Unity importer. Unrecognized rule: " + pattern)
    return found.group(1)


def importer_rules():
    src = LOADER.read_text(encoding='utf-8-sig')
    color = PALETTE.read_text(encoding='utf-8-sig')
    review = CAMERA.read_text(encoding='utf-8-sig')
    for marker in ("mesh.SetColors(colors)", "mesh.RecalculateTangents()",
                   "groups.TryGetValue(mat", "p[2]==p[3]", "(flags&2)>0", "group.RecalculateBounds()"):
        if marker not in src:
            raise ValueError("Unity mesh schema changed. Check " + marker)
    bits = int(match(r"indexFormat=pos.Count>(\d+)", src))
    arrays = re.findall(r"new\[\]\{([^}]+)\}", match(r"var sizes=(.*?);", src))
    if len(arrays) != 3:
        raise ValueError("Unexpected LOD thresholds")
    levels = {name: [float(v.strip().rstrip("f")) for v in row.split(",")]
              for name, row in zip(("Interior", "Stall", "default"), arrays)}
    sets = {}
    for group, prefix in [("Pbr", "Surface_"), ("Sign", "Sign_"), ("Foliage", "Canopy_")]:
        keys = match(r"\b" + group + r"=new HashSet<string>\{([^}]+)\}", color)
        for key in re.findall(r'"([^"]+)"', keys):
            sets[key] = prefix + key
    alias = {}
    choices = match(r"switch\(key\)\{(.*?)default:", color)
    for cases, target in re.findall(r'((?:case\s+"[^"]+":\s*)+)return\s+"([^"]+)"', choices):
        for key in re.findall(r'case\s+"([^"]+)"', cases):
            alias[key] = target
    for key, target in alias.items():
        sets[key] = sets[target]
    for key in re.findall('k=="([^"]+)"', match(r'if\((.*?)\)\s*\{\s*if\(!water.TryGetValue', src)):
        sets[key] = "Water_" + key
    sets["asphalt"] = "Kaido"
    if not all(sets.get(key) == "Water_" + key for key in ("lake", "brook", "flow")):
        raise ValueError("Water material mapping changed")
    clip = [float(match(r"c\." + name + r"ClipPlane=([.\d]+)", review)) for name in ("near", "far")]
    return bits, levels, sets, clip


def region(label):
    for key in ("Edo_Gardens", "Street_Fronts", "Street_Utilities", "Street_LakesideStop"):
        if label.startswith(key):
            return key
    if label.startswith(("Town_soba_", "Town_craft_", "Town_cafe_", "Town_inn_")):
        return "Town_Public"
    return re.split(r"[_\d-]", label)[0]


def parse_meshes(cutoff, materials, rules):
    """One mesh per binary record, one submesh per distinct material for that record."""
    meshes = []
    aliases = {}
    def read_name(stream):
        size, = struct.unpack("<i", stream.read(4))
        if not 0 < size <= 255:
            raise ValueError("Invalid mesh/part label")
        return stream.read(size).decode('utf8')
    with BINARY.open('rb') as stream:
        while stream.peek(1):
            name = read_name(stream)
            tier, flags, part_count = struct.unpack("<iii", stream.read(12))
            entry = dict(name=name, region=region(name), tier=tier, flags=flags,
                         parts=part_count, vertices=0, faces=0, triangles=0,
                         mats=collections.Counter(), inputs=collections.Counter(),
                         trees=0, tree_cards=0)
            lower = np.full(3, np.inf)
            upper = -lower
            for _ in range(part_count):
                key = read_name(stream)
                mat = materials.get(key, "Solid")
                aliases[key] = mat
                count, = struct.unpack("<i", stream.read(4))
                if count <= 0:
                    raise ValueError("Empty mesh part in " + name)
                # Four records of little-endian XYZUV per face.
                p = np.fromfile(stream, dtype="<f4", count=count * 20).reshape(count, 4, 5)
                if flags==0 and entry["region"] in ("Woods","TerracedBeds"):
                    proxy_part(entry, key, p[:, :, :3], mat, rules)
                if not np.isfinite(p).all():
                    raise ValueError("Non-finite coordinate in " + name)
                xyz = p[:, :, :3]
                diff = xyz[:, 2] - xyz[:, 3]
                # Unity Vector3 == uses squared-distance tolerance.
                ntri = int(np.count_nonzero((diff * diff).sum(axis=1) < 9.99999944e-11))
                t = 2 * count - ntri
                entry["faces"] += count
                entry["vertices"] += 4 * count - ntri
                entry["triangles"] += t
                entry["mats"][mat] += t
                entry["inputs"][key] += t
                lower = np.minimum(lower, xyz.min(axis=(0, 1)))
                upper = np.maximum(upper, xyz.max(axis=(0, 1)))
                if name.startswith("Woods_") and key in ("cedarTree", "oakTree"):
                    entry["tree_cards"] += count
            if entry["tree_cards"]:
                # district.py emits two cards per tree, plus one extra for each
                # seven-sided cylinder (28 triangles) used as a nearby trunk.
                trunks, remainder = divmod(entry["inputs"]["bark"], 28)
                anchors, odd = divmod(entry["tree_cards"] - trunks, 2)
                if remainder or odd or anchors < 0:
                    raise ValueError("Recheck tree topology in district.py")
                entry["trees"] = anchors
            entry["index_width"] = 4 if entry["vertices"] > cutoff else 2
            entry["index_bytes"] = entry["triangles"] * 3 * entry["index_width"]
            entry["submeshes"] = len(entry["mats"])
            entry["lo"], entry["hi"] = lower, upper
            entry["center"] = (lower + upper) / 2
            entry["extents"] = (upper - lower) / 2
            meshes.append(entry)
    return meshes, dict(sorted(aliases.items()))


def lod_groups(meshes, levels):
    ids = collections.defaultdict(list)
    for i, m in enumerate(meshes):
        if m["flags"] & 2:
            ids[m["name"]].append(i)
    groups = []
    for name, indices in ids.items():
        lo = np.min([meshes[i]["lo"] for i in indices], axis=0)
        hi = np.max([meshes[i]["hi"] for i in indices], axis=0)
        key = next((s for s in ("Interior", "Stall") if name.startswith(s)), "default")
        thresholds = levels[key][:len(indices)]
        if len(indices) != len(thresholds) or [meshes[i]["tier"] for i in indices] != list(range(len(indices))):
            raise ValueError("Missing or out-of-order LODs in " + name)
        groups.append((indices, (lo + hi) / 2, float(max(hi - lo)), thresholds))
    return groups


def unit(x):
    mag = np.linalg.norm(x)
    if mag < 1e-8:
        raise ValueError("Degenerate camera basis")
    return x / mag


def project(meshes, lods, shot, clip):
    """AABB support point against six perspective half-spaces and single-level LOD."""
    eye = np.array(shot["eye"], dtype=float)
    f = unit(np.array(shot["target"]) - eye)
    x = unit(np.cross([0., 1., 0.], f))
    y = np.cross(f, x)
    half_v = math.tan(math.radians(shot["fov"]) * .5)
    half_h = ASPECT * half_v
    planes = np.stack((f, -f, f*half_h+x, f*half_h-x, f*half_v+y, f*half_v-y))
    offsets = np.array([-clip[0], clip[1], 0, 0, 0, 0])
    centers = np.stack([m["center"] for m in meshes]) - eye
    extents = np.stack([m["extents"] for m in meshes])
    inside = ((centers @ planes.T + extents @ np.abs(planes.T) + offsets) >= -1e-7).all(axis=1)
    nearest = np.linalg.norm(np.maximum(np.abs(centers)-extents, 0), axis=1)
    selected = np.ones(len(meshes), dtype=bool)
    culled = 0
    for indices, center, size, thresholds in lods:
        relative = size * LOD_BIAS / (2 * half_v * max(.0001, np.linalg.norm(center-eye)))
        selected[indices] = False
        use = next((idx for idx, limit in zip(indices, thresholds) if relative >= limit), None)
        if use is not None:
            selected[use] = True
        elif inside[indices].any():
            culled += 1
    chosen = np.flatnonzero(inside & selected)
    return [(meshes[i], float(nearest[i])) for i in chosen], culled


def summary(items):
    result = {name: sum(m[name] for m in items)
              for name in ("parts", "faces", "vertices", "triangles", "submeshes", "index_bytes")}
    result["renderers"] = len(items)
    result["uint32_renderers"] = sum(m["index_width"] == 4 for m in items)
    result["distinct_materials"] = len({key for m in items for key in m["mats"]})
    result["vertex_channel_bytes"] = {k: result["vertices"] * size for k, size in CHANNELS.items()}
    result["mesh_payload_bytes"] = sum(result["vertex_channel_bytes"].values()) + result["index_bytes"]
    return result


def breakdown(items):
    bins = collections.defaultdict(list)
    for m in items:
        bins[m["region"]].append(m)
    return {group: dict(renderers=len(part),
                        triangles=sum(m["triangles"] for m in part),
                        submeshes=sum(m["submeshes"] for m in part))
            for group, part in sorted(bins.items(), key=lambda item:-sum(m["triangles"] for m in item[1]))}


def materials_by_cost(items):
    table = collections.defaultdict(lambda:dict(submeshes=0, triangles=0))
    for m in items:
        for key, t in m["mats"].items():
            table[key]["submeshes"] += 1
            table[key]["triangles"] += t
    return dict(sorted(table.items(), key=lambda row: -row[1]["triangles"]))

def decoration_rules():
    src = LOADER.read_text(encoding="utf-8-sig")
    rules = match(r"static float DecorationRange\(string label\)\{(.*?)return 0;", src)
    ranges = {key: float(n) for key, n in re.findall(
        r'if\(label\.StartsWith\("([^"]+)"\)\)return ([.\d]+)f;', rules)}
    heights = {key: float(match(name+r"=([.\d]+)f", src)) for key,name in
               (("cedarTree","CedarMinHeight"),("oakTree","OakMinHeight"))}
    fov = float(match(r"DetailFov=([.\d]+)f", src))
    for expression in ('flags==0?DecorationRange(label):0f', 'key=="green"||key=="leaves"',
                       'distance+bounds.extents.magnitude', 'new LOD(0f,new Renderer[]{far})'):
        if expression not in src:
            raise ValueError("Recheck the extra distance LOD model: "+expression)
    return dict(ranges_m=ranges, reference_fov=fov, minimum_card_heights_m=heights)


def proxy_part(record, key, xyz, material, rules):
    if record["region"]=="Woods":
        if key=="bark":
            return
        threshold=rules["minimum_card_heights_m"].get(key)
        if threshold is not None:
            xyz=xyz[(xyz[:,1,1]-xyz[:,0,1])>=threshold]
    elif key in ("green","leaves"):
        return
    if not len(xyz):
        return
    # The importer copies complete source faces, preserving their vertex format.
    proxy=record.setdefault("proxy",dict(name=record["name"]+"_Far",region=record["region"],
        tier=1,flags=0,faces=0,triangles=0,vertices=0,parts=0,mats=collections.Counter(),
        lo=np.full(3,np.inf),hi=np.full(3,-np.inf),trees=0,tree_cards=0))
    diff=xyz[:,2]-xyz[:,3]
    count=len(xyz)
    tris=2*count-int(np.count_nonzero((diff*diff).sum(axis=1)<9.99999944e-11))
    proxy["parts"]+=1
    proxy["faces"]+=count
    proxy["vertices"]+=2*count+tris
    proxy["triangles"]+=tris
    proxy["mats"][material]+=tris
    proxy["lo"]=np.minimum(proxy["lo"],xyz.min(axis=(0,1)))
    proxy["hi"]=np.maximum(proxy["hi"],xyz.max(axis=(0,1)))
    if key in ("cedarTree","oakTree"):
        proxy["tree_cards"]+=count


def add_decorations(original, original_lods, cutoff, rules):
    meshes=list(original)
    lods=list(original_lods)
    counts=collections.Counter()
    for i,base in enumerate(original):
        if base["flags"]!=0:
            continue
        distance=next((v for prefix,v in rules["ranges_m"].items() if base["name"].startswith(prefix)),0)
        if not distance:
            continue
        ids=[i]
        if base["region"] in ("Woods","TerracedBeds"):
            if "proxy" not in base:
                continue
            proxy=base["proxy"]
            proxy["center"]=(proxy["lo"]+proxy["hi"])/2
            proxy["extents"]=(proxy["hi"]-proxy["lo"])/2
            proxy["index_width"]=4 if proxy["vertices"]>cutoff else 2
            proxy["index_bytes"]=proxy["triangles"]*3*proxy["index_width"]
            proxy["submeshes"]=len(proxy["mats"])
            assert proxy["triangles"]<=base["triangles"]
            assert np.all(proxy["lo"]>=base["lo"]) and np.all(proxy["hi"]<=base["hi"])
            ids.append(len(meshes))
            meshes.append(proxy)
        size=max(base["hi"]-base["lo"])
        radius=np.linalg.norm(base["extents"])
        transition=size/(2*math.tan(math.radians(rules["reference_fov"])*.5)*(distance+radius))
        limits=[min(.95,max(.0001,float(transition)))]
        if len(ids)>1:
            limits.append(0.)
        lods.append((ids,base["center"],size,limits))
        counts[base["region"]]+=1
    return meshes,lods,dict(counts)


def delta(before, after):
    return {k:before.get(k,0)-after.get(k,0) for k in ("renderers","triangles","submeshes")}


def compare(views, baseline):
    impacts=collections.defaultdict(collections.Counter)
    for new,old in zip(views,baseline):
        assert new["camera"]==old["camera"]
        new["baseline_before_detail_lods"]={k:old[k] for k in
            ("renderers","triangles","vertices","parts","submeshes","mesh_payload_bytes")}
        change=delta(old,new)
        assert min(change.values())>=0
        new["estimated_reduction"]=dict(change,mesh_payload_bytes=old["mesh_payload_bytes"]-new["mesh_payload_bytes"])
        new["reduction_by_region"]={}
        for region,previous in old["by_region"].items():
            decrease=delta(previous,new["by_region"].get(region,{}))
            if any(decrease.values()):
                assert region in ("Hamlet","Street_Fronts","Edo_Gardens","Woods","TerracedBeds","Verge")
                new["reduction_by_region"][region]=decrease
                impacts[region].update(decrease)
                impacts[region]["views_affected"]+=1
    return {region:dict(views_affected=metrics["views_affected"],
                        mean_triangles_saved=round(metrics["triangles"]/len(views),1),
                        mean_submeshes_saved=round(metrics["submeshes"]/len(views),1))
            for region,metrics in sorted(impacts.items(),key=lambda kv:-kv[1]["triangles"])}


def view(meshes, groups, shot, clip):
    visible, excluded = project(meshes, groups, shot, clip)
    items = [m for m, _ in visible]
    order = sorted(visible, key=lambda pair:-pair[0]["triangles"])[:5]
    tiers = collections.Counter("L%d"%m["tier"] if m["flags"] & 2 else ("far_proxy" if m["name"].endswith("_Far") else "source") for m in items)
    return dict(camera=shot, **summary(items), candidate_tiers=dict(tiers),
                groups_below_last_lod_in_frustum=excluded,
                by_region=breakdown(items), by_material=materials_by_cost(items),
                heaviest=[dict(name=m["name"], tier=m["tier"], triangles=m["triangles"],
                               submeshes=m["submeshes"], nearest_aabb_m=round(d,2)) for m,d in order])


def ranked(views, key):
    top = max(views, key=lambda v:v[key])
    totals = sorted(v[key] for v in views)
    return dict(peak=top[key], peak_view=top["camera"]["name"], mean=round(sum(totals)/len(views),1),
                median=float(np.median(totals)), min=min(totals))


def provenance(path):
    h=hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda:f.read(1024**2), b""):
            h.update(chunk)
    return dict(bytes=path.stat().st_size, sha256=h.hexdigest())


def main():
    limit, levels, materials, clip = importer_rules()
    rules = decoration_rules()
    original, remap = parse_meshes(limit, materials, rules)
    authored = lod_groups(original, levels)
    meshes, groups, counts = add_decorations(original, authored, limit, rules)
    plan = json.loads(LAYOUT.read_text(encoding='utf-8-sig'))
    baseline = [view(original, authored, shot, clip) for shot in plan["shots"]]
    views = [view(meshes, groups, shot, clip) for shot in plan["shots"]]
    changes = compare(views, baseline)
    assert len({v["camera"]["name"] for v in views}) == len(views)
    assert all(v["renderers"] == sum(v["candidate_tiers"].values()) for v in views)
    assert all(v["triangles"] == sum(m["triangles"] for m in v["by_material"].values()) for v in views)
    areas = {}
    for key in breakdown(meshes):
        rows = [v["by_region"].get(key, {}) for v in views]
        areas[key] = dict(views_present=sum(bool(row) for row in rows),
            mean_triangles=round(sum(row.get("triangles",0) for row in rows)/len(rows),1),
            mean_submeshes=round(sum(row.get("submeshes",0) for row in rows)/len(rows),1))
    result = {
        "scope": "Static district.bin geometry with generated Unity detail LODs. Estimates are per camera before static batching.",
        "limitations": [
            "No Unity execution, timings, frame rate or GPU memory measurement.",
            "Single perspective eye. AABB tests include geometry behind walls, roofs and ridgelines, and all submeshes of a selected renderer.",
            "Excludes skinned characters, traffic, switches, atmospheric layers, UI, shadow and lighting passes, stereo duplication and alpha overdraw.",
            "Byte totals assume the importer's uncompressed attribute streams and index width. Exclude native object overhead, textures, resident CPU copies, colliders and batching copies.",
            "Per-camera byte counts are the payload of candidate meshes. They do not represent memory released when a renderer is culled.",
            "Before and after use the same source geometry and cameras. Only the additional distance LODs in Mizunose.cs differ. Check transitions and cutout overdraw in VR.",
            "Means weight every stored camera equally, including repeated day/night viewpoints."
        ],
        "inputs": {str(p.relative_to(ROOT)):provenance(p) for p in (BINARY,LAYOUT,LOADER,PALETTE,CAMERA)},
        "assumptions": dict(aspect="16:9", vertical_fov="layout.json shot.fov degrees", near_m=clip[0], far_m=clip[1],
                            lod_bias=LOD_BIAS, lod_thresholds=levels,
                            lod_rule="Longest side of union AABB / (2 * camera-to-center distance * tan(vertical FOV / 2)). First matching tier, otherwise culled.",
                            frustum="Six inward planes, support radius of each renderer world AABB. No occlusion or backface test.",
                            vertex_bytes=CHANNELS, uint32_if_vertex_count_exceeds=limit,
                            parts="Source material-key records", submeshes="One per material within a renderer after alias and vertex-colour merging."),
        "implemented_detail_lods":dict(rules, lod_groups_by_region=counts,
            rule="At reference FOV and bias 1, transition beyond the chosen distance plus the bound radius, measured from the AABB center. Other FOVs use the normal relative-height test.",
            woods="Keep paired cards of tall trees. Drop small trees and trunk cylinders at distance. Preserve colliders.",
            fields="Keep soil and stone edges. Tint rows green in the far mesh, omitting individual plants.",
            others="Cull only decorative hamlet additions, storefront props, Edo gardens, reeds and small bank stones beyond their bands."),
        "before_extra_lods":dict(camera_count=len(baseline), **{metric:ranked(baseline,metric) for metric in
                       ("renderers","submeshes","triangles","mesh_payload_bytes")}),
        "source_assets":dict(**summary(original),lod_group_count=len(authored),tree_cards=sum(m["tree_cards"] for m in original)),
        "material_groups":remap,
        "hamlet_aabbs_m":{m["name"]:dict(min_xyz=m["lo"].round(2).tolist(), max_xyz=m["hi"].round(2).tolist()) for m in meshes if m["region"]=="Hamlet"},
        "all_mesh_assets":dict(**summary(meshes),lod_group_count=len(groups),by_region=breakdown(meshes),
                               by_material=materials_by_cost(meshes),tree_cards=sum(m["tree_cards"] for m in meshes),
                               estimated_tree_anchors=sum(m["trees"] for m in meshes)),
        "overview":dict(camera_count=len(views), **{metric:ranked(views,metric) for metric in
                       ("renderers","submeshes","triangles","mesh_payload_bytes")}),
        "average_by_region":dict(sorted(areas.items(),key=lambda item:-item[1]["mean_triangles"])),
        "implemented_reductions_by_region":changes,
        "views":views,
    }
    OUTPUT.write_text(json.dumps(result,indent=2,ensure_ascii=False,allow_nan=False)+"\n",encoding="utf8")
    print(json.dumps(result["overview"],ensure_ascii=False,indent=2))
    print(OUTPUT)


if __name__=="__main__":
    main()

