// Windows standalone PC only. The editable PNGs are in Art/Maps.
// Verified compact data contains the actual GPU mip chain and sRGB flags,
// so an already generated scene does not require the authoring workspace.
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class HidaMapFiles
{
    const string Dir="Assets/Hida/Maps/";
    static string Packed(string stem)=>Dir+stem+".hidatex";
    public static bool UsesCache(string stem){
        bool exists=File.Exists(Packed(stem));
        if(exists && File.Exists(Dir+stem+".png"))
            throw new InvalidDataException("Both compact and editable copy in Assets for "+stem);
        return exists;
    }

    public static Texture2D Load(string stem){
        string path=UsesCache(stem)?Packed(stem):Dir+stem+".png";
        var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!t)throw new InvalidDataException("Missing required map "+path);
        return t;
    }

    public static void VerifyAuthoringFile(string file){
        string stem=Path.GetFileNameWithoutExtension(file);
        if(!UsesCache(stem))return;
        string index=Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName,
                                   "Source","PBR05.tsv");
        if(!File.Exists(index))throw new FileNotFoundException("Provide Source/PBR05.tsv",index);
        foreach(string line in File.ReadLines(index)){
            var row=line.Split('\t');
            if(row.Length!=6||row[0]!=stem)continue;
            if(HidaMipImporter.Digest(File.ReadAllBytes(file))!=row[1] ||
               HidaMipImporter.Digest(File.ReadAllBytes(Packed(stem)))!=row[2])
                throw new InvalidDataException("Repack altered maps from original first "+stem);
            var t=Load(stem);
            if(!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(t,out string guid,out long id)
               || row[3]!=Packed(stem) || row[4]!=guid || row[5]!=id.ToString())
                throw new InvalidDataException("Wrong texture reference "+stem);
            return;
        }
        throw new InvalidDataException("Unknown compact map "+stem);
    }
}
#endif
