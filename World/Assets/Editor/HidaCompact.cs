// Compact complete float data while preserving all Unity .meta GUIDs.
using System;
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Text;
using System.Linq;
public static class HidaCompact {
 static long Size(string[] paths)=>paths.Sum(p=>new FileInfo(p).Length);
 static long Total()=>Size(Directory.GetFiles("Assets","*",SearchOption.AllDirectories));
 [MenuItem("Mizunose/5. Store generated geometry and motion in binary")]
 public static void Run(){
  var roots=new[]{"Generated","People","Horse","Motors","Atmosphere"};
  var groups=roots.Select(r=>Directory.GetFiles("Assets/Hida/"+r,"*",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')).Where(p=>p.EndsWith(".asset")||p.EndsWith(".anim")).OrderBy(p=>p).ToArray()).ToArray();
  var files=groups.SelectMany(g=>g).ToArray();
  if(files.Length<700)throw new Exception("Generate geometry first");
  var mode=EditorSettings.serializationMode;
  if(mode==SerializationMode.ForceBinary)throw new Exception("Run with standard project text settings");
  AssetDatabase.SaveAssets();
  var ids=files.Select(p=>AssetDatabase.AssetPathToGUID(p)).ToArray();
  var total=Total();var before=groups.Select(Size).ToArray();
  try{
   EditorSettings.serializationMode=SerializationMode.ForceBinary;
   AssetDatabase.ForceReserializeAssets(files,ForceReserializeAssetsOptions.ReserializeAssets);
   AssetDatabase.SaveAssets();
  }finally{
   EditorSettings.serializationMode=SerializationMode.Mixed; // Maintain the binary data and allow authored YAML to remain readable.
  }
  if(!files.Select(p=>AssetDatabase.AssetPathToGUID(p)).SequenceEqual(ids))throw new Exception("Unexpected asset identity change");
  var log=new StringBuilder("group,files,before_B,after_B\n");
  for(int i=0;i<groups.Length;i++)log.AppendLine($"{roots[i]},{groups[i].Length},{before[i]},{Size(groups[i])}");
  log.AppendLine($"Assets,,{total},{Total()}");
  File.WriteAllText(Path.Combine(Mizunose.Root,"Reports","Unity-size.csv"),log.ToString());
  Debug.Log("MIZUNOSE binary archive\n"+log.ToString());
 }
}