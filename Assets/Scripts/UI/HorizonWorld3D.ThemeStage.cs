// Restored from HORIZON c283f7f. See docs/REVEAL_RESTORATION.md.
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private sealed class ThemeStage
        {
            public Transform Root;
            public readonly LineRenderer[] Trails=new LineRenderer[2];
            public RevealMotif Motif;
            public System.Action<float,float> Pose;
        }
        private ThemeStage revealSubject;
        private Material trackClay, diagramInk;
        private float CloseUp(float age) => age<0?drawMoment.Close:1-ImmersiveMotion.Smooth(age/.37f);

        private static Vector3 LastDetail(ThemeStage stage,bool echo)
        {
            Vector3 mark;
            switch(stage.Motif)
            {
                case RevealMotif.Toast: mark=new Vector3(0,.532f,0); break;
                case RevealMotif.Dispatch: mark=new Vector3(.085f,echo?.60f:.30f,-.30f); break;
                case RevealMotif.Room: mark=new Vector3(.21f,.42f,.18f); break;
                case RevealMotif.Finish: mark=new Vector3(0,.31f,-.395f); break;
                case RevealMotif.Pages: mark=new Vector3(-.11f,.37f,-.15f); break;
                default: mark=new Vector3(0,.31f,-.10f); break;
            }
            return stage.Root.TransformPoint(mark);
        }

        private void FocusLastDetail(float age,bool echo,RevealMotif motif,
            Vector3 point,ref Vector3 look,ref Vector3 camera,ref float lens)
        {
            float close=CloseUp(age)*VisualPreferences.Draw.Kick;
            float push=motif==RevealMotif.Toast || motif==RevealMotif.Dispatch?1f:.66f;
            Vector3 shift=Vector3.ClampMagnitude(point-look,echo?.25f:.22f)*(.78f*close);
            shift.z=0;
            look+=shift;
            camera+=shift+new Vector3(.061f*close,-.09f*close,.10f*push*close);
            lens-=4.35f*push*close;
        }

        private void FrameTheme(Vector3 origin,float age,bool still,float scale)
        {
            float impulse=still?0:ImmersiveMotion.Punch(age,.38f)*VisualPreferences.Draw.Kick;
            float after=Smooth(1.12f,2.44f,age);
            Transform subject=revealSubject.Root;
            subject.localPosition=origin+new Vector3(0,.08f*impulse,.15f*after);
            subject.localScale=Vector3.one*scale*(1+.066f*impulse-.39f*after);
            if(age<0 && !still) GatherSubject(subject);
            else subject.localRotation=Quaternion.identity;
            revealSubject.Pose(still?1:Smooth(0,.36f,age),age);
            FrameTrails(revealSubject,drawMoment.Pose,drawMoment.Echo,still,drawMoment.Beat);
        }

        private ThemeStage BuildTheme(Transform parent,RevealTheme theme,bool echo)
        {
            Transform root=Group((echo?"Return of ":"Action • ")+theme.Motif,parent);
            var stage=new ThemeStage {Root=root,Motif=theme.Motif};
            for(int i=0;i<stage.Trails.Length;i++)
            {
                var trail=stage.Trails[i]=CaseRibbon(root,"Gathering arc "+i);
                trail.positionCount=22;
                trail.gameObject.SetActive(false);
            }
            switch(theme.Motif)
            {
                case RevealMotif.Toast: BuildToast(stage,echo); break;
                case RevealMotif.Dispatch: BuildParcel(stage,echo); break;
                case RevealMotif.Finish: BuildFinish(stage,echo); break;
                case RevealMotif.Pages: BuildStudy(stage,echo); break;
                case RevealMotif.Room: BuildRoom(stage,echo); break;
                default: BuildActionProp(stage,theme,echo); break;
            }
            return stage;
        }

        private void BuildFinish(ThemeStage stage,bool echo)
        {
            Transform root=stage.Root;
            Transform road=Group("Three lane track",root);
            road.localRotation=Quaternion.Euler(-24,0,0);
            road.localPosition=new Vector3(0,.19f,0);
            if(trackClay==null)
            {
                trackClay=Lit(new Color(.39f,.076f,.044f));
                trackClay.SetFloat("_Smoothness",.12f);
            }
            Box(road,"Track",Vector3.zero,new Vector3(.94f,.042f,.95f),trackClay);
            for(int i=0;i<4;i++)
                Box(road,"Lane divider",new Vector3((i-1.5f)*.30f,.026f,0),new Vector3(.013f,.009f,.93f),ivory);
            Transform[] strides=new Transform[6], tape=new Transform[2];
            for(int i=0;i<strides.Length;i++)
            {
                var step=strides[i]=Group("Footprint "+i,road);
                step.localPosition=new Vector3((i%2==0?-.065f:.065f),.036f,.38f-i*.131f);
                step.localRotation=Quaternion.Euler(0,i%2==0?10:-10,0);
                Shape(step,"Toe",PrimitiveType.Sphere,Vector3.back*.021f,new Vector3(.063f,.014f,.081f),warmLight);
                Shape(step,"Heel",PrimitiveType.Sphere,Vector3.forward*.042f,new Vector3(.043f,.014f,.036f),warmLight);
            }
            var shoe=PracticeObject(road,PracticeProp.Shoe);
            shoe.localScale=Vector3.one*.64f;
            for(int i=0;i<2;i++)
            {
                float side=2*i-1;
                Box(road,"Finish post",new Vector3(side*.423f,.254f,-.324f),new Vector3(.032f,.48f,.032f),gold);
                var half=tape[i]=Group("Tensioned finish ribbon",road);
                half.localPosition=new Vector3(.423f*side,.265f,-.324f);
                Box(half,"Silk",new Vector3(-.211f*side,0,0),new Vector3(.424f,.081f,.014f),ivory);
                for(int j=0;j<8;j++)
                    Box(half,"Check",new Vector3(-(j+.5f)*.052f*side,(j%2==i?.02f:-.02f),-.011f),
                        new Vector3(.051f,.039f,.008f),dark);
            }
            var trail=Box(road,"Next distance",Vector3.zero,Vector3.one,portalLight);
            stage.Pose=(open,age)=>{
                const float run=6;
                for(int i=0;i<6;i++)
                {
                    strides[i].localScale=Vector3.one;
                }
                const float foot=0;
                float strain=CloseUp(age)*(1-open);
                // The front of the shoe loads the tape without tearing it early.
                shoe.localPosition=new Vector3(.067f*Mathf.Cos(run*Mathf.PI),.055f+.11f*foot+.12f*open,
                    .4f-.098f*run-.30f*open-.064f*strain);
                shoe.localRotation=Quaternion.Euler(18*foot+16*open,-27+14*foot,-8*foot);
                for(int i=0;i<2;i++)
                {
                    float side=i*2-1;
                    tape[i].localRotation=Quaternion.Euler(0,-side*(12*strain+125*open),side*39*open);
                    tape[i].localScale=new Vector3(1+.022f*strain,1,1);
                }
                float length=echo?.104f*run+.326f*open:.38f*open;
                trail.localPosition=new Vector3(0,.05f,(echo?.475f:-.095f)-.5f*length);
                trail.localScale=new Vector3(.034f+.032f*open,.013f,length);
            };
        }

        private void BuildStudy(ThemeStage stage,bool echo)
        {
            Transform book=Group("Bound volume",stage.Root);
            book.localPosition=new Vector3(0,.295f,.02f);
            book.localRotation=Quaternion.Euler(-60,0,0);
            var covers=new Transform[2];
            var dots=new Transform[5];
            var links=new Transform[5];
            // Additive light on ivory otherwise makes a "joined" line indistinguishable
            // from a blank page. Keep the diagram on matte blue ink inside the book.
            if(diagramInk==null)
            {
                diagramInk=Lit(new Color(.018f,.054f,.142f));
                diagramInk.SetFloat("_Smoothness",.08f);
            }
            Box(book,"Gilt spine",Vector3.zero,new Vector3(.066f,.078f,.70f),gold);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                Transform leaf=covers[i]=Group("Hard cover",book);
                Box(leaf,"Linen",Vector3.right*(side*.245f),new Vector3(.494f,.038f,.704f),teal);
                Box(leaf,"Page block",new Vector3(.238f*side,.049f,0),new Vector3(.454f,.063f,.653f),ivory);
                Box(leaf,"Diagram field",new Vector3(.236f*side,.082f,.064f),new Vector3(.411f,.008f,.426f),diagramInk);
                Box(leaf,"Gilt header",new Vector3(.236f*side,.09f,.249f),new Vector3(.324f,.004f,.007f),gold);
                for(int j=0;j<3;j++)
                    Box(leaf,"Ink rule",new Vector3(.22f*side,.084f,-.19f-j*.036f),
                        new Vector3(j==2?.216f:.31f,.006f,.012f),dark);
            }
            Vector3[] points={new Vector3(-.34f,.16f,.035f),new Vector3(-.165f,.16f,.195f),
                new Vector3(.16f,.16f,.18f),new Vector3(.341f,.16f,-.04f),new Vector3(0,.16f,-.096f)};
            for(int i=0;i<5;i++)
            {
                dots[i]=Shape(book,"Idea "+i,PrimitiveType.Sphere,points[i],Vector3.one*.063f,portalLight);
                Vector3 delta=points[(i+1)%5]-points[i];
                links[i]=Box(book,"Connection "+i,points[i],Vector3.one,warmLight);
                links[i].localRotation=Quaternion.LookRotation(delta,Vector3.up);
            }
            var answer=Shape(book,"Completed diagram",PrimitiveType.Cube,new Vector3(0,.19f,.062f),Vector3.one,gold);
            stage.Pose=(open,age)=>{
                for(int i=0;i<2;i++)
                    covers[i].localRotation=Quaternion.Euler(0,0,(2*i-1)*(7-6*open));
                for(int i=0;i<5;i++)
                {
                    // Leave a visible break in the last line until the answer appears.
                    float unfinished=.68f;
                    float f=i==4?Mathf.Lerp(unfinished,1,open):1;
                    Vector3 delta=points[(i+1)%5]-points[i];
                    dots[i].localScale=Vector3.one*.064f;
                    links[i].localPosition=points[i]+.5f*f*delta;
                    links[i].localScale=new Vector3(.018f,.014f,delta.magnitude*f);
                }
                answer.localScale=Vector3.one*open*(echo?.133f:.095f);
                answer.localRotation=Quaternion.Euler(0,45+90*open,45);
            };
        }

        private void BuildRoom(ThemeStage stage,bool echo)
        {
            Transform room=stage.Root;
            Box(room,"Parquet",Vector3.zero,new Vector3(.98f,.045f,.62f),wood);
            Box(room,"Back wall",new Vector3(0,.334f,.27f),new Vector3(.98f,.67f,.046f),dark);
            Box(room,"Side wall",new Vector3(-.477f,.33f,.03f),new Vector3(.038f,.65f,.48f),ivory);
            for(int i=0;i<3;i++)
                Box(room,"Shelf",new Vector3(-.24f,.075f+i*.179f,.113f),new Vector3(.401f,.026f,.235f),ivory);
            Box(room,"Window",new Vector3(.21f,.426f,.24f),new Vector3(.416f,.361f,.02f),warmLight);
            Box(room,"Window rail",new Vector3(.21f,.426f,.22f),new Vector3(.016f,.37f,.015f),wood);
            Box(room,"Sill",new Vector3(.21f,.245f,.192f),new Vector3(.47f,.027f,.11f),ivory);
            Transform[] curtains=new Transform[2], objects=new Transform[5];
            for(int i=0;i<2;i++) curtains[i]=Box(room,"Drape",Vector3.zero,Vector3.one,cloth);
            for(int i=0;i<objects.Length;i++)
            {
                var item=objects[i]=Group("Misplaced volume "+i,room);
                Box(item,"Binding",Vector3.zero,new Vector3(.085f,.142f,.154f),i%2==0?pink:teal);
                Box(item,"Spine band",new Vector3(0,.033f,-.08f),new Vector3(.081f,.019f,.011f),gold);
            }
            Transform sun=Box(room,"Window light on floor",new Vector3(.15f,.029f,-.04f),Vector3.one,warmLight);
            sun.localRotation=Quaternion.Euler(0,17,0);
            var plant=PracticeObject(room,PracticeProp.Flower);
            plant.localPosition=new Vector3(.335f,.267f,.173f);
            stage.Pose=(open,age)=>{
                for(int i=0;i<objects.Length;i++)
                {
                    objects[i].localPosition=new Vector3(-.371f+.10f*(i%3),.161f+.18f*(i/3),.088f);
                }
                float aperture=Mathf.Lerp(echo?.635f:.375f,1,open);
                for(int i=0;i<2;i++)
                {
                    curtains[i].localPosition=new Vector3(.21f+(2*i-1)*(.106f+.092f*aperture),.425f,.195f);
                    curtains[i].localScale=new Vector3(.213f-.171f*aperture,.374f,.047f);
                }
                sun.localScale=new Vector3(.34f*aperture,.008f,(.41f+.36f*CloseUp(age)*(1-open))*aperture);
                plant.localScale=Vector3.one*(echo?.12f+.235f*aperture:.22f*open);
            };
        }

        private void BuildActionProp(ThemeStage stage,RevealTheme theme,bool echo)
        {
            var motif=theme.Motif;
            var root=stage.Root;
            bool paper=motif==RevealMotif.Writing || motif==RevealMotif.Route || motif==RevealMotif.Trace;
            PracticeProp prop=motif==RevealMotif.Writing?PracticeProp.Folder:
                motif==RevealMotif.Route?PracticeProp.Map:motif==RevealMotif.Stage?PracticeProp.Record:theme.Prop;
            Transform central=PracticeObject(root,prop);
            Transform[] parts=new Transform[6];
            for(int i=0;i<6;i++)
            {
                var part=parts[i]=Group("Action beat "+(i+1),root);
                if(motif==RevealMotif.Savings) Disc(part,"Coin",Vector3.zero,.2f,gold);
                else if(motif==RevealMotif.Bloom)
                    Shape(part,"Bud",PrimitiveType.Sphere,Vector3.up*.087f,new Vector3(.105f,.185f,.061f),i%2==0?pink:ivory);
                else if(motif==RevealMotif.Workshop)
                    Box(part,"Flywheel tooth",Vector3.up*.23f,new Vector3(.075f,.073f,.052f),gold);
                else if(motif==RevealMotif.Stage)
                    Box(part,"Level",Vector3.up*.13f,new Vector3(.074f,.26f,.045f),i%2==0?warmLight:portalLight);
                else if(motif==RevealMotif.Route || motif==RevealMotif.Connection || motif==RevealMotif.Table)
                    Shape(part,"Waypoint",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.054f,i%2==0?warmLight:portalLight);
                else Box(part,"Mark",Vector3.zero,new Vector3(.222f,.018f,.014f),i%2==0?warmLight:gold);
            }
            Transform other=null;
            if(motif==RevealMotif.Table || motif==RevealMotif.Connection)
                other=PracticeObject(root,motif==RevealMotif.Table?PracticeProp.Cup:PracticeProp.Phone);
            if(motif==RevealMotif.Rest)
                other=Disc(root,"Dawn",new Vector3(0,.22f,.20f),.54f,warmLight,true);
            stage.Pose=(open,age)=>{
                const float progress=1;
                central.localPosition=new Vector3(0,paper || motif==RevealMotif.Stage || motif==RevealMotif.Screen?.292f:.045f,0);
                central.localRotation=Quaternion.Euler(paper || motif==RevealMotif.Screen?-59:0,0,0);
                central.localScale=Vector3.one*(paper?1.52f:motif==RevealMotif.Bloom?.82f:1.22f);
                if(motif==RevealMotif.Stage) central.localRotation=Quaternion.Euler(-62,360*progress+110*open,0);
                if(motif==RevealMotif.Rest) other.localPosition=Vector3.up*(.12f+.27f*progress+.13f*open)+Vector3.forward*.17f;
                if(motif==RevealMotif.Bloom) central.localScale=Vector3.one*(.42f+.35f*progress+.13f*open);
                if(motif==RevealMotif.Connection || motif==RevealMotif.Table)
                {
                    float x=.36f-.09f*progress-.09f*open;
                    central.localPosition=new Vector3(-x,.12f+.14f*open,0);
                    other.localPosition=new Vector3(x,.12f+.14f*open,0);
                    other.localRotation=Quaternion.Euler(motif==RevealMotif.Connection?-68:0,0,14*open);
                    central.localRotation=Quaternion.Euler(motif==RevealMotif.Connection?-56:0,0,-14*open);
                }
                for(int i=0;i<6;i++)
                {
                    Transform part=parts[i];
                    const float f=1;
                    float x=(i-2.5f)*.124f;
                    float arc=Mathf.Sin(i*.62832f);
                    float size=echo?.28f+.72f*f:f;
                    part.localScale=Vector3.one*size;
                    switch(motif)
                    {
                        case RevealMotif.Savings:
                            part.localPosition=new Vector3(.24f*(1-open),.075f+.073f*i+.16f*open+.23f*(1-f),-.18f); break;
                        case RevealMotif.Workshop:
                            part.localPosition=new Vector3(.037f,.40f,-.096f);
                            part.localRotation=Quaternion.Euler(0,0,i*60+progress*115+open*140); break;
                        case RevealMotif.Bloom:
                            part.localPosition=new Vector3(0,.7f*central.localScale.y,-.064f);
                            part.localRotation=Quaternion.Euler(0,0,i*60*open+8*i*(1-open)); break;
                        case RevealMotif.Stage:
                            part.localPosition=new Vector3(x,.012f,-.28f);
                            part.localScale=new Vector3(size,size*(.38f+.84f*arc+open),size); break;
                        case RevealMotif.Connection: case RevealMotif.Route:
                            part.localPosition=new Vector3(x,.283f+arc*(motif==RevealMotif.Route?.13f:.31f)+.042f*open,-.17f); break;
                        case RevealMotif.Table:
                            part.localPosition=new Vector3((i%2==0?-1:1)*(.33f-.15f*open),.49f+i*.05f+.16f*open,-.06f); break;
                        case RevealMotif.Rest:
                            part.localPosition=new Vector3(x,.23f+.43f*arc,.06f);
                            part.localRotation=Quaternion.Euler(0,0,-i*36);
                            part.localScale*=.38f+.42f*open; break;
                        default:
                            part.localPosition=new Vector3(motif==RevealMotif.Screen?0:(i<3?-.21f:.21f),
                                .39f-.057f*(motif==RevealMotif.Screen?i:i%3),-.24f);
                            part.localScale=new Vector3(size*(.61f+.33f*arc+.18f*open),size,size); break;
                    }
                }
            };
        }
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
            stage.Pose=(open,age)=>{
                const float reach=.999f;
                float meet=Smooth(0,.108f,age);
                float separate=Smooth(.14f,.74f,age);

                for(int i=0;i<2;i++)
                {
                    float side=2*i-1;
                    float x=.35f-.125f*reach-.022f*meet+.083f*separate;
                    cups[i].localPosition=new Vector3(side*x,.029f+.205f*reach-.102f*separate,(1-reach)*.087f*side);
                    cups[i].localRotation=Quaternion.Euler(0,0,side*(6*reach+2*meet-7*separate));
                    tea[i].localRotation=Quaternion.Euler(0,0,-side*(5*reach-4*separate));
                    var vapour=steam[i];
                    float curl=echo?.38f+.62f*reach:open;
                    CaseEffect(vapour,3,i==0?new Color(.41f,1,1.4f):new Color(1.52f,.77f,.31f),
                        .31f+.43f*reach,0,age,0);
                    vapour.widthMultiplier=.022f+.015f*curl;
                    for(int j=0;j<vapour.positionCount;j++)
                    {
                        float f=j/(float)(vapour.positionCount-1);
                        float u=f*Mathf.PI;
                        float dx=x-.034f*reach+.035f*Mathf.Sin(u*2-age*5)*f;
                        float y=cups[i].localPosition.y+.303f+f*(.13f+.16f*reach);
                        float heartX=.24f*Mathf.Pow(Mathf.Sin(u),3);
                        float heartY=.593f+.014f*(13*Mathf.Cos(u)-5*Mathf.Cos(2*u)-2*Mathf.Cos(3*u)-Mathf.Cos(4*u));
                        vapour.SetPosition(j,new Vector3(side*Mathf.Lerp(dx,heartX,curl),Mathf.Lerp(y,heartY,curl),-.04f-.09f*curl));
                    }
                }
            };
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
            stage.Pose=(open,age)=>{
                carton.localRotation=Quaternion.Euler(-14+12*open,-8+8*open,0);
                carton.localPosition=new Vector3(0,.096f,.02f);
                for(int j=0;j<3;j++) cargo[j].localPosition=new Vector3((j-1)*.224f,.15f,0);
                tape.localScale=new Vector3(.097f,.01f,.458f);
                tape.localPosition=new Vector3(0,.358f,0);
                float draw=CloseUp(age)*(1-open);
                // The unsigned slip lifts free. Keep the check invisible right up to impact.
                ticket.localPosition=new Vector3(0,.176f+.34f*(echo?1:open),-.253f-.073f*open-.105f*draw);
                ticket.localScale=Vector3.one*((1+.37f*draw)+.58f*open);
                ticket.localRotation=Quaternion.Euler(4*draw,7*draw,0);
                stamp.localScale=Vector3.one*(open+.43f*Mathf.Sin(open*Mathf.PI));
            };
        }
    }
}
