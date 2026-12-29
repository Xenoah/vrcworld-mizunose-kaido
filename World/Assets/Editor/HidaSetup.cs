using UnityEngine;
using UnityEditor;
using UdonSharp;
using UdonSharpEditor;
using System.IO;
public static class HidaSetup {
 [MenuItem("Mizunose/1. Prepare SDK and textures")]
 public static void Init(){
  PlayerSettings.colorSpace=ColorSpace.Linear;PlayerSettings.companyName="Xenoah";PlayerSettings.productName="Hida Mizunose";
  foreach(string name in new[]{"HidaLight","HidaDrive"}){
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
   var dst=Path.Combine("Assets/Hida/Maps",Path.GetFileName(file));
   if(!File.Exists(dst)||File.GetLastWriteTimeUtc(file)>File.GetLastWriteTimeUtc(dst))File.Copy(file,dst,true);
  }
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  foreach(var f in Directory.GetFiles("Assets/Hida/Maps","*.png")){
   var t=(TextureImporter)AssetImporter.GetAtPath(f.Replace('\\','/'));if(!t)continue;
   bool norm=f.EndsWith("_n.png"),mask=f.EndsWith("_arh.png");
   t.textureType=norm?TextureImporterType.NormalMap:TextureImporterType.Default;
   t.npotScale=TextureImporterNPOTScale.None;
   t.sRGBTexture=!(norm||mask);t.mipmapEnabled=true;t.anisoLevel=8;t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.CompressedHQ;
   if(f.Contains("Tree")||f.Contains("reed")){t.alphaIsTransparency=true;t.mipMapsPreserveCoverage=true;t.alphaTestReferenceValue=.42f;t.wrapMode=TextureWrapMode.Clamp;}
   t.SaveAndReimport();
  }
  AssetDatabase.SaveAssets();
 }
}
