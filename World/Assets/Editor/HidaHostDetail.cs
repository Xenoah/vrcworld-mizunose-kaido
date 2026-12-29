// Close-up staff only. Same one-bone weights, palette, Service IK and blink.
// Place in World/Assets/Editor next to HidaShopkeepers.cs and HidaVendors.cs.
using UnityEngine;

public static partial class HidaWalkers
{
    partial class Rig
    {
        // Continuous cheeks, nasal wings and tip; more radial samples at the
        // front. A separate orbital surface moves with the existing lids.
        void ServerFace(Shop s,bool seller)
        {
            int skinTone=s.skin;
            bool older=index==4||(seller&&index==1);
            int brow=Mix(s.hair,0x614032,older?52:23);
            int lip=Mix(skinTone,0x91463c,55),line=Mix(skinTone,0x653729,43);
            float jaw=.92f+.041f*((index*3+1)%5);
            float eye=.031f+.001f*(index%4);
            float cant=.00075f*((index*5)%4-1);
            float smile=.001f+.00065f*(index%3);
            float ridge=.91f+.058f*(index%4);
            float DepthAt(float x,float y,float z){
                float ax=Mathf.Abs(x);
                return z+.0035f*Fall(ax-.043f,.034f)*Fall(y-.065f,.032f)
                    -.0047f*Fall(ax-eye,.025f)*Fall(y-.092f,.019f)
                    +ridge*(.0124f*Fall(x,.018f)*Fall(y-.063f,.016f)
                    +.0087f*Fall(x,.017f)*Fall(y-.079f,.042f)
                    +.0049f*Fall(ax-.011f,.009f)*Fall(y-.058f,.010f))
                    +.0029f*Fall(x,.027f)*Fall(y-.034f,.013f);
            }
            Ring[] rings={
                R(-.012f,.034f*jaw,.043f,.045f),R(.003f,.051f*jaw,.056f,.04f),
                R(.019f,.066f*jaw,.075f,.025f),R(.031f,.073f*jaw,.083f,.02f),
                R(.039f,.075f*jaw,.086f,.017f),R(.05f,.078f,.091f,.014f),
                R(.056f,.08f,.093f,.012f),R(.059f,.081f,.094f,.011f),
                R(.064f,.082f,.095f,.011f),R(.071f,.083f,.096f,.01f),
                R(.08f,.085f,.098f,.008f),R(.091f,.086f,.099f,.007f),
                R(.101f,.087f,.10f,.006f),R(.115f,.088f,.101f,.006f),
                R(.143f,.088f,.10f,.004f),R(.185f,.082f,.094f,.001f),
                R(.211f,.063f,.071f),R(.228f,.033f,.043f)
            };
            int bi=bones.IndexOf(head);
            if(bi<0){bi=bones.Count;bones.Add(head);}
            var mat=walk.worldToLocalMatrix*head.localToWorldMatrix;
            int start=coords.Count;
            const int sides=42;
            for(int j=0;j<rings.Length;j++){
                var r=rings[j];
                for(int k=0;k<sides;k++){
                    float a=2*Mathf.PI*k/sides;
                    a-=.57f*Mathf.Sin(a);
                    float x=Mathf.Sin(a)*r.x,z=Mathf.Cos(a)*r.z+r.d;
                    if(z>.024f)z=DepthAt(x,r.y,z);
                    coords.Add(mat.MultiplyPoint3x4(P(x,r.y,z)));
                    uv.Add(UV(skinTone));skin.Add(new BoneWeight{boneIndex0=bi,weight0=1});
                    if(j==0)continue;
                    int h=start+(j-1)*sides+k,l=start+(j-1)*sides+(k+1)%sides;
                    Tri(h,l,h+sides);Tri(h+sides,l,l+sides);
                }
            }
            int last=coords.Count-sides;
            for(int k=1;k<sides-1;k++){Tri(start,start+k+1,start+k);Tri(last,last+k,last+k+1);}
            for(int j=-1;j<=1;j+=2){
                float cx=j*eye;
                float Z(float u){
                    float x=cx+.0144f*u;
                    float z=.007f+.099f*Mathf.Sqrt(1-x*x/(.086f*.086f));
                    return DepthAt(x,.091f,z)-.098f+.0014f+.00135f*(1-u*u);
                }
                float H(float u)=>.0049f*(1-u*u)+j*cant*u;
                float L(float u)=>-.00345f*(1-u*u)+j*cant*u;
                // Whole iris stays within the eye outline even on a blink.
                for(int k=0;k<14;k++){
                    float a=k/7f-1,b=(k+1)/7f-1;
                    float x=cx+.0144f*a,w=cx+.0144f*b,z=Z(a),v=Z(b);
                    int col=k<4||k>9?Mix(0xeaded0,skinTone,17):
                        k==6||k==7?0x271e1b:0x57392c;
                    Strip(eyes,col,P(x,L(a)-.0003f,z),P(w,L(b)-.0003f,v),P(w,H(b)+.0003f,v),P(x,H(a)+.0003f,z));
                    Strip(eyes,0x452e26,P(x,H(a),z+.00045f),P(w,H(b),v+.00045f),
                          P(w,H(b)+.00145f,v+.0003f),P(x,H(a)+.00145f,z+.0003f));
                    Strip(eyes,skinTone,P(x,H(a)+.0013f,z),P(w,H(b)+.0013f,v),
                          P(w,H(b)+.005f,v-.004f),P(x,H(a)+.005f,z-.004f));
                    Strip(eyes,line,P(x,L(a)-.00125f,z),P(w,L(b)-.00125f,v),
                          P(w,L(b),v+.0004f),P(x,L(a),z+.0004f));
                    Strip(eyes,skinTone,P(x,L(a)-.005f,z-.005f),P(w,L(b)-.005f,v-.005f),
                          P(w,L(b)-.0011f,v),P(x,L(a)-.0011f,z));
                }
                O(eyes,0xe1cbb2,cx-.0019f,.002f,Z(-.132f)+.00055f,.00094f,.0008f,.00058f,5);
                Band(head,brow,P(.017f*j,.111f,.105f),P(.035f*j,.114f+cant,.099f),.0027f,.0026f,6);
                Band(head,brow,P(.035f*j,.114f+cant,.099f),P(.056f*j,.111f,.083f),.00185f,.002f,6);
                O(head,Mix(line,0x502e24,33),j*.0087f,.0557f,.1111f,.0028f,.0011f,.0018f,6);
                Band(head,lip,P(0,.0342f,.106f),P(j*.007f,.0354f,.1056f),.0019f,.0018f,6);
                Band(head,lip,P(j*.007f,.0354f,.1056f),P(.019f*j,.033f+smile,.101f),.0015f,.0016f,6);
                Band(head,0x824139,P(0,.0328f,.1072f),P(.0195f*j,.032f+smile,.101f),.0008f,.001f,5);
                if(older){
                    Band(head,line,P(j*.019f,.051f,.105f),P(j*.027f,.034f,.096f),.0009f,.0012f,4);
                    Band(head,line,P(j*.024f,.081f,.101f),P(j*.044f,.079f,.093f),.0009f,.001f,4);
                }
                if(!seller){
                    for(int k=0;k<4;k++){
                        float x=j*(.069f+.006f*k);
                        Band(head,s.hair,P(x,.152f,.058f-.016f*k),P(x+j*.004f,.104f-.004f*k,.042f-.011f*k),.009f,.007f,6);
                    }
                }
            }
            O(head,Mix(lip,skinTone,52),0,.0304f,.106f,.014f,.0027f,.0021f,8);
            if(!seller&&index!=0&&index!=3){
                for(int k=0;k<9;k++){
                    float x=(k-4)*.016f,h=.019f+.003f*((k+index*2)%5);
                    Loft(head,k%3==0?Mix(s.hair,0xb39068,13):s.hair,P(x,.161f,.104f-6.9f*x*x),
                        Quaternion.Euler(-12,0,index%2==0?-24:21),6,
                        R(-h,.001f,.002f),R(-h*.53f,.010f,.006f),R(.017f,.014f,.008f));
                }
            }
        }

