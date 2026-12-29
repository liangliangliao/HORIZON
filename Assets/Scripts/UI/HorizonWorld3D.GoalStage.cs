using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private Transform goalStage, goalSet, goalArt;
        private Mesh goalRim, goalInlay, prism;
        private Material goalOrange, goalBlue, goalStone, goalInk;
        private AnimationClip goalClip;
        private float boardLens, boardBloom;
        private Color boardSky;
        private static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        private static Vector3 P(float x,float y,float z=0) => new Vector3(x,y,z);
        private static Vector3 ForwardArc(Vector3 a,Vector3 b,float t,float lift) =>
            Vector3.Lerp(a,b,t)+Vector3.up*(4*lift*t*(1-t));

        private Transform Orbit(Transform parent,Vector3 at,float diameter,Material shade,bool flat=false)
        {
            var rim=Sculpt(parent,"Orbit",goalInlay,at,Vector3.one*(diameter/.774f),shade);
            if(flat) rim.localRotation=Quaternion.Euler(90,0,0);
            return rim;
        }

        private Transform Disc(Transform parent,Vector3 at,float radius,float height,Material shade) =>
            Shape(parent,"Terrace",PrimitiveType.Cylinder,at,P(radius*2,height*.5f,radius*2),shade);

        private Transform Gem(Transform parent,Vector3 at,float size,Material shade) =>
            Sculpt(parent,"Cut crystal",prism,at,Vector3.one*size,shade);

        private void FinishGoalArt()
        {
            if (goalArt != null) goalArt.gameObject.SetActive(false);
            goalArt=null;
            goalClip=null;
            performance=null;
        }

        public void EndGoalStage()
        {
            if(goalStage==null) return;
            FinishGoalArt();
            goalStage.gameObject.SetActive(false);
            Dispose(goalStage.gameObject);
            goalStage=goalSet=null;
            subjectMeshes=null;
            itemMeshes=null;
            actionMeshes=null;
            if(drawPlaying)
            {
                drawPlaying=false;
                goalAudio.Stop();
                UpdateAudio();
            }
            WorldCamera.backgroundColor=boardSky;
            if(bloom!=null) bloom.Echo=boardBloom;
            WorldCamera.fieldOfView=boardLens;
            ShowBoard();
            SnapCamera();
        }

        private void BeginGoalStage(bool action=true)
        {
            EndGoalStage();
            ShowBoard();
            boardLens=WorldCamera.fieldOfView;
            boardSky=WorldCamera.backgroundColor;
            boardBloom=bloom!=null?bloom.Echo:0;
            WorldCamera.rect=new Rect(0,0,1,1);
            WorldCamera.fieldOfView=36;
            if(goalRim==null)
            {
                goalRim=Own(HorizonSculpt.Torus(.45f,.064f));
                goalInlay=Own(HorizonSculpt.Torus(.365f,.022f));
                prism=Own(HorizonSculpt.Profile("Bipyramid",new []{
                    new Vector2(0,-.58f),new Vector2(.39f,-.08f),new Vector2(.36f,.17f),new Vector2(0,.56f)},6));
                goalOrange=Lit(new Color(.98f,.35f,.045f),new Color(.26f,.044f,.008f));
                goalBlue=Lit(new Color(.06f,.49f,.79f),new Color(.06f,.34f,.6f));
                goalStone=Lit(new Color(.15f,.17f,.29f));
                goalInk=Lit(new Color(.019f,.027f,.081f));
            }
            goalStage=Group(action?"Theatre of action":"Cinematic reveal");
            goalStage.localPosition=P(200,0,0);
            goalSet=Group("Set",goalStage);
            if (!action) return;
            // Three depth planes keep physical parallax visible during the camera arc.
            for(int i=0;i<17;i++)
            {
                float z=3.9f+i%3;
                float h=1.15f+.65f*Mathf.Sin(i*2.17f)+.11f*Mathf.Abs(i-8);
                var block=Box(goalStage,"Distant spire",P((i-8)*.63f,h/2-1.02f,z),P(.37f,h,.48f),goalStone);
                Box(block,"Horizon window",P(0,.38f,-.52f),P(.64f,.018f,.03f),i%3==0?warmLight:portalLight);
            }
            Disc(goalStage,P(0,-.22f,.1f),2.28f,.39f,goalInk);
            Disc(goalStage,P(0,-.026f,.1f),2.24f,.048f,goalStone);
            Orbit(goalStage,P(0,-.14f,.1f),4.68f,gold,true);
            Orbit(goalStage,P(0,.014f,.1f),4.33f,portalLight,true);
            Orbit(goalStage,P(0,1.20f,1.8f),3.35f,gold);
            Orbit(goalStage,P(0,1.20f,1.86f),3.06f,portalLight);
            for(int i=0;i<30;i++)
            {
                float a=i*2.39996f;
                var point=Gem(goalStage,P(Mathf.Cos(a)*(1.72f+.18f*(i%8)),1.3f+Mathf.Sin(a)*2.35f,1.2f+i%4*.34f),
                    .025f+.016f*(i%4),i%2==0?warmLight:portalLight);
                point.localScale=Vector3.Scale(point.localScale,P(.65f,1.5f,.65f));
            }
        }

        private void AimGoalCamera(Vector3 look,float width,float azimuth,float height)
        {
            float f=Mathf.Tan(WorldCamera.fieldOfView*.5f*Mathf.Deg2Rad);
            float aspect=Mathf.Max(.1f,WorldCamera.aspect);
            // Compose within the space BETWEEN the title and the subtitles.
            // Vertical clearance becomes the limiting dimension on a tablet.
            float distance=Mathf.Max(width/(aspect*filmArea.width),3.58f/(.513f*filmArea.height))/(2*f);
            var rotation=Quaternion.Euler(height,azimuth,0);
            var centre=FilmPoint(.5f,.5665f)-new Vector2(.5f,.5f);
            cameraLook=goalStage.TransformPoint(look)-rotation*P(centre.x*aspect,centre.y)*(2*f*distance);
            cameraPosition=cameraLook+rotation*Vector3.back*distance;
            SnapCamera();
        }

        // Optional prefab + clip pair. Treat the clip as a seekable performance,
        // never let animation events write to the player's ledger.
        private bool TryGoalArt(GoalFilm film)
        {
            if(string.IsNullOrEmpty(film.asset)) return false;
            string path="GoalArt/"+film.asset;
            var model=Resources.Load<GameObject>(path);
            var clip=Resources.Load<AnimationClip>(path+"-motion");
            if (model==null || clip==null || clip.length<=0) return false;
            goalArt=Instantiate(model,goalSet,false).transform;
            goalClip=clip;
            return true;
        }

        private HorizonActor traveller, other;
        private Transform[] moving;
        private string sceneId;
        private HorizonActor Performer(string name,Material coat)
        {
            var actor=Person(name,goalSet,Vector3.zero,coat).GetComponent<HorizonActor>();
            actor.enabled=false;
            actor.transform.localScale=Vector3.one*.78f;
            GroundContact(actor.transform,Vector3.zero,new Vector2(1.12f,.63f));
            return actor;
        }

        private static void Pose(HorizonActor actor,Vector3 feet,float yaw,float reach,float gait,float bend,float left=0)
        {
            actor.transform.localPosition=feet+Vector3.up*(.026f*Mathf.Abs(gait));
            actor.transform.localRotation=Quaternion.Euler(-bend,yaw,0);
            actor.Head.localRotation=Quaternion.Euler(-8f-12*bend/16+reach*18,9*reach,0);
            actor.LeftLeg.localRotation=Quaternion.Euler(-25*gait+bend,0,2);
            actor.RightLeg.localRotation=Quaternion.Euler(25*gait+bend,0,-2);
            actor.RightArm.localRotation=Quaternion.Euler(102*reach-18*gait,0,-7-6*reach);
            actor.LeftArm.localRotation=Quaternion.Euler(92*left+18*gait,0,7+6*left);
        }

        private Transform Lantern(Vector3 at,Material tint)
        {
            var root=Group("Lantern",goalSet);
            root.localPosition=at;
            Disc(root,P(0,-.16f),.17f,.06f,gold);
            Disc(root,P(0,.16f),.17f,.06f,gold);
            Gem(root,Vector3.zero,.36f,tint);
            Orbit(root,P(0,.18f),.18f,gold);
            return root;
        }

        public void BeginGoalFilm(GoalFilm film)
        {
            BeginGoalStage();
            sceneId=film.id;
            if (TryGoalArt(film)) { PrepareActionFrame(); SampleGoalFilm(0); return; }
            traveller=Performer("Protagonist",goalOrange);
            moving=new Transform[12];
            Transform Piece(string name, Vector3 size, Material m) => Box(goalSet,name,Vector3.zero,size,m);
            switch(sceneId)
            {
                case "orient":
                    moving[0]=Orbit(goalSet,Vector3.zero,.7f,portalLight,true);
                    for(int i=1;i<=5;i++) moving[i]=Gem(goalSet,Vector3.zero,.28f,i==1?warmLight:goalBlue);
                    break;
                case "project":
                    moving[0]=Gem(goalSet,Vector3.zero,.27f,warmLight);
                    for(int i=1;i<=9;i++) moving[i]=Gem(goalSet,Vector3.zero,.07f,portalLight);
                    moving[10]=Lantern(P(1.13f,1.46f),warmLight);
                    moving[11]=Disc(goalSet,Vector3.zero,.11f,1.29f,gold);
                    break;
                case "choose":
                    for(int i=0;i<8;i++) moving[i]=Piece("Direction",P(.41f,.085f,.29f),i%2==0?teal:gold);
                    moving[8]=Gem(goalSet,Vector3.zero,.31f,warmLight);
                    break;
                case "learn":
                    moving[0]=Gem(goalSet,P(.33f,1.1f),1.12f,goalBlue);
                    for(int i=1;i<=4;i++) moving[i]=Piece("Refracted ray",P(1,.025f,.033f),i==1?ivory:i==2?gold:i==3?pink:portalLight);
                    moving[5]=Gem(goalSet,P(1.51f,1.28f),.29f,warmLight);
                    break;
                case "practice":
                    Disc(goalSet,P(.21f,.25f),.39f,.50f,goalInk);
                    moving[0]=Gem(goalSet,P(.21f,.77f),.52f,gold);
                    moving[1]=Group("Mallet",goalSet);
                    Box(moving[1],"Handle",P(0,.24f),P(.065f,.56f,.065f),wood);
                    Box(moving[1],"Hammer",P(0,.52f),P(.34f,.19f,.19f),goalBlue);
                    for(int i=2;i<10;i++) moving[i]=Gem(goalSet,Vector3.zero,.089f,warmLight);
                    break;
                case "verify":
                    Disc(goalSet,P(.42f,.55f),.065f,1.10f,gold);
                    moving[0]=Group("Balance",goalSet);
                    moving[0].localPosition=P(.42f,1.1f);
                    Box(moving[0],"Arm",Vector3.zero,P(1.67f,.065f,.07f),gold);
                    for(int i=1;i<=2;i++) moving[i]=Disc(goalSet,Vector3.zero,.27f,.065f,teal);
                    moving[3]=Gem(goalSet,Vector3.zero,.42f,gold);
                    moving[4]=Gem(goalSet,Vector3.zero,.42f,goalBlue);
                    break;
                case "create":
                    for(int i=0;i<9;i++) moving[i]=Piece("Module",P(.345f,.34f,.41f),i==4?warmLight:i%2==0?teal:gold);
                    moving[9]=Orbit(goalSet,P(.48f,.91f,.21f),1.74f,portalLight);
                    break;
                case "consult":
                    moving[0]=Lantern(P(-1.31f,1.28f),goalBlue);
                    moving[1]=Lantern(P(1.28f,1.28f),warmLight);
                    moving[2]=Gem(goalSet,Vector3.zero,.2f,warmLight);
                    break;
                case "cooperate":
                    other=Performer("Partner",teal);
                    for(int i=0;i<8;i++) moving[i]=Piece("Bridge plank",P(.29f,.12f,.65f),i<4?gold:teal);
                    for(int i=8;i<10;i++) moving[i]=Lantern(P((i==8?-1:1)*1.32f,1.48f,.35f),warmLight);
                    break;
                case "recover":
                    for(int i=0;i<4;i++) moving[i]=Orbit(goalSet,Vector3.zero,1,i%2==0?portalLight:gold,true);
                    moving[4]=Gem(goalSet,Vector3.zero,.27f,goalBlue);
                    break;
                case "adapt": case "persist":
                    for(int i=0;i<6;i++) moving[i]=Piece("Stepping stone",P(.47f,.17f,.68f),i%2==0?gold:teal);
                    break;
                case "commit":
                    for(int i=0;i<2;i++)
                    {
                        int sign=2*i-1;
                        moving[i]=Group("Hinge",goalSet);
                        moving[i].localPosition=P(sign*.79f,0,.25f);
                        Box(moving[i],"Door",P(-sign*.39f,1),P(.77f,2,.13f),goalInk);
                        for(int j=0;j<3;j++)
                            Box(moving[i],"Inlay",P(-sign*(.14f+.25f*j),1,-.072f),P(.027f,1.77f,.014f),j==1?gold:teal);
                        Gem(moving[i],P(-sign*.67f,1,-.14f),.12f,warmLight);
                    }
                    moving[2]=Piece("Light through doors",P(1.5f,.028f,2.8f),portalLight);
                    break;
                case "care":
                    other=Performer("Companion",teal);
                    moving[0]=Lantern(P(0,.7f),warmLight);
                    moving[1]=Orbit(goalSet,Vector3.zero,.53f,portalLight);
                    break;
                default:
                    performance=BuildPerformance(film.id);
                    break;
            }
            PrepareActionFrame();
            SampleGoalFilm(0);
        }

        private static void Segment(Transform bar,Vector3 a,Vector3 b)
        {
            bar.localPosition=(a+b)*.5f;
            bar.localRotation=Quaternion.FromToRotation(Vector3.right,b-a);
            bar.localScale=P((b-a).magnitude,.025f,.032f);
        }

        public void SampleGoalFilm(float progress)
        {
            float t=Mathf.Clamp01(progress);
            float lift=Smooth(0,.31f,t), act=Smooth(.25f,.74f,t), end=Smooth(.68f,1,t);
            float raised=lift*(1-end);
            float step=Mathf.Sin(act*4*Mathf.PI);
            AimGoalCamera(P(0,1.04f,.08f),5.62f-.45f*lift+.18f*end,Mathf.Lerp(10,-5,t),12-6*lift+6*end);
            if (goalClip!=null && goalArt!=null)
            {
                goalClip.SampleAnimation(goalArt.gameObject,goalClip.length*t);
                FitMeshes(actionMeshes,.33f,.805f);
                return;
            }
            var m=moving;
            float wave=Mathf.Sin(Mathf.PI*t);
            Pose(traveller,P(-.91f,0),-67,raised,0,7*wave,raised*.45f);
            switch(sceneId)
            {
                case "orient":
                    Pose(traveller,P(-.81f+.35f*end,0),-67,.42f*raised,Mathf.Sin(end*2*Mathf.PI),23*raised);
                    m[0].localPosition=P(-.38f+.6f*act,.07f); m[0].localScale=Vector3.one*(.22f+2.1f*act);
                    for(int i=1;i<=5;i++)
                    {
                        float a=Smooth(.09f*i,.09f*i+.35f,t);
                        m[i].localPosition=P(-.67f+i*.37f,.17f+.09f*i*a,-.31f+.21f*Mathf.Sin(i));
                        m[i].localScale=Vector3.one*.25f*a;
                    }
                    break;
                case "project":
                    Vector3 from=P(-.44f,1.22f,-.26f), to=P(1.13f,1.46f);
                    for(int i=0;i<=9;i++)
                    {
                        float a=Smooth(.22f+i*.016f,.68f+i*.019f,t);
                        m[i].localPosition=ForwardArc(from,to,a,.78f);
                        m[i].gameObject.SetActive(t>.13f && a<1);
                    }
                    m[10].localScale=Vector3.one*Smooth(.54f,.81f,t);
                    m[11].localPosition=P(1.13f,.63f*act); m[11].localScale=P(.22f,.65f*act+.001f,.22f);
                    break;
                case "choose":
                    Pose(traveller,P(.85f*act,.09f*act,-.8f+.91f*act),Mathf.Lerp(168,225,lift),.22f,step,1);
                    for(int i=0;i<8;i++)
                    {
                        int j=i/2; bool chosen=i%2==1;
                        m[i].localPosition=P((chosen?1:-1)*(.25f+.36f*j),.063f-(chosen?0:act*.45f),-.57f+.37f*j);
                        m[i].localRotation=Quaternion.Euler(0,chosen?45:-45,0);
                    }
                    m[8].localPosition=P(1.32f,.23f+.41f*end,.49f); m[8].localScale=Vector3.one*.3f*end;
                    break;
                case "learn":
                    m[0].localRotation=Quaternion.Euler(16*lift,135*act,20*wave);
                    Segment(m[1],P(-.74f,1.38f),P(.33f,1.1f));
                    for(int i=2;i<=4;i++) Segment(m[i],P(.33f,1.1f),P(1.51f,1.28f+(i-3)*.76f*(1-act),0));
                    m[5].localScale=Vector3.one*.30f*act;
                    break;
                case "practice":
                    float stroke=Mathf.Clamp01((t-.07f)/.79f)*3;
                    float cycle=stroke-Mathf.Floor(stroke);
                    float strike=stroke>=3?1:Smooth(.24f,.65f,cycle)*(1-Smooth(.72f,1,cycle));
                    Pose(traveller,P(-.72f,0),-90,.91f+.36f*(1-strike),0,9*strike);
                    m[1].localPosition=goalSet.InverseTransformPoint(traveller.RightArm.Find("Hand").position);
                    m[1].localRotation=Quaternion.Euler(0,0,-19-71*strike);
                    m[0].localRotation=Quaternion.Euler(0,stroke*45,0);
                    for(int i=2;i<10;i++)
                    {
                        float age=stroke-Mathf.Floor(stroke-.58f)-.58f;
                        m[i].gameObject.SetActive(stroke>.58f && age<.6f && t<.9f);
                        m[i].localPosition=P(.2f+age*Mathf.Sin(i*4),1+age*(1.8f+.3f*(i%3))-4*age*age,age*Mathf.Cos(i*4));
                    }
                    break;
                case "verify":
                    m[0].localRotation=Quaternion.Euler(0,0,-16*(1-act)+Mathf.Sin(24*act)*8*act*(1-end));
                    for(int i=1;i<=2;i++)
                    {
                        m[i].localPosition=m[0].localPosition+m[0].localRotation*P((2*i-3)*.74f,-.065f);
                        m[i+2].localPosition=m[i].localPosition+Vector3.up*.26f;
                    }
                    m[3].localPosition=ForwardArc(P(-.73f,.85f,-.32f),m[3].localPosition,act,.5f);
                    break;
                case "create":
                    for(int i=0;i<9;i++)
                    {
                        float a=Smooth(.068f*i,.068f*i+.31f,t);
                        m[i].localPosition=ForwardArc(P(-.56f+.41f*(i%5),.14f,.8f*Mathf.Sin(i*7)),
                            P(.48f+(i%3-1)*.37f,.54f+i/3*.37f),a,.53f);
                        m[i].localRotation=Quaternion.Euler(0,(1-a)*162,(1-a)*90);
                    }
                    m[9].localScale=Vector3.one*end*2.2f;
                    break;
                case "consult":
                    Pose(traveller,P(-.35f+.8f*act,0),Mathf.Lerp(48,-60,lift),raised,step,4);
                    m[0].localScale=Vector3.one*(1-.6f*act);
                    m[1].localScale=Vector3.one*(.54f+.61f*lift);
                    m[2].localPosition=ForwardArc(P(1.28f,1.28f),P(.59f,.96f,-.34f),Smooth(.48f,.89f,t),.54f);
                    break;
                case "cooperate":
                    Pose(traveller,P(-1.27f,.18f),-68,raised,0,11*raised);
                    Pose(other,P(1.27f,.18f),68,raised,0,11*raised);
                    for(int i=0;i<8;i++)
                    {
                        float d=Mathf.Min(i,7-i);
                        float a=Smooth(d*.14f,d*.14f+.33f,t);
                        m[i].localPosition=P((i-3.5f)*.33f,.15f-.38f*(1-a));
                        m[i].localRotation=Quaternion.Euler(0,0,(i<4?1:-1)*67*(1-a));
                    }
                    m[8].localScale=m[9].localScale=Vector3.one*.62f*end;
                    break;
                case "recover":
                    Pose(traveller,Vector3.zero,-12,.2f*wave,0,15*(1-act),.2f*wave);
                    for(int i=0;i<4;i++)
                    {
                        m[i].localPosition=P(0,.08f+(.3f*i+.1f)*(1-act));
                        m[i].localRotation=Quaternion.Euler(90+Mathf.Sin(13*t+i)*36*(1-act),0,0);
                        m[i].localScale=Vector3.one*(1.2f+i*.73f+.43f*wave);
                    }
                    m[4].localPosition=P(.54f,.16f+1.7f*(1-act),-.42f);
                    break;
                case "adapt": case "persist":
                    bool route=sceneId=="adapt";
                    float walk=Smooth(route?.49f:.08f,1,t);
                    for(int i=0;i<6;i++)
                    {
                        float a=route?Smooth(.24f,.59f,t):Smooth(i*.13f,i*.13f+.17f,t);
                        float y=.1f+i*.102f;
                        if(route && i>=2) y-=.84f*lift*(1-a);
                        else if(!route && i>0) y-=.94f*(1-a);
                        m[i].localPosition=P((i-2.5f)*.49f,y,route&&i>=2?.7f*(1-a):0);
                        m[i].localRotation=Quaternion.Euler(0,0,route&&i>=2?57*lift*(1-a):0);
                    }
                    Pose(traveller,P(-1.22f+2.44f*walk,.19f+.51f*walk),-79,.33f*raised,Mathf.Sin(walk*6*Mathf.PI),6);
                    break;
                case "commit":
                    for(int i=0;i<2;i++) m[i].localRotation=Quaternion.Euler(0,(2*i-1)*98*act,0);
                    m[2].localPosition=P(0,.024f,-.26f); m[2].localScale=P(1.5f*act,.02f,2.8f);
                    Pose(traveller,P(0,.03f,-.84f+.61f*lift+1.1f*end),180,.84f*raised,
                        Mathf.Sin((lift+end)*2*Mathf.PI),6*raised,.84f*raised);
                    break;
                case "care":
                    Pose(traveller,P(-.95f,0),-63,.78f*raised,0,19*raised,.79f*raised);
                    Pose(other,P(.95f+.24f*end,0),67-83*end,.76f*act,0,9*wave,.68f*act);
                    m[0].localPosition=ForwardArc(P(-.57f,.8f),P(.58f+.47f*end,.88f,-.38f*end),act,.21f);
                    m[0].localScale=Vector3.one*(.33f+.68f*lift);
                    m[1].localPosition=m[0].localPosition; m[1].localScale=Vector3.one*(.47f+1.16f*act);
                    break;
            }
            performance?.Invoke(t);
            FitMeshes(actionMeshes,.33f,.805f);
        }
    }
}
