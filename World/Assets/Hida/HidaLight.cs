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
  RenderSettings.fogColor=dark?new Color(.045f,.075f,.147f):new Color(.69f,.78f,.81f);
  RenderSettings.ambientSkyColor=dark?new Color(.16f,.21f,.32f):new Color(.73f,.8f,.92f);
  RenderSettings.ambientEquatorColor=dark?new Color(.092f,.135f,.23f):new Color(.56f,.57f,.59f);
  RenderSettings.ambientGroundColor=dark?new Color(.05f,.043f,.1f):new Color(.37f,.33f,.28f);
  for(int j=0;j<waters.Length;j++)waters[j].SetFloat("_Night",dark?1:0);
 }
}
