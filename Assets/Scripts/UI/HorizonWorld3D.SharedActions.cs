using UnityEngine;
using Horizon.Game;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        // A shared meal has two participants. Keep their colours and which
        // side they sit on, even when the receipt is opened several days later.
        private void BuildToast(ThemeStage stage,bool echo)
        {
            var cups=new Transform[2];
            var steam=new LineRenderer[2];
            var tea=new Transform[2];
            for(int i=0;i<2;i++)
            {
                var cup=cups[i]=Group("Gilt teacup",stage.Root);
                var glaze=i==0?teal:cloth;
                Shape(cup,"Porcelain",PrimitiveType.Cylinder,new Vector3(0,.153f,0),new Vector3(.29f,.14f,.29f),glaze);
                Shape(cup,"Foot",PrimitiveType.Cylinder,Vector3.up*.018f,new Vector3(.23f,.012f,.23f),gold);
                Shape(cup,"Lip",PrimitiveType.Cylinder,Vector3.up*.293f,new Vector3(.30f,.009f,.30f),gold);
                tea[i]=Shape(cup,"Tea",PrimitiveType.Cylinder,Vector3.up*.303f,new Vector3(.27f,.003f,.27f),wood);
                for(int j=0;j<3;j++)
                {
                    float x=j==1?.225f:.18f;
                    Box(cup,"Loop",new Vector3((i*2-1)*x,.155f+(j-1)*.071f,0),
                        j==1?new Vector3(.029f,.16f,.032f):new Vector3(.11f,.029f,.032f),gold);
                }
                for(int j=0;j<7;j++)
                {
                    float a=(j-3)*.38f;
                    var petal=Box(cup,"Inlaid leaves",new Vector3(.146f*Mathf.Sin(a),.15f,-.146f*Mathf.Cos(a)),
                        new Vector3(.031f,j%2==0?.042f:.084f,.009f),j%2==0?gold:ivory);
                    petal.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,35);
                }
                steam[i]=CaseRibbon(stage.Root,"Rising steam");
                steam[i].positionCount=28;
            }
            stage.Pose=(t,open,pulse,age)=>{
                float a=Arrive(t,0,echo),b=Arrive(t,1,echo),c=Arrive(t,2,echo);
                float reach=.25f*a+.36f*b+.23f*c;
                for(int j=3;j<6;j++) reach+=.053f*Arrive(t,j,echo);
                float meet=Smooth(0,.108f,age);
                float separate=Smooth(.14f,.74f,age);
                float tap=RimApproach(t,echo);
                for(int i=0;i<2;i++)
                {
                    float side=2*i-1;
                    float x=.35f-.125f*reach-.019f*tap-.022f*meet+.083f*separate
                        +.043f*RevealRhythm.Breath(t,echo);
                    cups[i].localPosition=new Vector3(side*x,.029f+.205f*reach+.023f*tap-.102f*separate,(1-reach)*.087f*side);
                    cups[i].localRotation=Quaternion.Euler(0,0,side*(6*reach+2*tap+2*meet-7*separate));
                    tea[i].localRotation=Quaternion.Euler(0,0,-side*(5*reach+2*tap-4*separate));
                    var vapour=steam[i];
                    float curl=echo?.38f+.62f*reach:open;
                    CaseEffect(vapour,3,i==0?new Color(.41f,1,1.4f):new Color(1.52f,.77f,.31f),
                        .31f+.43f*reach+.28f*pulse,0,t,0);
                    vapour.widthMultiplier=.022f+.015f*curl;
                    for(int j=0;j<vapour.positionCount;j++)
                    {
                        float f=j/(float)(vapour.positionCount-1);
                        float u=f*Mathf.PI;
                        float dx=x-.034f*reach+.035f*Mathf.Sin(u*2-t*5)*f;
                        float y=cups[i].localPosition.y+.303f+f*(.13f+.16f*reach);
                        float heartX=.24f*Mathf.Pow(Mathf.Sin(u),3);
                        float heartY=.593f+.014f*(13*Mathf.Cos(u)-5*Mathf.Cos(2*u)-2*Mathf.Cos(3*u)-Mathf.Cos(4*u));
                        vapour.SetPosition(j,new Vector3(side*Mathf.Lerp(dx,heartX,curl),Mathf.Lerp(y,heartY,curl),-.04f-.09f*curl));
                    }
                }
            };
        }

        private static float RimApproach(float time,bool echo)
        {
            // Each attempt falls back a shorter distance. The last gap remains
            // visible until the rims touch at release.
            float tap=0;
            for(int j=0;j<RevealRhythm.Count;j++)
            {
                float age=time-RevealRhythm.At(j,echo);
                tap=Mathf.Max(tap,Smooth(-.16f,0,age)*(1-Smooth(0,j<3?.39f:.112f,age)));
            }
            return tap;
        }

        private void BuildParcel(ThemeStage stage,bool echo)
        {
            var carton=Group("Shipping box",stage.Root);
            var lids=new Transform[2];
            var cargo=new Transform[3];
            Box(carton,"Base",Vector3.zero,new Vector3(.76f,.034f,.45f),wood);
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                Box(carton,"Panel",new Vector3(0,.17f,.215f*side),new Vector3(.76f,.34f,.026f),wood);
                Box(carton,"Side",new Vector3(.367f*side,.17f,0),new Vector3(.026f,.34f,.43f),wood);
                var flap=lids[i]=Group("Folding lid",carton);
                flap.localPosition=new Vector3(.38f*side,.34f,0);
                Box(flap,"Flap",new Vector3(-side*.19f,0,0),new Vector3(.38f,.026f,.45f),wood);
                Box(carton,"Strap",new Vector3(.27f*side,.17f,-.232f),new Vector3(.042f,.343f,.01f),gold);
            }
            for(int i=0;i<3;i++)
                cargo[i]=Box(carton,"Parcel",Vector3.zero,new Vector3(.20f,.22f,.33f),i==1?ivory:teal);
            var tape=Box(carton,"Closing tape",Vector3.zero,Vector3.one,gold);
            var ticket=Group("Delivery note",carton);
            Box(ticket,"Carbon copy",Vector3.zero,new Vector3(.39f,.234f,.018f),ivory);
            for(int i=0;i<4;i++)
                Box(ticket,"Printed line",new Vector3(-.077f,.067f-i*.039f,-.012f),new Vector3(i==3?.077f:.153f,.009f,.005f),dark);
            var stamp=Group("Signed",ticket);
            stamp.localPosition=new Vector3(.101f,0,-.026f);
            Disc(stamp,"Seal",Vector3.zero,.149f,teal,true);
            Box(stamp,"Check",new Vector3(-.024f,-.012f,-.04f),new Vector3(.046f,.014f,.008f),warmLight).localRotation=Quaternion.Euler(0,0,-46);
            Box(stamp,"Check",new Vector3(.014f,.005f,-.04f),new Vector3(.085f,.014f,.008f),warmLight).localRotation=Quaternion.Euler(0,0,55);
            stage.Pose=(t,open,pulse,age)=>{
                float a=Arrive(t,0,echo),b=Arrive(t,1,echo),c=Arrive(t,2,echo);
                float finish=.34f*Arrive(t,3,echo)+.33f*Arrive(t,4,echo)+.33f*Arrive(t,5,echo);
                carton.localRotation=Quaternion.Euler(-14+12*open,17*(1-b)-8*c+8*open,0);
                carton.localPosition=new Vector3(0,.096f+.037f*pulse,.02f);
                for(int j=0;j<3;j++)
                {
                    float f=echo?1:Smooth(.18f+j*.21f,1.20f+j*.21f,t);
                    cargo[j].localPosition=new Vector3((j-1)*.224f,.15f+.44f*(1-f),0);
                    cargo[j].localRotation=Quaternion.Euler(0,0,(j-1)*16*(1-f));
                }
                for(int j=0;j<2;j++)
                    lids[j].localRotation=Quaternion.Euler(0,0,(1-2*j)*(echo?0:98*(1-Smooth(.08f+j*.32f,.67f+j*.32f,b))));
                float strip=echo?1:.70f*c+.3f*finish;
                tape.localScale=new Vector3(.097f,.01f,.458f*strip);
                tape.localPosition=new Vector3(0,.358f,.229f*(1-strip));
                float paper=echo?.23f*a+.32f*b+.28f*c+.17f*finish:finish;
                float draw=RevealRhythm.CloseUp(t,echo)*(1-open);
                // The unsigned slip lifts free. Keep the check invisible right up to impact.
                ticket.localPosition=new Vector3(0,.176f+.34f*(echo?paper:open),-.253f-.073f*open-.105f*draw);
                ticket.localScale=Vector3.one*((echo?1:paper)*(1+.37f*draw)+.58f*open);
                ticket.localRotation=Quaternion.Euler(4*draw,7*draw,(1-paper)*-11+3*pulse);
                stamp.localScale=Vector3.one*(open+.43f*Mathf.Sin(open*Mathf.PI));
            };
        }
    }
}