        // Extend the shoulder yoke across the existing pivot at .192/.353.
        // The sleeve head tucks beneath this curved seam while the arm moves.
        void Yoke(Shop s,bool seller)
        {
            Loft(chest,s.coat,Vector3.zero,Quaternion.identity,16,
                R(seller?-.076f:-.145f,seller? .157f:.17f,seller? .115f:.129f),
                R(.034f,.150f,.111f),R(.187f,.173f,.117f),
                R(.286f,.192f,.106f),R(.324f,.222f,.098f),
                R(.347f,.238f,.089f),R(.368f,.222f,.083f),
                R(.381f,.191f,.08f),R(.394f,.128f,.076f),R(.407f,.071f,.062f));
        }

        void ServerSleeve(Shop s,int side,int trim)
        {
            int sign=2*side-1;
            var t=arm[side];var wrist=forearm[side];
            Loft(t,s.coat,Vector3.zero,Quaternion.identity,12,
                R(-.337f,.054f,.058f),R(-.312f,.064f,.071f),
                R(-.255f,.063f,.067f),R(-.177f,.068f,.07f),
                R(-.066f,.071f,.072f),R(-.027f,.069f,.07f),
                R(.002f,.060f,.062f),R(.022f,.038f,.043f),R(.027f,.023f,.024f));
            Loft(wrist,s.coat,Vector3.zero,Quaternion.identity,10,
                R(-.234f,.046f,.05f),R(-.190f,.052f,.055f),R(-.155f,.050f,.056f),
                R(-.078f,.059f,.062f),R(-.032f,.065f,.071f),R(.023f,.058f,.062f));
            Loft(wrist,trim,Vector3.zero,Quaternion.identity,11,
                R(-.25f,.043f,.05f),R(-.244f,.048f,.054f),R(-.215f,.052f,.058f),
                R(-.209f,.048f,.055f));
            Loft(wrist,Mix(trim,0xf1e4c6,24),Vector3.zero,Quaternion.identity,11,
                R(-.242f,.049f,.055f),R(-.239f,.049f,.055f));
            // Wrist tip coincides with the IK target in Service. The palm and
            // fingers below are tied to the served object, so they cannot slide.
            Loft(wrist,s.skin,Vector3.zero,Quaternion.identity,9,
                R(-.312f,.018f,.018f),R(-.29f,.021f,.022f),R(-.24f,.026f,.026f));
            int piping=Mix(s.coat,trim,42);
            Band(t,piping,P(sign*.068f,-.056f,.017f),P(sign*.062f,-.207f,.016f),.002f,.0025f,5);
        }

