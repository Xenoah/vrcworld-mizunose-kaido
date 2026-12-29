from pathlib import Path
import hashlib,json
base=Path(__file__).resolve().parents[2]
notes=base/'Reports'/'delta06.json';di=json.loads(notes.read_text())
def apply(name,before,after):
 p=base/name
 def sha(x):return hashlib.sha256(x).hexdigest()
 raw=p.read_bytes()
 assert sha(raw)==di[name][1]
 a=before.encode();b=after.encode()
 if b'\r\n' in raw:a=a.replace(b'\n',b'\r\n');b=b.replace(b'\n',b'\r\n')
 assert raw.count(a)==1
 out=raw.replace(a,b);p.write_bytes(out);di[name][1]=sha(out)
 notes.write_text(json.dumps(di,indent=1))
apply('World/Assets/Editor/HidaSetup.cs',"    t.textureType=TextureImporterType.SingleChannel;\n    t.singleChannelComponent=TextureImporterSingleChannelComponent.Red;","    t.textureType=TextureImporterType.Default;\n    var bc=t.GetPlatformTextureSettings(\"Standalone\");\n    bc.name=\"Standalone\";bc.overridden=true;bc.format=TextureImporterFormat.BC4;\n    bc.maxTextureSize=2048;bc.compressionQuality=100;t.SetPlatformTextureSettings(bc);")