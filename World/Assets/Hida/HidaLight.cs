using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HidaLight : UdonSharpBehaviour {
 public GameObject morning,festival;
 public Material skyAM,skyPM;
 public Material[] waters;
 public override void Interact(){
  bool dark=!festival.activeSelf;
  morning.SetActive(!dark);festival.SetActive(dark);
  RenderSettings.skybox=dark?skyPM:skyAM;
  RenderSettings.fogColor=dark?new Color(.104f,.149f,.229f):new Color(.632f,.716f,.776f);
  RenderSettings.ambientSkyColor=dark?new Color(.191f,.261f,.383f):new Color(.73f,.8f,.92f);
  RenderSettings.ambientEquatorColor=dark?new Color(.131f,.174f,.262f):new Color(.56f,.57f,.59f);
  RenderSettings.ambientGroundColor=dark?new Color(.073f,.072f,.109f):new Color(.37f,.33f,.28f);
  for(int j=0;j<waters.Length;j++)waters[j].SetFloat("_Night",dark?1:0);
 }
}
