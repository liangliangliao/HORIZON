using System;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        // Build each miniature once. A cut can be sampled in either direction
        // on the same clock as a replacement model and its authored clip.
        private Action<float> performance;
        private Action<float> BuildPerformance(string id)
        {
            switch(id)
            {
                case "begin": return FirstPlank();
                case "courage": return WindLamp();
                case "author": return SetMeasure();
                case "control": return SteerBoat();
                case "release": return FreePassage();
                case "repair": return MendSpan();
                case "teach": return ShareMethod();
                case "serve": return Irrigate();
                case "renew": return GrowAgain();
                case "boundary": return MakeSpace();
                default: throw new ArgumentException("Missing action scene "+id);
            }
        }

        private Transform Block(string name,Vector3 at,Vector3 size,Material shade) =>
            Box(goalSet,name,at,size,shade);

        private static void Beam(Transform bar,Vector3 a,Vector3 b,float thickness)
        {
            Segment(bar,a,b);
            bar.localScale=P(Mathf.Max(.001f,(a-b).magnitude),thickness,thickness);
        }

        // The plank pivots about its near end and lands on a fixed support.
        // Weight transfers only after the free end has stopped bouncing.
        private Action<float> FirstPlank()
        {
            for(int i=0;i<2;i++)
            {
                float x=i==0?-1.30f:.38f;
                Disc(goalSet,P(x,.125f),.52f,.25f,goalInk);
                Orbit(goalSet,P(x,.237f),.95f,gold,true);
            }
            var hinge=Group("Plank hinge",goalSet);
            hinge.localPosition=P(-1.03f,.29f);
            Box(hinge,"First plank",P(.67f,0),P(1.34f,.10f,.55f),wood);
            for(int i=0;i<5;i++)
                Box(hinge,"Nail",P(.12f+.25f*i,.055f),P(.028f,.014f,.49f),gold);
            var next=Disc(goalSet,Vector3.zero,.46f,.19f,teal);
            var beacon=Gem(goalSet,Vector3.zero,.31f,warmLight);
            return t=>{
                float fall=Smooth(.17f,.46f,t), step=Smooth(.5f,.91f,t), appear=Smooth(.68f,1,t);
                float bounce=Mathf.Max(0,t-.46f);
                hinge.localRotation=Quaternion.Euler(0,0,69*(1-fall)+7*Mathf.Abs(Mathf.Sin(40*bounce))*Mathf.Exp(-20*bounce));
                float reach=Smooth(.01f,.2f,t)*(1-Smooth(.28f,.56f,t));
                Pose(traveller,P(-1.42f+1.8f*step,.26f+.084f*Smooth(0,.24f,step)),-84,reach,
                    Mathf.Sin(4*Mathf.PI*step),15*reach+5*step,.77f*reach);
                next.localPosition=P(1.44f,-.14f+.39f*appear,.29f);
                beacon.localPosition=next.localPosition+P(0,.24f+.27f*appear);
                beacon.localScale=Vector3.one*(.31f*appear);
            };
        }

        private Action<float> WindLamp()
        {
            var light=Lantern(Vector3.zero,warmLight);
            Disc(goalSet,P(1.19f,.39f),.117f,.78f,goalInk);
            Disc(goalSet,P(1.19f,.78f),.31f,.095f,gold);
            var flame=Gem(goalSet,P(1.19f,1.08f),.36f,warmLight);
            var halo=Orbit(goalSet,P(1.19f,1.08f,.06f),1,portalLight);
            var wind=new Transform[8];
            for(int i=0;i<wind.Length;i++) wind[i]=Block("Gust",Vector3.zero,P(.42f,.014f,.019f),portalLight);
            return t=>{
                float walk=Smooth(.2f,.74f,t), kindle=Smooth(.725f,.86f,t), lean=Smooth(.09f,.34f,t)*(1-Smooth(.76f,.96f,t));
                float x=-1.31f+1.77f*walk;
                Pose(traveller,P(x,0),-85,.78f+.2f*walk,Mathf.Sin(walk*4*Mathf.PI),lean*14,.7f*lean);
                light.localPosition=P(x+.46f+.12f*walk,.85f+.22f*walk+.08f*Mathf.Sin(19*t)*lean,-.27f);
                light.localRotation=Quaternion.Euler(0,0,lean*(13+9*Mathf.Sin(32*t)));
                flame.localScale=P(.39f,.57f+.06f*Mathf.Sin(41*t),.39f)*kindle;
                halo.localScale=Vector3.one*(.72f+.66f*Smooth(.81f,1,t))*kindle;
                for(int i=0;i<wind.Length;i++)
                {
                    float age=(t*(2.4f+i%3*.36f)+i*.437f)%1;
                    wind[i].localPosition=P(1.95f-3.9f*age,.4f+.19f*i+.09f*Mathf.Sin(13*age+i),.49f-i%3*.38f);
                    wind[i].localScale=P(.56f,.012f,.015f)*(Mathf.Sin(Mathf.PI*age)*(.32f+.68f*lean));
                    wind[i].localRotation=Quaternion.Euler(0,0,12*age-6);
                }
            };
        }

        private Action<float> SetMeasure()
        {
            Vector3 hub=P(.61f,1.06f,.12f);
            Disc(goalSet,P(.61f,.55f,.26f),.082f,1.1f,goalInk);
            Orbit(goalSet,hub,1.76f,teal);
            var needle=Group("Unmarked dial",goalSet);
            needle.localPosition=hub;
            Box(needle,"Pointer",P(0,.403f,-.06f),P(.057f,.815f,.065f),gold);
            Gem(needle,P(0,.81f,-.06f),.17f,warmLight);
            var ticks=new Transform[7];
            for(int i=0;i<7;i++)ticks[i]=Block("Scale mark",Vector3.zero,P(.079f,.212f,.08f),i==3?warmLight:ivory);
            var proof=Gem(goalSet,Vector3.zero,.28f,portalLight);
            return t=>{
                float stop=Smooth(0,.52f,t), mark=Smooth(.26f,.51f,t), place=Smooth(.63f,.95f,t);
                needle.localRotation=Quaternion.Euler(0,0,411*(1-stop)+48);
                Pose(traveller,P(-.88f+.19f*mark,0,-.29f),-67,.5f*stop+.85f*mark-.55f*place,0,10*mark);
                for(int i=0;i<ticks.Length;i++)
                {
                    Quaternion q=Quaternion.Euler(0,0,(i-3)*31+48);
                    float join=Smooth(.29f+.072f*Mathf.Abs(i-3),.54f+.072f*Mathf.Abs(i-3),t);
                    ticks[i].localRotation=q;
                    ticks[i].localPosition=hub+q*P(0,.87f,-.05f);
                    ticks[i].localScale=P(.075f,.19f,.092f)*join;
                }
                proof.localPosition=ForwardArc(P(-.48f,.92f,-.4f),hub+P(-.48f,.42f,-.16f),place,.39f);
                proof.localScale=Vector3.one*(.27f*Smooth(.5f,.69f,t));
            };
        }

        private Action<float> SteerBoat()
        {
            var rudder=Group("Helm",goalSet);
            rudder.localPosition=P(-.71f,.86f,-.38f);
            Orbit(rudder,Vector3.zero,.65f,gold);
            for(int i=0;i<4;i++)
                Box(rudder,"Spoke",Vector3.zero,P(.87f,.052f,.055f),wood).localRotation=Quaternion.Euler(0,0,i*45);
            var sea=Disc(goalSet,P(.45f,.051f),1.46f,.083f,goalBlue);
            sea.localScale=Vector3.Scale(sea.localScale,P(1,1,.88f));
            var boat=Group("Sailing boat",goalSet);
            Box(boat,"Hull",Vector3.zero,P(.63f,.172f,.31f),wood);
            Box(boat,"Mast",P(0,.48f),P(.041f,.91f,.048f),gold);
            for(int i=0;i<7;i++)
                Box(boat,"Canvas",P(.045f+.026f*i,.841f-i*.09f),P(.075f+.05f*i,.096f,.038f),ivory);
            Gem(goalSet,P(.54f,.19f),.74f,goalStone);
            Orbit(goalSet,P(1.51f,.12f,.27f),.52f,warmLight,true);
            return t=>{
                float turn=Smooth(.21f,.56f,t), travel=Smooth(0,1,t);
                rudder.localRotation=Quaternion.Euler(0,0,-129*turn);
                Pose(traveller,P(-1.33f,0,-.37f),-78,.96f-.42f*turn,0,5+10*turn,.52f+.55f*turn);
                float curve=Mathf.Sin(Mathf.PI*travel);
                boat.localPosition=P(-.33f+1.84f*travel,.23f+.027f*Mathf.Sin(27*t),.27f-.99f*curve);
                boat.localRotation=Quaternion.Euler(0,46-89*travel,5*Mathf.Sin(16*t));
            };
        }

        private Action<float> FreePassage()
        {
            other=Performer("Independent traveller",teal);
            for(int i=-1;i<=1;i+=2) Disc(goalSet,P(.56f+i*.62f,.74f),.063f,1.48f,gold);
            var gate=Group("Swing gate",goalSet);
            gate.localPosition=P(-.06f,0);
            for(int i=0;i<5;i++) Box(gate,"Rail",P(.125f+.24f*i,.61f),P(.10f,1.09f,.085f),goalBlue);
            var latch=Box(gate,"Bolt",P(.58f,.859f,-.09f),P(1.2f,.13f,.1f),gold);
            return t=>{
                float pull=Smooth(.08f,.31f,t), open=Smooth(.3f,.59f,t), walk=Smooth(.53f,.99f,t);
                Pose(traveller,P(-.61f-.61f*open,0,-.3f),-71,.94f*pull*(1-open),Mathf.Sin(open*2*Mathf.PI),9*pull*(1-open));
                latch.localPosition=P(.64f-.28f*pull,.859f,-.09f);
                gate.localRotation=Quaternion.Euler(0,99*open,0);
                float away=Smooth(.45f,.95f,walk);
                Pose(other,P(.62f+.73f*away,0,.91f-1.68f*walk),-73*away,.12f,Mathf.Sin(walk*6*Mathf.PI),3);
            };
        }

        private Action<float> MendSpan()
        {
            var sides=new Transform[2];
            for(int i=0;i<2;i++)
            {
                sides[i]=Group("Broken panel",goalSet);
                Box(sides[i],"Plate",Vector3.zero,P(1.18f,.18f,.83f),i==0?teal:goalBlue);
                Disc(sides[i],P(i==0?-.32f:.32f,-.41f),.12f,.71f,goalStone);
            }
            var ties=new Transform[3];
            for(int i=0;i<3;i++)ties[i]=Block("Clamp",Vector3.zero,P(.48f,.076f,.112f),gold);
            var ball=Shape(goalSet,"Test weight",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.31f,warmLight);
            return t=>{
                float joined=Smooth(.08f,.38f,t), roll=Smooth(.67f,.98f,t);
                Pose(traveller,P(-.48f+.62f*joined,0,.69f),-27,joined*(1-roll),0,17*joined*(1-roll),.74f*joined);
                for(int i=0;i<2;i++)
                {
                    int sign=2*i-1;
                    sides[i].localPosition=P(sign*(.61f+.34f*(1-joined)),.76f);
                    sides[i].localRotation=Quaternion.Euler(0,0,sign*15*(1-joined));
                }
                for(int i=0;i<3;i++)
                {
                    float a=Smooth(.32f+i*.105f,.5f+i*.105f,t);
                    ties[i].localPosition=ForwardArc(P(-.48f,.87f,.42f),P(0,.88f,-.29f+.29f*i),a,.4f);
                    ties[i].localRotation=Quaternion.Euler(0,0,83*(1-a));
                    ties[i].localScale=P(.48f,.076f,.112f)*Smooth(0,.32f,a);
                }
                ball.localPosition=P(-1.01f+2.02f*roll,1.01f+.072f*Mathf.Pow(Mathf.Sin(roll*Mathf.PI),12),-.05f);
                ball.localRotation=Quaternion.Euler(0,0,-745*roll);
                ball.localScale=Vector3.one*(.316f*Smooth(.53f,.69f,t));
            };
        }

        private Action<float> ShareMethod()
        {
            other=Performer("Apprentice",teal);
            var rods=new Transform[6];
            for(int k=0;k<6;k++) rods[k]=Block("Wooden rod",Vector3.zero,Vector3.one,k<3?gold:portalLight);
            Disc(goalSet,P(0,.354f,-.34f),1.39f,.093f,goalStone);
            Vector3[] joints={P(-1.02f,.44f,-.45f),P(-.25f,.44f,-.45f),P(-.62f,1.16f,-.45f),
                P(.22f,.44f,-.45f),P(.22f,1.13f,-.45f),P(.96f,1.13f,-.45f),P(.96f,.44f,-.45f)};
            return t=>{
                float offer=Smooth(.34f,.58f,t), near=Smooth(.55f,.83f,t);
                Pose(traveller,P(-1.16f,0,.23f),-33,.87f*Smooth(0,.18f,t)*(1-near),0,8);
                Pose(other,P(1.18f,0,.24f),36,.81f*offer,0,12*near,.52f*near);
                for(int i=0;i<6;i++)
                {
                    bool first=i<3;
                    int j=i%3;
                    float a=Smooth((first?.04f:.56f)+.103f*j,(first?.23f:.76f)+.103f*j,t);
                    Vector3 hub=P(first?-.74f:Mathf.Lerp(-.62f,.58f,offer),.54f+.082f*j+(first?0:.57f*Mathf.Sin(offer*Mathf.PI)),-.12f);
                    Vector3 from=ForwardArc(hub-P(.31f,0),joints[i],a,.22f);
                    Vector3 to=ForwardArc(hub+P(.31f,0),joints[first?(j+1)%3:i+1],a,.22f);
                    Beam(rods[i],from,to,.078f);
                }
            };
        }

        private Action<float> Irrigate()
        {
            var hinge=Group("Water channel",goalSet);
            hinge.localPosition=P(-.67f,1.18f,.08f);
            Box(hinge,"Channel bed",P(.84f,0),P(1.69f,.092f,.32f),wood);
            for(int sign=-1;sign<=1;sign+=2) Box(hinge,"Lip",P(.84f,.065f,.146f*sign),P(1.69f,.096f,.043f),gold);
            var drops=new Transform[7];
            for(int i=0;i<drops.Length;i++) drops[i]=Gem(goalSet,Vector3.zero,.164f,portalLight);
            var plant=Group("Seedling",goalSet);
            plant.localPosition=P(1.23f,.29f);
            Disc(goalSet,P(1.23f,.123f),.44f,.31f,wood);
            Orbit(goalSet,P(1.23f,.27f),.91f,gold,true);
            Disc(plant,P(0,.38f),.04f,.76f,teal);
            var leaves=new Transform[2];
            for(int i=0;i<2;i++) leaves[i]=Gem(plant,P((2*i-1)*.19f,.65f),1,teal);
            return t=>{
                float tilt=Smooth(.09f,.41f,t), grow=Smooth(.64f,.99f,t);
                Pose(traveller,P(-1.21f,0),-81,.46f+.72f*tilt,0,7*tilt,.55f+.4f*tilt);
                hinge.localRotation=Quaternion.Euler(0,0,20-36*tilt);
                for(int i=0;i<drops.Length;i++)
                {
                    float u=Mathf.Clamp01((t-.25f-.049f*i)/.41f);
                    var p=u<.25f?P(-.58f,2.1f-.8f*u*u*16,.08f):
                        u<.75f?Vector3.Lerp(P(-.58f,1.30f,.08f),P(.96f,.85f,.08f),Mathf.Pow(2*u-.5f,1.5f)):
                        P(.96f+(u-.75f)*1.16f,.85f-.59f*16*(u-.75f)*(u-.75f),.08f);
                    drops[i].localPosition=p;
                    drops[i].localScale=P(.14f,.19f,.14f)*Smooth(0,.12f,u)*(1-Smooth(.93f,1,u));
                }
                plant.localScale=P(.27f+.73f*grow,.1f+.90f*grow,.4f+.6f*grow);
                for(int i=0;i<2;i++)
                {
                    leaves[i].localRotation=Quaternion.Euler(0,0,(1-2*i)*(9+53*grow));
                    leaves[i].localScale=P(.33f,.60f,.22f);
                }
            };
        }

        private Action<float> GrowAgain()
        {
            Disc(goalSet,P(-.52f,.36f),.37f,.71f,goalStone);
            Orbit(goalSet,P(-.52f,.705f),.82f,gold,true);
            Gem(goalSet,P(-.52f,.946f),.59f,goalBlue);
            var seed=Gem(goalSet,Vector3.zero,.24f,warmLight);
            var branches=new Transform[7];
            var buds=new Transform[4];
            for(int i=0;i<7;i++) branches[i]=Block("Branch",Vector3.zero,Vector3.one,i==0?wood:teal);
            for(int i=0;i<4;i++) buds[i]=Gem(goalSet,Vector3.zero,.29f,i%2==0?warmLight:portalLight);
            Vector3[] joints={P(.79f,.08f),P(.79f,.73f),P(.41f,1.19f,-.12f),P(1.12f,1.27f,.18f),
                P(.086f,1.49f,-.14f),P(.51f,1.76f,.03f),P(.93f,1.88f,.35f),P(1.59f,1.58f,.12f)};
            return t=>{
                float sow=Smooth(.14f,.5f,t), reach=Smooth(.05f,.23f,t)*(1-Smooth(.39f,.59f,t));
                Pose(traveller,P(-1.35f+.41f*sow,0,-.36f),-80,1.29f*reach,Mathf.Sin(sow*Mathf.PI*2),10*reach,.63f*reach);
                seed.localPosition=ForwardArc(P(-.52f,1.32f),joints[0],sow,1.01f);
                seed.localRotation=Quaternion.Euler(0,240*sow,360*sow);
                for(int i=0;i<7;i++)
                {
                    float time=i==0?.46f:i<3?.59f:.718f+(i-3)*.023f;
                    float amount=Smooth(time,time+.146f,t);
                    var start=joints[i/2];
                    branches[i].gameObject.SetActive(amount>0);
                    Beam(branches[i],start,Vector3.Lerp(start,joints[i+1],amount),i==0?.135f:.078f);
                    if(i<3)continue;
                    buds[i-3].localPosition=joints[i+1];
                    buds[i-3].localScale=Vector3.one*(.36f*Smooth(time+.11f,time+.212f,t));
                }
            };
        }

        private Action<float> MakeSpace()
        {
            Block("Workbench",P(.17f,.69f,-.19f),P(2.79f,.17f,.86f),goalStone);
            for(int sign=-1;sign<=1;sign+=2)
                Block("Bench leg",P(.17f+1.09f*sign,.32f,-.19f),P(.14f,.64f,.66f),wood);
            var boxes=new Transform[5];
            for(int i=0;i<5;i++) boxes[i]=Block("Task",Vector3.zero,P(.40f,.25f,.43f),i==2?gold:goalBlue);
            var stop=Block("Stop",P(-1.14f,1.12f,-.18f),P(.075f,.62f,.61f),goalOrange);
            var halo=Orbit(goalSet,Vector3.zero,.75f,portalLight,true);
            return t=>{
                float pause=Smooth(.14f,.32f,t), sort=Smooth(.32f,.82f,t), start=Smooth(.78f,1,t);
                stop.localScale=P(.075f,.62f*pause,.61f);
                stop.localPosition=P(-1.14f,.78f+.31f*pause,-.18f);
                Pose(traveller,P(-1.21f+1.32f*sort,0,.46f),-22,1.02f*pause,Mathf.Sin(4*Mathf.PI*sort),11*start,.86f*sort);
                for(int i=0;i<5;i++)
                {
                    float u=Smooth(.27f+.065f*i,.53f+.065f*i,t);
                    var a=P((i-2)*.455f+.18f+.33f*(1-pause),.915f,-.20f);
                    var b=P(i<2?-.91f:i>2?1.25f:.16f,.915f+(i==0||i==4?.26f:0),-.20f);
                    boxes[i].localPosition=ForwardArc(a,b,u,i==2?.04f:.37f);
                    boxes[i].localRotation=Quaternion.Euler(0,i==2?start*90:0,0);
                }
                halo.localPosition=P(.16f,.787f,-.20f);
                halo.localScale=Vector3.one*start;
            };
        }
    }
}
