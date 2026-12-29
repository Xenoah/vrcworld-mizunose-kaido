using UnityEngine;
using UnityEditor;
using UdonSharp;
using UdonSharpEditor;
using System.IO;
public static class HidaSetup {
 // Optional entry point for already prepared projects. Installs only the
 // five moving-source loops, without touching unrelated WAVs or SDK settings.
 public static void InstallTrafficAudio(){
  string[] clips={"kei_engine","saloon_engine","bus_engine","road_tyre","kaido_hooves"};
  int[] samples={126720,136320,145920,105600,226560};
  string dir=Path.Combine(Mizunose.Root,"Tools","TrafficAudio05","Wav");
  const string target="Assets/Hida/Sounds/";
  for(int j=0;j<clips.Length;j++){
   string file=clips[j]+".wav",src=Path.Combine(dir,file),dst=target+file;
   if(!File.Exists(src)&&!File.Exists(dst))throw new FileNotFoundException("Generate the TrafficAudio05 loops",src);
   byte[] raw=File.ReadAllBytes(File.Exists(src)?src:dst);
   if(raw.Length!=44+samples[j]*2||System.BitConverter.ToUInt16(raw,20)!=1||
      System.BitConverter.ToUInt16(raw,22)!=1||System.BitConverter.ToInt32(raw,24)!=24000||
      System.BitConverter.ToUInt16(raw,34)!=16)
    throw new InvalidDataException("Expected mono, 24 kHz PCM16: "+file);
   if(File.Exists(dst)&&File.Exists(src)&&!System.Linq.Enumerable.SequenceEqual(raw,File.ReadAllBytes(dst)))
    throw new IOException("Existing audio differs, refusing replacement: "+dst);
  }
  Directory.CreateDirectory(target);
  for(int j=0;j<clips.Length;j++){
   string file=clips[j]+".wav",dst=target+file;
   if(!File.Exists(dst))File.Copy(Path.Combine(dir,file),dst,false);
   AssetDatabase.ImportAsset(dst,ImportAssetOptions.ForceSynchronousImport);
   var importer=AssetImporter.GetAtPath(dst) as AudioImporter;
   if(!importer)throw new InvalidDataException("No audio importer: "+dst);
   var opts=importer.defaultSampleSettings;
   if(opts.compressionFormat!=AudioCompressionFormat.PCM||opts.loadType!=AudioClipLoadType.DecompressOnLoad||
      opts.sampleRateSetting!=AudioSampleRateSetting.PreserveSampleRate||importer.forceToMono){
    opts.compressionFormat=AudioCompressionFormat.PCM;
    opts.loadType=AudioClipLoadType.DecompressOnLoad;
    opts.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
    importer.forceToMono=false;importer.defaultSampleSettings=opts;
    importer.SaveAndReimport();
   }
   AudioClip c=AssetDatabase.LoadAssetAtPath<AudioClip>(dst);
   if(!c||c.channels!=1||c.frequency!=24000||c.samples!=samples[j])
    throw new InvalidDataException("Imported clip changed: "+dst);
  }
  Debug.Log("MIZUNOSE imported 5 local traffic loops at 24 kHz");
 }
 [MenuItem("Mizunose/1. Prepare SDK and textures")]
 public static void Init(){
  PlayerSettings.colorSpace=ColorSpace.Linear;PlayerSettings.companyName="Xenoah";PlayerSettings.productName="Hida Mizunose";
  foreach(string name in new[]{"HidaLight","HidaDrive","HidaRestSeat"}){
   string p="Assets/Hida/"+name;
   if(!File.Exists(p+".cs")||File.Exists(p+".asset"))continue;
   var u=ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
   u.sourceCsScript=AssetDatabase.LoadAssetAtPath<MonoScript>(p+".cs");
   AssetDatabase.CreateAsset(u,p+".asset");
  }
  AssetDatabase.SaveAssets();UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync();
  if(UdonSharpProgramAsset.AnyUdonSharpScriptHasError())throw new System.InvalidOperationException("UdonSharp compilation failed");
  var src=Path.Combine(Mizunose.Root,"Art","Maps");
  if(!Directory.Exists(src))throw new DirectoryNotFoundException(src);
  Directory.CreateDirectory("Assets/Hida/Maps");
  foreach(var file in Directory.GetFiles(src,"*.png")){
   if(HidaMapFiles.UsesCache(Path.GetFileNameWithoutExtension(file))){HidaMapFiles.VerifyAuthoringFile(file);continue;}
   var dst=Path.Combine("Assets/Hida/Maps",Path.GetFileName(file));
   if(!File.Exists(dst)||File.GetLastWriteTimeUtc(file)>File.GetLastWriteTimeUtc(dst))File.Copy(file,dst,true);
  }
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  foreach(var f in Directory.GetFiles("Assets/Hida/Maps","*.png")){
   if(HidaMapFiles.UsesCache(Path.GetFileNameWithoutExtension(f)))continue;
   var t=(TextureImporter)AssetImporter.GetAtPath(f.Replace('\\','/'));if(!t)continue;
   bool norm=f.EndsWith("_n.png"),mask=f.EndsWith("_arh.png");
   t.textureType=norm?TextureImporterType.NormalMap:TextureImporterType.Default;
   t.npotScale=TextureImporterNPOTScale.None;
   t.sRGBTexture=!(norm||mask);t.mipmapEnabled=true;t.anisoLevel=8;t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.CompressedHQ;
   if(f.EndsWith("roomContact.png")){
    t.textureType=TextureImporterType.Default;
    var bc=t.GetPlatformTextureSettings("Standalone");
    bc.name="Standalone";bc.overridden=true;bc.format=TextureImporterFormat.BC4;
    bc.maxTextureSize=2048;bc.compressionQuality=100;t.SetPlatformTextureSettings(bc);
    t.sRGBTexture=false;t.wrapMode=TextureWrapMode.Clamp;
    t.anisoLevel=4;t.alphaSource=TextureImporterAlphaSource.None;
   }
   if(f.Contains("Tree")||f.Contains("reed")){t.alphaIsTransparency=true;t.mipMapsPreserveCoverage=true;t.alphaTestReferenceValue=.42f;t.wrapMode=TextureWrapMode.Clamp;}
   t.SaveAndReimport();
  }
  InstallTrafficAudio();
  AssetDatabase.SaveAssets();
 }
}
