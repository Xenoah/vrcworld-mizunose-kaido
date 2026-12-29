// Editor geometry for the nine street walkers. Existing rig frames are metres.
// No changes to server, vendor or groom routines. No extra bone or material.
using UnityEngine;

public static partial class HidaWalkers {
 partial class Rig {
  // The eye centres share the original Lids bone at y=.091, z=.098.
  // Offset each column from its actual orbit. Covers rotate and blink as a unit.
  float StreetEyeDepth(float x,float u,float ridge) {
   float z=.007f+.099f*Mathf.Sqrt(1f-x*x/(.086f*.086f));
   return Depth(x,.091f,z,ridge)-.098f+.0013f+.00135f*(1f-u*u);
  }
  void StreetEye(int s,int tone,int shade,int line,float tilt,float ridge) {
   float eye=s*(.03155f+.00042f*((Identity*5+1)%4));
   float span=.01405f+.00025f*(Identity%3);
   float aperture=.96f+.026f*((Identity*2)%5);
   int white=Mix(0xe9d9ca,tone,19);
   for(int j=0;j<14;j++){
    float u=j/7f-1,v=(j+1)/7f-1;
    float a=eye+span*u,b=eye+span*v;
    float da=StreetEyeDepth(a,u,ridge),db=StreetEyeDepth(b,v,ridge);
    float ha=.0046f*aperture*(1-u*u)+s*tilt*u,hb=.0046f*aperture*(1-v*v)+s*tilt*v;
    float la=-.00335f*aperture*(1-u*u)+s*tilt*u,lb=-.00335f*aperture*(1-v*v)+s*tilt*v;
    Strip(eyes,j==0||j==13?Mix(white,tone,47):white,
        P(a,la-.00025f,da),P(b,lb-.00025f,db),P(b,hb+.00027f,db),P(a,ha+.00027f,da));
    Strip(eyes,line,P(a,ha,da+.00042f),P(b,hb,db+.00042f),
        P(b,hb+.0014f,db+.00025f),P(a,ha+.0014f,da+.00025f));
    Strip(eyes,tone,P(a,ha+.00133f,da),P(b,hb+.00133f,db),
        P(b,hb+.0056f,db-.0041f),P(a,ha+.0056f,da-.0041f));
    Strip(eyes,shade,P(a,la-.0011f,da),P(b,lb-.0011f,db),
        P(b,lb,db+.00037f),P(a,la,da+.00037f));
    Strip(eyes,tone,P(a,la-.0052f,da-.0048f),P(b,lb-.0052f,db-.0048f),
        P(b,lb-.001f,db),P(a,la-.001f,da));
   }
   // The brown iris and pupil follow the same curvature as the whites.
   // Their top and bottom chords end under the lids, even at 7% open.
   for(int layer=0;layer<3;layer++){
    float radius=layer==0?.00547f:layer==1?.00456f:.00239f;
    float h=layer==0?.00465f:layer==1?.00414f:.00239f;
    int paint=layer==0?0x392720:layer==1?Mix(0x523527,0x986841,10*(index%3)):0x211d1e;
    float depth=.00027f+layer*.00023f;
    for(int k=0;k<10;k++){
     float u=-.993f+.1986f*k,v=u+.1986f;
     float a=eye+radius*u,b=eye+radius*v;
     float ua=radius*u/span,ub=radius*v/span;
     float da=StreetEyeDepth(a,ua,ridge)+depth,db=StreetEyeDepth(b,ub,ridge)+depth;
     float ah=h*Mathf.Sqrt(1-u*u),bh=h*Mathf.Sqrt(1-v*v);
     float topA=Mathf.Min(.00039f+ah,.0044f*aperture*(1-ua*ua)+s*tilt*ua);
     float topB=Mathf.Min(.00039f+bh,.0044f*aperture*(1-ub*ub)+s*tilt*ub);
     float lowA=Mathf.Max(.00039f-ah,-.00318f*aperture*(1-ua*ua)+s*tilt*ua);
     float lowB=Mathf.Max(.00039f-bh,-.00318f*aperture*(1-ub*ub)+s*tilt*ub);
     Strip(eyes,paint,P(a,lowA,da),P(b,lowB,db),P(b,topB,db),P(a,topA,da));
    }
   }
   float x=eye-.00136f,d=StreetEyeDepth(x,-.00136f/span,ridge)+.00112f;
   Strip(eyes,0xe3cfb1,P(x-.0008f,.00195f,d+s*.00032f),P(x,.00125f,d),
       P(x+.00073f,.00195f,d-s*.00031f),P(x,.00262f,d));
  }