        void ServeHands(Shop s,bool seller)
        {
            bool bowl=s.task==Job.Lacquer, basket=s.task==Job.Zaru;
            float radius=s.reach;
            float bottom=seller?-.0275f:s.task==Job.Parcel?-.0275f:
                s.task==Job.Ledger?-.0235f:s.task==Job.Towels?-.015f:-.0105f;
            if(basket)bottom=seller?-.024f:-.012f;
            float top=seller? .021f:s.task==Job.Parcel? .069f:s.task==Job.Ledger? .026f:
                s.task==Job.Towels? .077f:basket? .04f:.018f;
            int pad=Mix(s.skin,0xbc7054,16);
            for(int side=-1;side<=1;side+=2){
                Vector3 At(float x,float y,float z)=>P(side*(radius+x),y,z);
                O(work,s.skin,side*(radius+.018f),-.002f,.006f,.019f,.027f,.038f,9);
                for(int k=0;k<4;k++){
                    float z=.032f-.0165f*k;
                    float y=bottom-.0065f;
                    float curl=k==1? .037f:k==3? .021f:.032f;
                    float edge=basket?-.015f:bowl?-.011f:0;
                    if(bowl)y=-.018f;
                    var root=At(.018f,-.010f,z);
                    var mid=At(.009f+edge,y,z+.002f);
                    var tip=At(edge-curl,bowl?-.041f:y+.0006f,z+.004f);
                    Band(work,s.skin,root,mid,.0091f,.0088f,6);
                    Band(work,pad,mid,tip,.0076f,.0075f,6);
                    O(work,pad,tip.x,tip.y,tip.z,.0076f,.0074f,.0078f,5);
                }
                // The thumb rests across the lip, or against the side of a
                // folded towel, parcel or lacquer bowl. Keep coffee handles free.
                bool tall=top>.05f||bowl;
                var a=At(.017f,.006f,-.007f);
                var b=At(.011f,tall? .026f:top+.006f,-.021f);
                var c=At(tall? .006f:-.015f,tall? .043f:top+.008f,-.031f);
                Band(work,s.skin,a,b,.013f,.012f,7);
                Band(work,s.skin,b,c,.0105f,.0105f,7);
                O(work,pad,c.x,c.y,c.z,.0106f,.0105f,.0106f,6);
                var nail=c+P(side*(tall? .008f:0),tall? .005f:.009f,-.0015f);
                O(work,Mix(s.skin,0xf2c3aa,47),nail.x,nail.y,nail.z,tall? .0027f:.006f,.0029f,.0058f,6);
            }
        }

