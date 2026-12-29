// Editor-only trial for imported BC7 / RGBA32 mip chains, Windows D3D11.
// Nothing is written by this importer except Unity's own import result.
// Source PNGs and their metadata remain authoritative; this is a cache.
#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

[ScriptedImporter(1,"hidatex")]
public sealed class HidaMipImporter : ScriptedImporter
{
    const int Magic=0x31425448; // HTB1
    const int Limit=24*1024*1024;
    [Serializable] public sealed class Meta
    {
        public int width,height,count,format,gfx,usage,filter,wrapU,wrapV,wrapW,aniso;
        public bool srgb,ignoreLimit,readable,alphaTransparency,coverage;
        public float bias,cutoff;
        public string name,role,guid,hash,editor;
    }

    public static string Digest(byte[] data){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");
    }

    static int Unit(Meta m){
        if(m.format==(int)TextureFormat.BC7)return 16;
        if(m.format==(int)TextureFormat.RGBA32)return 4;
        throw new InvalidDataException("Only imported BC7 and RGBA32 are in scope");
    }
    public static int MipBytes(Meta m,int level){
        int w=Math.Max(1,m.width>>level),h=Math.Max(1,m.height>>level);
        return Unit(m)==16 ? ((w+3)/4)*((h+3)/4)*16 : w*h*4;
    }
    static int FullLevels(int w,int h){
        int n=0;
        for(int x=Math.Max(w,h);x>0;x>>=1)n++;
        return n;
    }
    public static int PayloadSize(Meta m){
        if(m==null||m.width<=0||m.height<=0||m.width>2048||m.height>2048||
           m.count!=FullLevels(m.width,m.height))
            throw new InvalidDataException("Invalid size or incomplete mips");
        int n=0;
        for(int i=0;i<m.count;i++)n+=MipBytes(m,i);
        return n;
    }
    public static byte[] Encode(Meta m,byte[] raw){
        if(raw.Length!=PayloadSize(m))throw new InvalidDataException("Unexpected byte count");
        int bytes=Unit(m),blocks=raw.Length/bytes;
        // Store corresponding bytes from successive BC blocks together.
        // The inverse permutation restores every bit; no transcoding.
        var shuffled=new byte[raw.Length];
        for(int k=0;k<bytes;k++){
            int start=k*blocks;
            for(int i=0;i<blocks;i++)shuffled[start+i]=raw[i*bytes+k];
        }
        byte[] header=Encoding.UTF8.GetBytes(JsonUtility.ToJson(m));
        using(var stream=new MemoryStream()){
            using(var w=new BinaryWriter(stream,Encoding.UTF8,true)){
                w.Write(Magic);w.Write(header.Length);w.Write(header);
            }
            using(var z=new DeflateStream(stream,System.IO.Compression.CompressionLevel.Optimal,true))
                z.Write(shuffled,0,shuffled.Length);
            return stream.ToArray();
        }
    }
    public static byte[] Decode(byte[] cache,out Meta m){
        if(cache.Length>Limit)throw new InvalidDataException("Oversize HTB1 file");
        using(var stream=new MemoryStream(cache,false))
        using(var b=new BinaryReader(stream,Encoding.UTF8,true)){
            if(b.ReadInt32()!=Magic)throw new InvalidDataException("Not HTB1");
            int h=b.ReadInt32();
            if(h<2||h>4096||h+8>=cache.Length)throw new InvalidDataException("Invalid header");
            m=JsonUtility.FromJson<Meta>(Encoding.UTF8.GetString(b.ReadBytes(h)));
            int n=PayloadSize(m),bytes=Unit(m),blocks=n/bytes;
            var shuffled=new byte[n];
            using(var z=new DeflateStream(stream,CompressionMode.Decompress)){
                int got=0;
                while(got<n){
                    int size=z.Read(shuffled,got,n-got);
                    if(size<=0)throw new EndOfStreamException("Truncated texture payload");
                    got+=size;
                }
                if(z.ReadByte()!=-1)throw new InvalidDataException("Trailing data");
            }
            var raw=new byte[n];
            for(int k=0;k<bytes;k++){
                int start=k*blocks;
                for(int i=0;i<blocks;i++)raw[i*bytes+k]=shuffled[start+i];
            }
            if(Digest(raw)!=m.hash)throw new InvalidDataException("Mip payload checksum mismatch");
            return raw;
        }
    }

    public static Texture2D Restore(Meta m,byte[] raw){
        if(m.editor!=Application.unityVersion||m.editor!="2022.3.22f1"||
           PayloadSize(m)!=raw.Length||Digest(raw)!=m.hash)
            throw new InvalidDataException("Editor version or data mismatch");
        var fmt=(TextureFormat)m.format;
        if(!SystemInfo.SupportsTextureFormat(fmt))throw new NotSupportedException(fmt.ToString());
        var t=new Texture2D(m.width,m.height,fmt,m.count,!m.srgb);
        try{
            t.name=m.name;
            t.alphaIsTransparency=m.alphaTransparency;
            t.filterMode=(FilterMode)m.filter;t.anisoLevel=m.aniso;t.mipMapBias=m.bias;
            t.wrapModeU=(TextureWrapMode)m.wrapU;t.wrapModeV=(TextureWrapMode)m.wrapV;t.wrapModeW=(TextureWrapMode)m.wrapW;
            if(t.ignoreMipmapLimit!=m.ignoreLimit)t.ignoreMipmapLimit=m.ignoreLimit;
            // Normal-map usage comes from the imported native representation.
            // If the flag is not exposed for this version, fail closed. Only
            // the newly constructed transient texture may be modified here.
            if(m.usage!=0){
                using(var obj=new SerializedObject(t)){
                    var usage=obj.FindProperty("m_LightmapFormat");
                    if(usage==null)throw new NotSupportedException("Missing texture usage field");
                    usage.intValue=m.usage;
                    obj.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            t.LoadRawTextureData(raw);
            if(t.mipmapCount!=m.count || (int)t.graphicsFormat!=m.gfx || t.isDataSRGB!=m.srgb ||
               Digest(t.GetRawTextureData())!=m.hash)
                throw new InvalidDataException("Pre-upload contents or colour format mismatch");
            t.Apply(false,!m.readable);
            return t;
        }catch{
            UnityEngine.Object.DestroyImmediate(t);
            throw;
        }
    }

    public override void OnImportAsset(AssetImportContext context){
        if(context.selectedBuildTarget!=BuildTarget.StandaloneWindows64)
            throw new NotSupportedException("PC standalone only");
        if(new FileInfo(context.assetPath).Length>Limit)throw new InvalidDataException("Oversize file");
        var bytes=Decode(File.ReadAllBytes(context.assetPath),out var m);
        var t=Restore(m,bytes);
        context.AddObjectToAsset("mips",t);
        context.SetMainObject(t);
    }
}
#endif