  // Helix, concha and inner cartilage over the retained ear lobe.
  Vector3 StreetRim(int s,float t,float size,float relief) {
   float a=Mathf.Sin(t),b=Mathf.Cos(t);
   float y=.0817f+size*.0248f*a,z=.0065f+size*(.0149f*b-.0036f*a);
   float x=.082f+.014f*Mathf.Sqrt(Mathf.Max(.06f,1f-.71f*size*size));
   return P(s*(x+relief),y,z);
  }
  void StreetFeatures(int s,int skinTone,int hair,int blush,int shadow,float ridge) {
   for(int k=0;k<12;k++){
    float a=s*k*(Mathf.PI/6),b=s*(k+1)*(Mathf.PI/6);
    var pa=StreetRim(s,a,1,-.0019f);var pb=StreetRim(s,b,1,-.0019f);
    var qa=StreetRim(s,a,.82f,.003f);var qb=StreetRim(s,b,.82f,.003f);
    var ra=StreetRim(s,a,.54f,.0016f);var rb=StreetRim(s,b,.54f,.0016f);
    Strip(head,k%4==0?blush:skinTone,pa,qa,qb,pb);
    Strip(head,blush,qa,ra,rb,qb);
    Strip(head,shadow,ra,StreetRim(s,a,.19f,.0011f),StreetRim(s,b,.19f,.0011f),rb);
   }
   Band(head,skinTone,P(s*.096f,.068f,.014f),P(s*.0977f,.082f,.011f),.0029f,.0025f,5);
   // A small tapered nasal opening nestled beneath the wing.
   float z=Depth(.009f,.055f,.10455f,ridge);
   Band(head,Mix(shadow,0x69332b,48),P(s*.0068f,.0546f,z+.0009f),
       P(s*.0125f,.055f,z-.0018f),.00115f,.0014f,5);
   int warm=Mix(hair,index==4?0xb5aa95:0x986b4a,index==4?31:17);
   // Feather the temple transition. Preserve the older walker's spectacles.
   for(int j=0;j<5;j++){
    float q=.043f+j*.0067f;
    float x=q*s,top=.158f+.001f*(j%2);
    float end=.135f-.0034f*j+.0021f*((Identity+j)%4);
    float z0=.004f+.102f*Mathf.Sqrt(1-q*q/(.091f*.091f));
    Loft(head,j%3==0?warm:hair,P(x,top,z0),Quaternion.Euler(-12,s*36,s*14),5,
        R(end-top,.0007f,.0011f),R(-.011f,.0046f,.0038f),R(.007f,.0052f,.0038f));
   }
   if(Identity==3||Identity==4||Identity==5){
    Band(head,Mix(shadow,skinTone,27),P(s*.024f,.081f,.101f),
        P(s*.043f,.0793f,.0932f),.00095f,.00112f,4);
   }
  }

  void StreetBrow(int s,int brow,float tilt) {
   for(int j=0;j<7;j++){
    float a=j/7f,b=(j+1)/7f;
    float x=.016f+.043f*a,w=.016f+.043f*b;
    float h=.111f+(.0038f+tilt)*Mathf.Sin(a*2.94f)-.002f*a;
    float u=.111f+(.0038f+tilt)*Mathf.Sin(b*2.94f)-.002f*b;
    float z=.0077f+.101f*Mathf.Sqrt(1-x*x/(.088f*.088f));
    float v=.0077f+.101f*Mathf.Sqrt(1-w*w/(.088f*.088f));
    float k=.0028f-.0022f*a*a,l=.0028f-.0022f*b*b;
    var p0=P(s*x,h-k,z);var p1=P(s*w,u-l,v);var p2=P(s*w,u+l,v);var p3=P(s*x,h+k,z);
    if(s>0)Strip(head,brow,p0,p1,p2,p3);else Strip(head,brow,p1,p0,p3,p2);
   }
  }
  Vector3 StreetLip(float u,float smile,int row) {
   float x=.0205f*u,centre=.0328f+smile*u*u;
   float weight=1.03f-u*u;
   float top=.0028f+.0012f*Fall(Mathf.Abs(u)-.28f,.25f);
   float y=centre+weight*(row==0?-.0032f:row==1?-.00055f:row==2?.00047f:top);
   float z=.019f+.084f*Mathf.Sqrt(1f-x*x/(.072f*.072f));
   return P(x,y,z+.0007f+weight*(row==0?.0026f:row==3?.0031f:.0039f));
  }
  void StreetMouth(int tone,int lip,float smile) {
   for(int k=0;k<12;k++){
    float a=k/6f-1,b=(k+1)/6f-1;
    for(int j=0;j<3;j++)
     Strip(head,j==0?Mix(lip,tone,47):j==1?Mix(lip,0x491d1c,49):lip,
        StreetLip(a,smile,j),StreetLip(b,smile,j),StreetLip(b,smile,j+1),StreetLip(a,smile,j+1));
   }
  }

