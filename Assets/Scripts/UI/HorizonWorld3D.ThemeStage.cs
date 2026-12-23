using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        // Same miniature is rebuilt from the original action on its due day.
        // All motion is evaluated from the director clock, including seeks and hit stop.
        private sealed class ThemeStage
        {
            public Transform Root;
            public System.Action<float,float,float,float> Pose;
        }
        private ThemeStage todayStage, returnStage;

        private static float Arrive(float time,int n,bool echo)
        {
            float at=RevealRhythm.At(n,echo);
            return Smooth(at-(n<3?.62f:.15f),at,time);
        }

        private static void FrameTheme(ThemeStage stage,Vector3 origin,float time,bool echo,bool still,float scale)
        {
            float age=time-RevealRhythm.Impact(echo);
            float clock=age<0?Mathf.Min(time,RevealRhythm.Hold(echo)):time;
            float pulse=still?0:RevealRhythm.Peak(clock,echo);
            float kick=pulse*VisualPreferences.Draw.Kick;
            float open=still?1:Smooth(0,.36f,age);
            float after=Smooth(.52f,1.53f,age);
            var root=stage.Root;
            root.localPosition=origin+new Vector3(.008f*kick*Mathf.Sin(clock*76),
                .014f*kick+.006f*kick*Mathf.Sin(clock*94),.13f*after);
            root.localRotation=Quaternion.Euler(0,still?0:8*(1-Smooth(0,1.36f,clock)),kick*1.3f*Mathf.Sin(clock*62));
            root.localScale=Vector3.one*scale*(1+.038f*kick-.39f*after);
            stage.Pose(clock,open,pulse,age);
        }

        private ThemeStage BuildTheme(Transform parent,RevealTheme theme,bool echo)
        {
            Transform root=Group((echo?"Return of ":"Action • ")+theme.Motif,parent);
            var stage=new ThemeStage {Root=root};
            switch(theme.Motif)
            {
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
            Box(road,"Track",Vector3.zero,new Vector3(.94f,.042f,.95f),pink);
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
            var trail=Box(road,"Next distance",new Vector3(0,.05f,0),new Vector3(.08f,.013f,.92f),portalLight);
            stage.Pose=(t,open,pulse,age)=>{
                float run=0;
                for(int i=0;i<6;i++)
                {
                    float f=Arrive(t,i,echo);
                    run+=f;
                    strides[i].localScale=Vector3.one*(echo?.32f+.68f*f:f);
                }
                float foot=Mathf.Abs(Mathf.Sin(Mathf.PI*run));
                shoe.localPosition=new Vector3(.067f*Mathf.Cos(run*Mathf.PI),.055f+.11f*foot+.12f*open,
                    .4f-.098f*run-.30f*open);
                shoe.localRotation=Quaternion.Euler(18*foot+16*open,-27+14*foot,-8*foot);
                for(int i=0;i<2;i++)
                {
                    float side=i*2-1;
                    tape[i].localRotation=Quaternion.Euler(0,-side*(9*pulse+125*open),side*39*open);
                    tape[i].localScale=new Vector3(1+.02f*pulse,1,1);
                }
                trail.localScale=new Vector3(.07f*open,.013f,echo?.95f:.38f);
            };
        }

        private void BuildStudy(ThemeStage stage,bool echo)
        {
            Transform book=Group("Bound volume",stage.Root);
            book.localPosition=new Vector3(0,.295f,.02f);
            book.localRotation=Quaternion.Euler(-60,0,0);
            var covers=new Transform[2];
            var pages=new Transform[3];
            var dots=new Transform[5];
            var links=new Transform[5];
            Box(book,"Gilt spine",Vector3.zero,new Vector3(.066f,.078f,.70f),gold);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                Transform leaf=covers[i]=Group("Hard cover",book);
                Box(leaf,"Linen",Vector3.right*(side*.245f),new Vector3(.494f,.038f,.704f),teal);
                Box(leaf,"Page block",new Vector3(.238f*side,.049f,0),new Vector3(.454f,.063f,.653f),ivory);
                for(int j=0;j<3;j++)
                    Box(leaf,"Ink rule",new Vector3(.22f*side,.084f,-.19f-j*.036f),
                        new Vector3(j==2?.216f:.31f,.006f,.012f),dark);
            }
            for(int i=0;i<3;i++)
            {
                var leaf=pages[i]=Group("Loose leaf",book);
                leaf.localPosition=Vector3.up*(.089f+i*.007f);
                Box(leaf,"Vellum",Vector3.right*.216f,new Vector3(.429f,.005f,.595f),ivory);
                for(int j=0;j<4;j++)
                    Box(leaf,"Notes",new Vector3(.2f,.006f,.12f-j*.078f),new Vector3(.29f,.004f,.016f),teal);
            }
            Vector3[] points={new Vector3(-.34f,.14f,.04f),new Vector3(-.165f,.14f,.207f),
                new Vector3(.16f,.14f,.18f),new Vector3(.341f,.14f,-.04f),new Vector3(0,.14f,-.105f)};
            for(int i=0;i<5;i++)
            {
                dots[i]=Shape(book,"Idea "+i,PrimitiveType.Sphere,points[i],Vector3.one*.063f,portalLight);
                Vector3 delta=points[(i+1)%5]-points[i];
                links[i]=Box(book,"Connection "+i,points[i],Vector3.one,warmLight);
                links[i].localRotation=Quaternion.LookRotation(delta,Vector3.up);
            }
            var answer=Shape(book,"Completed diagram",PrimitiveType.Cube,new Vector3(0,.19f,.062f),Vector3.one,gold);
            stage.Pose=(t,open,pulse,age)=>{
                for(int i=0;i<2;i++)
                    covers[i].localRotation=Quaternion.Euler(0,0,(2*i-1)*(7+(echo?9:51)*(1-Arrive(t,0,echo))-6*open));
                for(int i=0;i<3;i++)
                {
                    float f=Arrive(t,i,echo);
                    pages[i].localRotation=Quaternion.Euler(0,0,8+166*f);
                    pages[i].gameObject.SetActive(!echo && f>.012f && f<.995f);
                }
                for(int i=0;i<5;i++)
                {
                    float f=i==4?open:Arrive(t,i+1,echo);
                    Vector3 delta=points[(i+1)%5]-points[i];
                    dots[i].localScale=Vector3.one*.069f*(echo?1:Arrive(t,i,echo));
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
            Box(room,"Back wall",new Vector3(0,.334f,.27f),new Vector3(.98f,.67f,.046f),teal);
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
            stage.Pose=(t,open,pulse,age)=>{
                for(int i=0;i<objects.Length;i++)
                {
                    float f=echo?1:Arrive(t,i/2,echo);
                    Vector3 start=new Vector3(-.34f+.165f*i,.066f,-.176f+i%2*.063f);
                    Vector3 end=new Vector3(-.371f+.10f*(i%3),.161f+.18f*(i/3),.088f);
                    objects[i].localPosition=Vector3.Lerp(start,end,f)+Vector3.up*(.22f*Mathf.Sin(f*Mathf.PI));
                    objects[i].localRotation=Quaternion.Euler(0,(1-f)*(i*21-44),90*(1-f));
                }
                float aperture=(echo?.17f*(Arrive(t,0,true)+Arrive(t,1,true)):.14f)*Arrive(t,2,echo)
                    +.07f*Arrive(t,3,echo)+.075f*Arrive(t,4,echo)+.09f*Arrive(t,5,echo);
                aperture=Mathf.Lerp(aperture,1,open);
                for(int i=0;i<2;i++)
                {
                    curtains[i].localPosition=new Vector3(.21f+(2*i-1)*(.106f+.092f*aperture),.425f,.195f);
                    curtains[i].localScale=new Vector3(.213f-.171f*aperture,.374f,.047f);
                }
                sun.localScale=new Vector3(.34f*aperture,.008f,.41f*aperture);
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
            stage.Pose=(t,open,pulse,age)=>{
                float progress=0;
                for(int i=0;i<6;i++) progress+=Arrive(t,i,echo)/6;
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
                    float f=Arrive(t,i,echo);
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
                            part.localScale=new Vector3(size,size*(.38f+.84f*arc+open+.35f*pulse),size); break;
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
    }
}
