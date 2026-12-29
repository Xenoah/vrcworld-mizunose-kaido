// Independent branches from the public street to a counter and a second feature.
// L0 walkability data from Tools/RoomAccess06/routes.json, study06 only.
using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
public static class HidaGuestPaths {
 public sealed class Branch{
  public string id,kind;
  public Vector3[] interior;
  public string name=>"guest_"+kind+"_"+id;
  public Branch(string key,string label,Vector3[] points){id=key;kind=label;interior=points;}
  public Vector3[] Points(Mizunose.Plan plan){
   var route=plan.Path("entry_"+id);
   if(route.Length!=37||interior.Length<4)throw new InvalidOperationException("Doorway changed "+id);
   var pts=route.Take(21).ToList();
   var link=Vector3.ProjectOnPlane(interior[0]-pts.Last(),Vector3.up).magnitude;
   if(link<.14f||link>.20f)throw new InvalidOperationException("Entrance frame changed "+id+" "+link);
   foreach(Vector3 end in interior){
    Vector3 start=pts.Last();float run=Vector3.ProjectOnPlane(end-start,Vector3.up).magnitude;
    if(run<.025f||run>7.2f)throw new InvalidOperationException("Check indoor route "+id+" "+run);
    int n=Mathf.Max(1,Mathf.CeilToInt(run*5));
    for(int j=1;j<=n;j++)pts.Add(Vector3.Lerp(start,end,(float)j/n));
   }
   return pts.ToArray();
  }
 }
 public static readonly Branch[] All=new Branch[]{
  new Branch("soba60","front",new Vector3[]{new Vector3(0.565f,6.610f,-84.098f),new Vector3(0.878f,6.610f,-84.033f),new Vector3(0.956f,6.610f,-84.016f),new Vector3(0.995f,6.610f,-84.008f),new Vector3(1.035f,6.647f,-84.000f),new Vector3(1.191f,6.647f,-83.967f),new Vector3(1.778f,6.647f,-83.845f),new Vector3(2.992f,6.647f,-83.591f),new Vector3(3.520f,6.647f,-84.747f)}),
  new Branch("soba60","visit",new Vector3[]{new Vector3(0.565f,6.610f,-84.098f),new Vector3(0.839f,6.610f,-84.041f),new Vector3(0.995f,6.610f,-84.008f),new Vector3(1.035f,6.647f,-84.000f),new Vector3(1.074f,6.647f,-83.992f),new Vector3(1.113f,6.647f,-83.984f),new Vector3(1.661f,6.647f,-83.869f),new Vector3(2.718f,6.647f,-83.648f),new Vector3(4.563f,6.647f,-82.895f),new Vector3(4.342f,6.647f,-81.838f)}),
  new Branch("craft64","front",new Vector3[]{new Vector3(-3.036f,7.088f,-60.034f),new Vector3(-2.716f,7.088f,-60.011f),new Vector3(-2.637f,7.088f,-60.006f),new Vector3(-2.597f,7.088f,-60.003f),new Vector3(-2.557f,7.125f,-60.000f),new Vector3(-2.437f,7.125f,-59.991f),new Vector3(-1.879f,7.125f,-59.951f),new Vector3(-0.761f,7.125f,-59.871f),new Vector3(1.473f,7.125f,-59.710f),new Vector3(5.941f,7.125f,-59.389f),new Vector3(6.344f,7.125f,-61.646f)}),
  new Branch("craft64","visit",new Vector3[]{new Vector3(-3.036f,7.088f,-60.034f),new Vector3(-2.676f,7.088f,-60.009f),new Vector3(-2.597f,7.088f,-60.003f),new Vector3(-2.557f,7.125f,-60.000f),new Vector3(-2.517f,7.125f,-59.997f),new Vector3(-2.357f,7.125f,-59.986f),new Vector3(-1.679f,7.125f,-59.937f),new Vector3(-0.323f,7.125f,-59.839f),new Vector3(2.390f,7.125f,-59.645f),new Vector3(2.201f,7.125f,-57.011f),new Vector3(2.936f,7.125f,-56.638f),new Vector3(2.925f,7.125f,-56.478f)}),
  new Branch("cafe68","front",new Vector3[]{new Vector3(-2.377f,7.736f,-35.939f),new Vector3(-2.059f,7.736f,-35.980f),new Vector3(-1.980f,7.736f,-35.990f),new Vector3(-1.940f,7.736f,-35.995f),new Vector3(-1.900f,7.773f,-36.000f),new Vector3(-1.742f,7.773f,-36.020f),new Vector3(-1.107f,7.773f,-36.101f),new Vector3(0.123f,7.773f,-36.258f),new Vector3(0.518f,7.773f,-35.059f)}),
  new Branch("cafe68","visit",new Vector3[]{new Vector3(-2.377f,7.736f,-35.939f),new Vector3(-2.099f,7.736f,-35.975f),new Vector3(-1.940f,7.736f,-35.995f),new Vector3(-1.900f,7.773f,-36.000f),new Vector3(-1.861f,7.773f,-36.005f),new Vector3(-1.821f,7.773f,-36.010f),new Vector3(-1.266f,7.773f,-36.081f),new Vector3(-0.194f,7.773f,-36.218f),new Vector3(0.519f,7.773f,-36.631f),new Vector3(7.621f,7.773f,-37.538f),new Vector3(7.801f,7.773f,-38.972f),new Vector3(7.639f,7.773f,-40.564f)}),
  new Branch("inn72","front",new Vector3[]{new Vector3(2.658f,8.525f,-11.874f),new Vector3(2.928f,8.525f,-11.947f),new Vector3(3.044f,8.525f,-11.979f),new Vector3(3.082f,8.525f,-11.989f),new Vector3(3.121f,8.562f,-12.000f),new Vector3(3.159f,8.562f,-12.011f),new Vector3(3.623f,8.562f,-12.137f),new Vector3(4.587f,8.562f,-12.399f),new Vector3(6.126f,8.562f,-9.792f)}),
  new Branch("inn72","visit",new Vector3[]{new Vector3(2.658f,8.525f,-11.874f),new Vector3(2.928f,8.525f,-11.947f),new Vector3(3.082f,8.525f,-11.989f),new Vector3(3.121f,8.562f,-12.000f),new Vector3(3.159f,8.562f,-12.011f),new Vector3(3.198f,8.562f,-12.021f),new Vector3(3.700f,8.562f,-12.158f),new Vector3(4.703f,8.562f,-12.431f),new Vector3(4.777f,8.562f,-12.617f),new Vector3(7.363f,8.562f,-13.320f),new Vector3(7.079f,8.562f,-14.362f),new Vector3(7.339f,8.562f,-14.931f),new Vector3(7.147f,8.562f,-15.790f)}),
  new Branch("craft76","front",new Vector3[]{new Vector3(9.516f,9.369f,12.126f),new Vector3(9.786f,9.369f,12.053f),new Vector3(9.941f,9.369f,12.011f),new Vector3(9.979f,9.406f,12.000f),new Vector3(10.018f,9.406f,11.989f),new Vector3(10.056f,9.406f,11.979f),new Vector3(10.597f,9.406f,11.832f),new Vector3(11.677f,9.406f,11.538f),new Vector3(13.800f,9.406f,10.960f),new Vector3(18.084f,9.406f,9.794f),new Vector3(18.267f,9.406f,9.703f),new Vector3(17.833f,9.406f,7.500f)}),
  new Branch("craft76","visit",new Vector3[]{new Vector3(9.516f,9.369f,12.126f),new Vector3(9.825f,9.369f,12.042f),new Vector3(9.902f,9.369f,12.021f),new Vector3(9.941f,9.369f,12.011f),new Vector3(9.979f,9.406f,12.000f),new Vector3(10.134f,9.406f,11.958f),new Vector3(10.751f,9.406f,11.790f),new Vector3(11.986f,9.406f,11.454f),new Vector3(14.418f,9.406f,10.792f),new Vector3(13.707f,9.406f,7.876f),new Vector3(14.700f,9.406f,7.565f),new Vector3(14.679f,9.406f,7.488f)}),
  new Branch("soba84","front",new Vector3[]{new Vector3(15.178f,10.806f,59.966f),new Vector3(15.497f,10.806f,59.989f),new Vector3(15.577f,10.806f,59.994f),new Vector3(15.617f,10.806f,59.997f),new Vector3(15.657f,10.843f,60.000f),new Vector3(15.816f,10.843f,60.011f),new Vector3(16.415f,10.843f,60.054f),new Vector3(17.652f,10.843f,60.143f),new Vector3(18.020f,10.843f,58.927f)}),
  new Branch("soba84","visit",new Vector3[]{new Vector3(15.178f,10.806f,59.966f),new Vector3(15.457f,10.806f,59.986f),new Vector3(15.617f,10.806f,59.997f),new Vector3(15.657f,10.843f,60.000f),new Vector3(15.697f,10.843f,60.003f),new Vector3(15.737f,10.843f,60.006f),new Vector3(16.295f,10.843f,60.046f),new Vector3(17.372f,10.843f,60.123f),new Vector3(17.720f,10.843f,60.309f),new Vector3(20.672f,10.843f,60.521f),new Vector3(23.003f,10.843f,61.009f),new Vector3(22.963f,10.843f,61.568f),new Vector3(22.958f,10.843f,61.647f),new Vector3(22.955f,10.843f,61.687f),new Vector3(22.952f,10.983f,61.727f),new Vector3(22.943f,10.983f,61.847f),new Vector3(22.926f,10.983f,62.086f),new Vector3(22.849f,10.983f,63.164f)}),
  new Branch("inn88","front",new Vector3[]{new Vector3(11.596f,11.284f,83.902f),new Vector3(11.870f,11.284f,83.959f),new Vector3(11.987f,11.284f,83.984f),new Vector3(12.026f,11.284f,83.992f),new Vector3(12.065f,11.321f,84.000f),new Vector3(12.105f,11.321f,84.008f),new Vector3(12.614f,11.321f,84.115f),new Vector3(13.592f,11.321f,84.319f),new Vector3(13.739f,11.321f,87.333f)}),
  new Branch("inn88","visit",new Vector3[]{new Vector3(11.596f,11.284f,83.902f),new Vector3(11.870f,11.284f,83.959f),new Vector3(12.026f,11.284f,83.992f),new Vector3(12.065f,11.321f,84.000f),new Vector3(12.105f,11.321f,84.008f),new Vector3(12.144f,11.321f,84.016f),new Vector3(12.653f,11.321f,84.123f),new Vector3(13.671f,11.321f,84.335f),new Vector3(14.058f,11.321f,84.049f),new Vector3(18.012f,11.321f,84.875f),new Vector3(18.127f,11.321f,84.327f),new Vector3(18.159f,11.321f,84.170f),new Vector3(18.168f,11.321f,84.131f),new Vector3(18.176f,11.461f,84.092f),new Vector3(18.184f,11.461f,84.053f),new Vector3(18.233f,11.461f,83.818f),new Vector3(18.454f,11.461f,82.761f)}),
  new Branch("cafe92","front",new Vector3[]{new Vector3(6.211f,11.632f,107.898f),new Vector3(6.485f,11.632f,107.957f),new Vector3(6.602f,11.632f,107.983f),new Vector3(6.641f,11.632f,107.991f),new Vector3(6.680f,11.669f,108.000f),new Vector3(6.720f,11.669f,108.009f),new Vector3(7.228f,11.669f,108.119f),new Vector3(8.244f,11.669f,108.340f),new Vector3(8.665f,11.669f,108.473f),new Vector3(8.645f,11.669f,109.697f)}),
  new Branch("cafe92","visit",new Vector3[]{new Vector3(6.211f,11.632f,107.898f),new Vector3(6.563f,11.632f,107.974f),new Vector3(6.641f,11.632f,107.991f),new Vector3(6.680f,11.669f,108.000f),new Vector3(6.720f,11.669f,108.009f),new Vector3(6.876f,11.669f,108.043f),new Vector3(7.501f,11.669f,108.179f),new Vector3(8.791f,11.669f,108.459f),new Vector3(10.570f,11.669f,108.560f),new Vector3(11.277f,11.669f,105.316f),new Vector3(11.246f,11.669f,105.269f),new Vector3(11.011f,11.669f,105.218f)})
 };
}