  // Sculpt shallow fabric folds into the sleeve vertices themselves. Positions
  // remain in bind space and receive the usual single bone deformation.
  void StreetFabric(Transform parent,int tone,int n,int side,float height,float width,params Ring[] rows) {
   int start=coords.Count;
   Loft(parent,tone,Vector3.zero,Quaternion.identity,n,rows);
   var mat=walk.worldToLocalMatrix*parent.localToWorldMatrix;
   for(int j=1;j<rows.Length-1;j++){
    Ring r=rows[j];
    float ph=.464f*Identity+side*.718f;
    float amp=Mathf.Sin(j*Mathf.PI/(rows.Length-1));
    for(int k=0;k<n;k++){
     float a=(k+.5f)*Mathf.PI*2/n;
     float u=Mathf.Sin(a),v=Mathf.Cos(a);
     float gather=amp*(.73f*Mathf.Sin(3*a+ph+j*.84f)+.27f*Mathf.Cos(5*a+ph-j*.38f));
     float fold=height*amp*(.72f*Mathf.Cos(2*a+ph+j*.43f)+.28f*side*u);
     coords[start+j*n+k]=mat.MultiplyPoint3x4(P(u*(r.x+width*gather),r.y+fold,r.d+v*(r.z+width*gather)));
    }
   }
  }
  int streetFirst,streetLast;
  Vector3 streetOrigin;
  // Interpolate the front panels directly on the deformed bind-pose triangles.
  // Only used while authoring the mesh. No runtime raycasts or extra skin weights.
  Vector3 StreetPanelPoint(float x,float y,float lift) {
   for(int i=streetFirst;i<streetLast;i+=3) {
    Vector3 a=coords[tris[i]]-streetOrigin;
    Vector3 u=coords[tris[i+1]]-streetOrigin-a;
    Vector3 v=coords[tris[i+2]]-streetOrigin-a;
    float det=u.x*v.y-v.x*u.y;
    if(det<1e-9f)continue;
    float b=((x-a.x)*v.y-(y-a.y)*v.x)/det;
    float c=((y-a.y)*u.x-(x-a.x)*u.y)/det;
    if(b>=-.00002f&&c>=-.00002f&&b+c<=1.00002f)
      return P(x,y,a.z+b*u.z+c*v.z+lift);
   }
   return P(x,y,.064f+lift);
  }
  void StreetPanel(int cloth,int edging,float x0,float y0,float x1,float y1,float start,float end,float lift,int n){
   Vector3 l=Vector3.zero,m=Vector3.zero,r=Vector3.zero;
   for(int k=0;k<=n;k++){
    float u=k/(float)n;
    float x=x0+(x1-x0)*u,y=y0+(y1-y0)*u;
    float width=start+(end-start)*u;
    var a=StreetPanelPoint(x-width,y,lift);
    var b=StreetPanelPoint(x-width*.65f,y,lift+.0016f);
    var c=StreetPanelPoint(x+width,y,lift+.0006f);
    if(k>0){Strip(chest,edging,l,m,b,a);Strip(chest,cloth,m,r,c,b);}
    l=a;m=b;r=c;
   }
  }
  void StreetCoat(int cloth,int trim,int cream){
   streetOrigin=(walk.worldToLocalMatrix*chest.localToWorldMatrix).MultiplyPoint3x4(Vector3.zero);
   streetFirst=tris.Count;
   StreetFabric(chest,cloth,18,1,.007f,.0037f,
       R(-.155f,edo?.162f:.18f,edo?.129f:.15f),R(-.083f,edo?.158f:.17f,edo?.126f:.139f),R(.007f,.148f,.116f),
       R(.068f,.149f,.114f),R(.187f,.164f,.115f,.004f),
       R(.293f,.188f,.112f,.004f),R(.318f,.207f,.104f),
       R(.346f,.228f,.094f),R(.367f,.214f,.086f),R(.383f,.177f,.081f),
       R(.395f,.125f,.078f),R(.41f,.075f,.064f));
   streetLast=tris.Count;
   int raised=Mix(cloth,cream,edo?16:12),under=Mix(cloth,0x211519,24);
   for(int s=-1;s<=1;s+=2){
    StreetPanel(raised,under,.164f*s,.322f,.079f*s,.376f,.002f,.005f,.0032f,5);
    StreetPanel(under,raised,.086f*s,.064f,.126f*s,.226f,.0025f,.006f,.0024f,7);
    if(!edo){
     StreetPanel(raised,under,.095f*s,.316f,.053f*s,.399f,.002f,.023f,.005f,7);
     StreetPanel(under,raised,.018f*s,.351f,.058f*s,.394f,.004f,.008f,.006f,5);
    }
   }
   if(edo){
    StreetPanel(Mix(cloth,cream,28),cream,.081f,.183f,-.063f,.4f,.015f,.019f,.006f,11);
    StreetPanel(trim,cream,-.096f,.098f,.055f,.399f,.018f,.023f,.012f,14);
   }else{
    StreetPanel(trim,under,0,-.145f,0,.355f,.0085f,.0085f,.0044f,20);
    for(int j=0;j<5;j++){
     float y=-.093f+j*.095f;
     var p=StreetPanelPoint(.002f,y,.009f);
     O(chest,cream,p.x,p.y,p.z,.006f,.006f,.005f,6);
    }
   }
  }
  void StreetSleeve(int j,int cloth,int trim,int cream){
   int s=j*2-1;
   var wrist=forearm[j];
   StreetFabric(arm[j],cloth,14,s,.0085f,.0046f,
       R(-.335f,.054f,.059f),R(-.308f,.065f,.072f),R(-.262f,.059f,.066f),
       R(-.231f,.063f,.071f),R(-.141f,.068f,.071f),R(-.051f,.07f,.076f),
       R(-.012f,.068f,.072f),R(.016f,.054f,.058f),R(.031f,.027f,.032f));
   if(edo){
    // Hollow-looking turned kimono sleeve with a narrow inner wrist.
    StreetFabric(wrist,cloth,14,s,.008f,.0049f,R(-.222f,.082f,.107f,-.03f),
       R(-.202f,.085f,.111f,-.031f),R(-.167f,.086f,.105f,-.028f),
       R(-.121f,.079f,.1f,-.025f),R(-.063f,.071f,.089f,-.016f),
       R(-.026f,.075f,.085f,-.005f),R(.021f,.066f,.078f));
    Loft(wrist,Mix(trim,cloth,32),P(0,0,-.03f),Quaternion.identity,14,
         R(-.226f,.081f,.107f),R(-.219f,.085f,.11f));
   }else{
    StreetFabric(wrist,cloth,12,s,.0074f,.004f,R(-.236f,.043f,.049f),
       R(-.201f,.053f,.06f),R(-.18f,.05f,.057f),R(-.153f,.056f,.063f),
       R(-.078f,.061f,.067f),R(-.052f,.059f,.066f),
       R(-.026f,.066f,.072f),R(.024f,.061f,.067f));
   }
   Loft(wrist,trim,Vector3.zero,Quaternion.identity,12,
        R(-.257f,.047f,.052f),R(-.249f,.047f,.054f),R(-.221f,.049f,.055f),R(-.215f,.046f,.052f));
   if(!edo){
    Band(wrist,Mix(cream,cloth,34),P(s*.044f,-.236f,.004f),
         P(s*.051f,-.236f,.004f),.0052f,.0052f,6);
   }
  }