        void ServerShoes(int side,int sole,int cream,int trim)
        {
            var shoe=foot[side];
            int s=2*side-1, welt=Mix(sole,cream,34);
            Loft(shoe,welt,Vector3.zero,Quaternion.identity,14,
                R(-.061f,.061f,.137f,.055f),R(-.055f,.063f,.138f,.055f));
            for(int k=0;k<3;k++){
                float z=.074f+k*.021f;
                for(int j=-1;j<=1;j+=2)
                    Band(shoe,k==0?welt:cream,P(-j*.029f,.029f-.010f*k,z),P(j*.029f,.017f-.011f*k,z+.026f),.0033f,.0033f,5);
            }
            Band(shoe,trim,P(s*.024f,-.039f,-.063f),P(s*.016f,.03f,-.056f),.009f,.006f,5);
        }

        // The four produce trays retain the original Offer pivot and rim sizes.
        // Subtle changes of phase, silhouette and maturity use the RGB555 atlas.
        void SampleGoods()
        {
            for(int k=0;k<5;k++){
                bool upper=k>=3;
                float a=2.39996f*k+.36f*index;
                float x=(k%3-1+(upper? .5f:0))*(index==6? .064f:.081f);
                float z=upper?-.037f:.027f;
                if(index==6){
                    float y=upper? .065f:.020f;
                    var basePt=P(x,y,-.059f);
                    var q=Quaternion.Euler(82f+k%3,3.2f*(k%3-1),0);
                    int peel=Mix(0xb44c20,0xe58b36,(k*31+12)%85);
                    Loft(work,peel,basePt,q,9,
                        R(-.007f,.015f,.014f),R(.002f,.027f,.026f),R(.024f,.029f,.028f),
                        R(.07f,.021f,.022f),R(.106f,.012f,.011f),R(.129f,.002f,.002f));
                    for(int d=-1;d<=1;d+=2){
                        var tip=basePt+P(.012f*d,.036f+.007f*Mathf.Sin(a),-.014f);
                        Band(work,0x738442,basePt,tip,.005f,.005f,4);
                        Loft(work,0x556738,tip,Quaternion.Euler(-25,0,-26*d),5,
                            R(-.004f,.003f,.003f),R(.006f,.011f,.004f),R(.023f,.002f,.001f));
                    }
                }else if(index==2){
                    float y=.065f+.005f*Mathf.Sin(a);
                    var cap=P(x,y,z);
                    Loft(work,0xdfc8a4,P(x,0,z),Quaternion.identity,7,
                         R(.023f,.017f,.017f),R(.036f,.014f,.014f),R(y,.012f,.012f));
                    var q=Quaternion.Euler(6*Mathf.Cos(a),17*k,7*Mathf.Sin(a));
                    Loft(work,0xc7925e,cap,q,10,R(-.007f,.016f,.016f),R(-.004f,.037f,.037f));
                    Loft(work,Mix(0x5e3625,0x99663f,k*19),cap,q,10,
                         R(-.005f,.036f,.036f),R(.001f,.041f,.04f),
                         R(.013f,.035f,.034f),R(.022f,.021f,.023f),R(.024f,.008f,.009f));
                }else{
                    bool tomato=index==1,pear=!tomato&&k==2;
                    int fruit=tomato?(k==1?0xc77434:k==2?0x983a27:0xbc4932):
                              pear?0xb69556:Mix(0x872a29,0xb45232,k*18);
                    float h=tomato? .034f:.039f;
                    var center=P(x,h-.009f,z);
                    var q=Quaternion.Euler(8*Mathf.Sin(a),31*k,9*Mathf.Cos(a));
                    Loft(work,fruit,center,q,11,R(-h,.012f,.012f),R(-.68f*h,.028f,.029f),
                         R(-.26f*h,.039f,.038f),R(.21f*h,.041f,.04f),
                         R(.73f*h,.032f,.031f),R(.966f*h,.016f,.017f),R(.88f*h,.006f,.006f));
                    var stalk=center+q*P(0,h*.86f,0);
                    var tip=stalk+q*P(.004f,.016f,.002f);
                    Band(work,tomato?0x586231:0x5d4028,stalk,tip,.0028f,.0029f,5);
                    for(int d=0;d<(tomato?5:1);d++){
                        float angle=a+d*1.25664f;
                        var end=stalk+P(.022f*Mathf.Cos(angle),tomato? .001f:.014f,.022f*Mathf.Sin(angle));
                        var root=Vector3.Lerp(stalk,tip,.54f);
                        Loft(work,d%2==0?0x536736:0x728343,root,Quaternion.FromToRotation(Vector3.up,end-root),4,
                            R(0,.002f,.002f),R(.009f,tomato? .005f:.008f,.002f),R(.023f,.0008f,.0008f));
                    }
                }
            }
        }
    }
}