  Vector3 ReedPoint(float a,float r,float h){
   return P(Mathf.Sin(a)*r,.277f-(r-.057f)*(.093f/.196f)+h,Mathf.Cos(a)*r);
  }
  void StreetKasa(int cloth){
   const int sides=28;
   int rush=index==0?0xb28c57:0x9e7b4a,edge=Mix(rush,0x352621,63);
   Loft(head,rush,Vector3.zero,Quaternion.identity,sides,
       R(.168f,.253f,.253f),R(.184f,.253f,.253f),R(.277f,.057f,.057f),R(.28f,.047f,.047f));
   Loft(head,edge,Vector3.zero,Quaternion.identity,sides,R(.162f,.257f,.257f),R(.175f,.257f,.257f));
   for(int k=0;k<sides;k++){
    float a=2*Mathf.PI*(k+.5f)/sides,b=2*Mathf.PI*(k+1.5f)/sides;
    int light=Mix(rush,0xf2d295,11+(k*7+index)%17);
    int low=Mix(rush,edge,18+(k*5)%19);
    // Both hats keep the original sloping ribs and chin strings.
    // Alternate bands of tightly coiled straw, a bound rim, and two-tone weave.
    for(int ring=0;ring<3;ring++){
     float r=.137f+.048f*ring;
     float w=.0073f+.0014f*((k+ring)%3);
     Strip(head,((k+ring)%3==1)?low:light,ReedPoint(a,r,.0015f),ReedPoint(b,r,.0015f),
           ReedPoint(b,r-w,.0016f),ReedPoint(a,r-w,.0016f));
    }
    float t=a+.033f;
    Strip(head,k%2==0?light:low,ReedPoint(a,.25f,.0015f),ReedPoint(t,.25f,.0015f),
          ReedPoint(t+.022f,.116f,.0012f),ReedPoint(a+.022f,.116f,.0012f));
    if((k+index)%2==0){
     var x=P(Mathf.Sin(a)*.2581f,.164f,Mathf.Cos(a)*.2581f);
     var y=P(Mathf.Sin(b)*.2581f,.164f,Mathf.Cos(b)*.2581f);
     Strip(head,Mix(cloth,rush,56),x,y,y+P(0,.007f,0),x+P(0,.007f,0));
    }
   }
  }
  void StreetGear(int cloth,int belt,int trim,int cream){
   if(pack){
    int cord=edo?0xb29262:Mix(belt,cream,27);
    for(int s=-1;s<=1;s+=2){
     var a=P(s*.109f,.233f,-.259f);var b=P(s*.049f,.165f,-.286f);
     var c=P(s*.098f,.061f,-.262f);
     Band(chest,cord,a,b,.0051f,.0043f,5);Band(chest,cord,b,c,.0051f,.0043f,5);
     Band(chest,edo?0x896a3b:0x847769,P(s*.046f,.15f,-.287f),
          P(s*.053f,.18f,-.287f),.0062f,.006f,5);
    }
   }else if(Identity==2||Identity==8){
    // Two folded fabric tails follow the bundle, never the waving hands.
    int accent=Mix(Identity==2?0x545f74:0x794753,cream,19);
    for(int j=-1;j<=1;j+=2){
     var a=P(.036f+j*.111f,.001f,.235f);var b=P(.036f+j*.054f,.064f,.268f);
     var c=P(.036f+j*.019f,.115f,.236f);
     Band(chest,accent,a,b,.0054f,.0033f,5);Band(chest,accent,b,c,.0046f,.0033f,5);
    }
   }else if(bag){
    int thread=Mix(belt,cream,37);
    Band(hip,thread,P(.104f,.057f,.145f),P(.165f,.059f,.155f),.0025f,.002f,5);
    Band(hip,thread,P(.165f,.059f,.155f),P(.205f,.06f,.139f),.0025f,.002f,5);
   }
  }
  void StreetToe(int j,int trim,int shoes,int cream){
   Transform shoe=foot[j];
   int s=j*2-1;
   int thread=Mix(shoes,cream,edo?31:21);
   if(edo){
    // Tabi toe split and angled straw ties above the old sole.
    Band(shoe,Mix(cream,0x564235,44),P(-s*.018f,-.005f,.16f),
         P(-s*.018f,-.044f,.184f),.0019f,.0023f,5);
    for(int k=0;k<4;k++){
     float z=.018f+.029f*k;
     Band(shoe,k%2==0?thread:trim,P(s*.0607f,-.063f,z),
          P(s*.056f,-.041f,z+.014f),.0038f,.0042f,4);
    }
   }else{
    // Toe-cap piping and heel counter. Preserve the old tread geometry.
    int edge=Mix(shoes,0x211c1b,38);
    for(int k=-2;k<2;k++){
     float a=k*.437f,b=(k+1)*.437f;
     Band(shoe,thread,P(.059f*Mathf.Sin(a),.0105f,.028f+.102f*Mathf.Cos(a)),
          P(.059f*Mathf.Sin(b),.0105f,.028f+.102f*Mathf.Cos(b)),.0021f,.0021f,5);
    }
    Band(shoe,edge,P(s*.051f,-.037f,-.012f),P(s*.057f,.009f,.012f),.004f,.003f,5);
   }
  }
 }
}
