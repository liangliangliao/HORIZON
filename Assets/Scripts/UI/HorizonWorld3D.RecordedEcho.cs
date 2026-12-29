// Restored from HORIZON c283f7f. See docs/REVEAL_RESTORATION.md.
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private Material enamel,bronze,timber,parchment,ink,indicator,archiveWall,archiveGlass;
        private Light echoLamp,echoWindow,movieLight;
        private Transform echoImprint;
        private Renderer echoFire,echoCore;
        private Color echoTint;
        private readonly Transform[] echoGuideFlags=new Transform[3];
        private readonly Renderer[] echoGuideTips=new Renderer[3];
        private static readonly Vector3 EchoStart=new Vector3(-.55f,1.40f,2.13f);
        private readonly Transform[] echoJaws=new Transform[2];

        private Material ArchiveMaterial(Color color,float metal,float roughness)
        {
            var material=new Material(Resources.Load<Shader>("HorizonArchive"));
            materials.Add(material);
            material.SetColor("_Color",color);
            material.SetFloat("_Metallic",metal);
            material.SetFloat("_Smoothness",1-roughness);
            material.SetTexture("_ArchiveFinish",Resources.Load<Texture2D>("EchoArchive/ArchiveFinish"));
            return material;
        }

        private void BuildArchive(RevealReceipt draw,GoalFilms films,RevealTheme theme)
        {
            WorldCamera.backgroundColor=new Color(.045f,.055f,.08f);
            echoTrace=Group("Recorded source in the archive",goalStage);
            echoImprint=Group("Recorded action folio",echoTrace);
            echoImprint.localPosition=EchoArrival;
            echoImprint.localRotation=Quaternion.Euler(0,15,0);
            echoSockets=new Transform[draw.Items];
            echoSocketInsets=new Renderer[draw.Items];
            echoApertures=new EchoAperture[draw.Items];
            echoTint=theme.Accent;
            if(enamel==null)
            {
                archiveWall=Lit(new Color(.19f,.245f,.277f));
                archiveGlass=Glow(new Color(.11f,.91f,.90f,.39f));
                indicator=Lit(new Color(.19f,.30f,.29f));
                enamel=ArchiveMaterial(new Color(.064f,.175f,.20f),.37f,.30f);
                bronze=ArchiveMaterial(new Color(.72f,.45f,.21f),.67f,.30f);
                timber=ArchiveMaterial(new Color(.26f,.133f,.088f),.04f,.47f);
                parchment=ArchiveMaterial(new Color(.90f,.79f,.57f),.02f,.56f);
                ink=ArchiveMaterial(new Color(.12f,.25f,.32f),.05f,.57f);
            }
            MountEchoModel(echoImprint,"ArchiveFolio",Vector3.zero,enamel,bronze,timber,parchment,ink);
            MountEchoModel(echoTrace,"ArchiveReader",new Vector3(0,1.096f,2.22f),enamel,bronze,timber,parchment,ink);

            Soft(echoTrace,"Walnut reading desk",new Vector3(-.03f,1.029f,2.27f),new Vector3(2.68f,.13f,1.39f),timber);
            Soft(echoTrace,"Bronze desk apron",new Vector3(-.03f,.923f,1.64f),new Vector3(2.48f,.11f,.063f),bronze);
            for(int side=-1;side<=1;side+=2)
                Soft(echoTrace,"Desk support",new Vector3(side*.97f,.40f,2.27f),new Vector3(.19f,1.04f,1.03f),timber);
            GroundContact(echoTrace,new Vector3(0,1.045f,2.19f),new Vector2(1.95f,1.12f));
            Box(echoTrace,"Warm plaster backdrop",new Vector3(0,1.75f,4.15f),new Vector3(6.7f,3.8f,.19f),
                archiveWall);
            Box(echoTrace,"Inset night window",new Vector3(.83f,2.02f,4.01f),new Vector3(1.15f,1.52f,.11f),ink);
            for(int i=0;i<5;i++)
                Box(echoTrace,"Window frame strip",new Vector3(.31f+.26f*i,2.02f,3.93f),
                    new Vector3(.036f,1.54f,.08f),timber);
            Soft(echoTrace,"Desk lamp base",new Vector3(-1.04f,1.15f,2.67f),new Vector3(.48f,.075f,.36f),bronze);
            Box(echoTrace,"Lamp support",new Vector3(-1.05f,1.47f,2.67f),new Vector3(.064f,.59f,.055f),bronze);
            Soft(echoTrace,"Lamp shade",new Vector3(-1.01f,1.82f,2.58f),new Vector3(.47f,.14f,.25f),enamel);
            Box(echoTrace,"Warm paper light",new Vector3(-1.01f,1.738f,2.58f),new Vector3(.37f,.024f,.18f),warmLight);
            echoLamp=EchoPractical("Desk bounce",new Vector3(-.91f,1.82f,2.44f),new Color(1,.71f,.45f),3.8f);
            echoWindow=EchoPractical("Window bounce",new Vector3(.84f,2.03f,3.54f),new Color(.43f,.64f,1),4.0f);
            // These are broad fills. Reserve the per-pixel point light for the
            // object in focus, avoiding two additive passes over every mesh.
            echoWindow.renderMode=echoLamp.renderMode=LightRenderMode.ForceVertex;

            Transform echoArrivalMark=Group("Stable echo receipt anchor",echoTrace);
            echoArrivalMark.localPosition=EchoArrival;
            for(int i=0;i<3;i++)
            {
                Transform guide=Group("Echo guide "+(i+1),echoTrace);
                guide.localPosition=new Vector3(-.37f+i*.25f,1.328f,1.965f);
                Soft(guide,"Guide bearing",Vector3.zero,new Vector3(.19f,.07f,.15f),bronze);
                Transform flag=Group("Echo contact flag "+(i+1),guide);
                flag.localPosition=new Vector3(0,.027f,0);
                echoGuideFlags[i]=flag;
                Soft(flag,"Guide lever",new Vector3(0,.009f,.078f),new Vector3(.09f,.028f,.165f),enamel);
                echoGuideTips[i]=Soft(flag,"Glass guide tip",new Vector3(0,.024f,.147f),
                    new Vector3(.080f,.025f,.062f),indicator).GetComponent<Renderer>();
            }
            Transform echoLeaves=Group("Opening reader leaves",echoArrivalMark);
            for(int i=0;i<echoJaws.Length;i++)
            {
                int side=i==0?-1:1;
                Transform hinge=Group("Archive leaf hinge "+side,echoLeaves);
                hinge.localPosition=new Vector3(side*.27f,-.016f,0);
                Soft(hinge,"Enamel shutter",new Vector3(-side*.121f,.026f,0),new Vector3(.248f,.053f,.437f),enamel);
                Soft(hinge,"Etched bronze edge",new Vector3(-side*.235f,.056f,0),new Vector3(.022f,.019f,.41f),bronze);
                for(int pin=-1;pin<=1;pin+=2)
                    Shape(hinge,"Axle pin",PrimitiveType.Sphere,new Vector3(0,.026f,pin*.19f),Vector3.one*.053f,bronze);
                echoJaws[i]=hinge;
            }
            echoResult=Group("Assembled actual resources",echoTrace);
            for(int i=0;i<echoSockets.Length;i++)
            {
                Transform socket=Group("Echo result mount "+(i+1),echoTrace);
                Soft(socket,"Bronze socket",new Vector3(0,.029f,0),new Vector3(.23f,.058f,.20f),bronze);
                echoSocketInsets[i]=Soft(socket,"Recessed contact glass",new Vector3(0,.056f,0),
                    new Vector3(.18f,.018f,.15f),indicator).GetComponent<Renderer>();
                echoSockets[i]=socket;
            }
            rewardActor=Person("Reader",echoTrace,Vector3.zero,cloth).GetComponent<HorizonActor>();
            rewardActor.enabled=false;
            movieLight=EchoPractical("Echo contact",EchoArrival,EchoGold,4.4f);
            energy=CreateScenicEnergy(echoTrace);
            echoFire=CaseQuad(echoTrace,"Seated echo flame");
            echoCore=CaseQuad(echoTrace,"White light at the seat");
            BuildEchoApertures(enamel,bronze,indicator);
            revealSubject=BuildTheme(echoTrace,theme,true);
            echoActiveObjects.Clear();
            rewardRestPositions.Clear();
            echoObjectScales.Clear(); echoObjectHeights.Clear(); echoObjectCenters.Clear();
            usesDevice=new bool[draw.Items];
            for(int slot=0;slot<draw.Items;slot++)
            {
                var kind=(RewardObjectKind)prizeAxes[slot];
                var item=CustomPrize(echoResult,draw,films,slot);
                if(item!=null && item.GetComponentInChildren<Renderer>()==null)
                {
                    item.gameObject.SetActive(false);
                    item=null;
                }
                usesDevice[slot]=item==null;
                if(item==null) item=BuildRewardObject(kind,FormFor(kind,draw.Amounts[slot]));
                item.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                item.localScale=Vector3.one;
                item.gameObject.SetActive(true);
                Renderer[] renderers=item.GetComponentsInChildren<Renderer>();
                Bounds bounds=renderers[0].bounds;
                for(int i=1;i<renderers.Length;i++) bounds.Encapsulate(renderers[i].bounds);
                echoObjectCenters.Add(item.InverseTransformPoint(bounds.center));
                echoObjectScales.Add(Mathf.Max(.24f,bounds.size.magnitude));
                echoObjectHeights.Add(bounds.extents.y);
                echoActiveObjects.Add(item);
            }
        }

        private void MountEchoModel(Transform parent,string name,Vector3 position,Material enamel,Material bronze,
            Material walnut,Material paper,Material ink)
        {
            Transform assembly=Group(name,parent);
            assembly.localPosition=position;
            foreach(GameObject asset in Resources.LoadAll<GameObject>("EchoArchive/"+name))
            {
                GameObject model=Instantiate(asset,assembly,false);
                model.name=asset.name;
                Material finish=asset.name=="Bronze"?bronze:asset.name=="Walnut"?walnut:
                    asset.name=="Paper"?paper:asset.name=="Etch"?ink:enamel;
                foreach(Renderer mesh in model.GetComponentsInChildren<Renderer>(true)) mesh.sharedMaterial=finish;
            }
        }

        private Light EchoPractical(string name,Vector3 position,Color color,float range)
        {
            Light lamp=Group(name,echoTrace).gameObject.AddComponent<Light>();
            lamp.transform.localPosition=position;
            lamp.type=LightType.Point;
            lamp.range=range;
            lamp.color=color;
            lamp.shadows=LightShadows.None;
            return lamp;
        }

        private static int EchoFocus(float pose,int count)
        {
            int slot=0;
            while(slot+1<count && pose>=RecordedEchoStory.ResultTurnAt(slot+1,count)-.29f) slot++;
            return slot;
        }

        private static Vector3 EchoPath(float progress) =>
            Vector3.Lerp(EchoStart,EchoArrival,progress)+new Vector3(0,.46f,-.09f)*Mathf.Sin(Mathf.PI*progress);

        private void SampleEchoGuides(float pose,RecordedEchoStory story,bool still)
        {
            Color copper=new Color(.98f,.53f,.20f);
            for(int i=0;i<echoGuideFlags.Length;i++)
            {
                float age=pose-RevealRhythm.At(i,true);
                float step=still?1:Smooth(0,.115f,age);
                float spring=still?0:ImmersiveMotion.Punch(age-.05f,.23f);
                echoGuideFlags[i].localRotation=Quaternion.Euler(-43*step-14*spring,0,0);
                EchoIndicator(echoGuideTips[i],Color.Lerp(echoTint,copper,i*.5f),step*(.39f+.95f*spring)*(1-.66f*story.Assembly));
            }
        }

        private Vector3 SampleArchive(RevealReceipt draw,float age,EnergyRelease release,bool still)
        {
            int results=draw.Items;
            float pose=age,settle=RecordedEchoStory.SettleFor(results);
            var story=new RecordedEchoStory(pose,results);
            float clock=drawMoment.Pose;
            // The previous record arrives on the reader before the first
            // guide locks. It folds out of the way of the opening leaves.
            float seat=Smooth(.42f,2.14f,clock);
            Vector3 folio=EchoPath(Smooth(.36f,1.81f,clock));
            echoImprint.localPosition=folio;
            echoImprint.localScale=Vector3.one*(1-.79f*Smooth(.71f,1.69f,clock))*(1-.37f*story.Assembly);
            echoImprint.localRotation=Quaternion.Euler(-52*(1-seat),-13+28*seat,9*(1-seat));
            SampleEchoGuides(clock,story,still);
            for(int i=0;i<echoJaws.Length;i++)
            {
                float unlock=Smooth(RevealRhythm.At(i+1,true),RevealRhythm.At(i+1,true)+.29f,clock);
                float tilt=5*unlock+27*drawMoment.Load+84*story.Assembly+14*story.Release;
                echoJaws[i].localRotation=Quaternion.Euler(0,0,i==0?tilt:-tilt);
            }
            Vector3 mount=Vector3.Lerp(folio,EchoArrival,seat)+new Vector3(0,.104f,-.251f);
            FrameTheme(mount,age,still,.8f*Smooth(.55f,1.74f,clock));
            // The original two mounts left room for a book. The middle mount
            // of a three-part finale falls directly behind that same book.
            float shelve=Smooth(1.85f,2.72f,age);
            revealSubject.Root.localPosition+=new Vector3(0,-.10f,.79f)*shelve;
            Vector3 mark=echoTrace.InverseTransformPoint(LastDetail(revealSubject,true));
            Vector3 echoChargeOrigin=Vector3.Lerp(mount+Vector3.up*.251f,mark,still?0:CloseUp(age));
            PoseEchoSubjects(story,still);
            float lean=still?0:Smooth(.32f,1.28f,clock)*(1-Smooth(1.66f,2.39f,clock));
            float earnest=still?0:drawMoment.Load*(1-Smooth(.02f,.44f,age));
            float observe=still?0:Smooth(.78f,1.39f,age)*(1-Smooth(settle,draw.Duration,pose));
            var feet=new Vector3(-.60f+.16f*lean+.09f*earnest-.13f*story.Release,0,2.77f-.24f*lean-.12f*earnest+.13f*story.Release-.11f*observe);
            Pose(rewardActor,feet,-21-26*earnest-13*observe,Mathf.Max(.72f*lean,.71f*earnest)+.71f*story.Release,0,
                13*story.Release-6*observe-9*lean,story.Release*.64f);
            int focus=EchoFocus(pose,results);
            float resultAge=pose-RecordedEchoStory.ResultTurnAt(focus,results);
            float leave=focus+1<results?Smooth(1.92f,2.27f,resultAge):Smooth(settle-.20f,settle+.58f,pose);
            float prize=still || results==0?0:Smooth(-.18f,.41f,resultAge)*(1-leave);
            float impact=still || results==0?0:Smooth(0,.31f,age)*(1-Smooth(1.23f,2.18f,age));
            Vector3 device=Vector3.Lerp(folio,EchoArrival,seat);
            Vector3 hero=mount;
            if(results>0)
            {
                Transform item=echoActiveObjects[focus];
                hero=echoTrace.InverseTransformPoint(item.TransformPoint(echoObjectCenters[focus]));
                hero=Vector3.Lerp(EchoGateCenter(focus,results),hero,Smooth(RecordedEchoStory.MaterializeAfter,.48f,resultAge));
            }
            echoLamp.intensity=(Mathf.Lerp(1.12f,.37f,impact)+.56f*prize+.33f*story.Rest)*.52f;
            echoWindow.intensity=(Mathf.Lerp(.58f,.25f,impact)+.21f*story.Rest)*.64f;
            movieLight.transform.localPosition=Vector3.Lerp(device,hero,prize)+
                new Vector3(0,.30f,-.34f);
            // Move the point source back at impact. A point source inside
            // the shoe or page clips its colours before the actual strike.
            float approach=1-Smooth(0,.095f,age);
            movieLight.transform.localPosition=Vector3.Lerp(movieLight.transform.localPosition,
                mount+new Vector3(-.34f,.69f,-.87f),approach);
            movieLight.range=4.4f;
            movieLight.color=Color.Lerp(Color.Lerp(echoTint,EchoGold,impact),
                new Color(1f,.87f,.71f),prize);
            movieLight.intensity=.11f+(drawMoment.Held?.04f:.38f)*drawMoment.Charge+(.97f*release.Flash+.56f*release.Fire)*VisualPreferences.Draw.Light+.37f*prize;
            if(bloom!=null) bloom.Echo=still || SystemInfo.graphicsShaderLevel<35?0:(.065f*release.Flash+.069f*release.Fire)*VisualPreferences.Draw.Light;

            bool wide=still;
            float forward=wide?0:.46f*Smooth(.64f,1.57f,clock)+.54f*Smooth(1.70f,RevealRhythm.Hold(true),clock);
            float back=wide?0:Smooth(settle-.16f,draw.Duration-.32f,pose);
            float aspect=Mathf.Max(.30f,Mathf.Min(.58f,WorldCamera.aspect));
            float distance=Mathf.Max(3.0f,1.64f/aspect)+.53f*back-.75f*forward+.68f*impact*VisualPreferences.Draw.Kick+(wide?.78f:0);
            if(results>2) distance+=.48f*back;
            float lens=43f-6*forward+5*impact*VisualPreferences.Draw.Kick+4*back;
            Vector3 look=Vector3.Lerp(new Vector3(-.33f,1.51f,2.26f),new Vector3(.16f,1.46f,2.22f),forward);
            look=Vector3.Lerp(look,new Vector3(.03f,1.47f,2.27f),back);
            if(wide) look=new Vector3(-.08f,1.51f,2.26f);
            Vector3 camera=look+new Vector3(Mathf.Lerp(-.53f,.22f,forward),.87f-.22f*forward+.12f*back,-distance);
            if(!wide)
            {
                float focusOnAction=seat*(1-Smooth(.01f,.43f,age));
                Vector3 shift=new Vector3((mount.x-look.x)*focusOnAction,.286f*focusOnAction,0);
                look+=shift;
                camera+=shift;
                GatherCamera(ref camera,ref lens);
                FocusLastDetail(pose,true,revealSubject.Motif,mark,ref look,ref camera,ref lens);
            }
            if(!wide && prize>0)
            {
                const float prizeLens=33f;
                float size=EchoGateSize(results);
                // A distinct portrait shot follows the object from the gate to its mount.
                float closeDistance=Mathf.Max(1.64f,size*.89f/(aspect*2*Mathf.Tan(prizeLens*Mathf.Deg2Rad*.5f)*.57f));
                Vector3 detailLook=hero-Vector3.up*(size*.14f);
                Vector3 detailCamera=detailLook+new Vector3(.09f,.12f,-closeDistance);
                camera=Vector3.Lerp(camera,detailCamera,prize);
                look=Vector3.Lerp(look,detailLook,prize);
                lens=Mathf.Lerp(lens,prizeLens,prize);
            }
            WorldCamera.fieldOfView=lens;
            WorldCamera.transform.position=echoTrace.TransformPoint(camera);
            WorldCamera.transform.LookAt(echoTrace.TransformPoint(look));
            FitDrawFrame(age,prize,focus);
            float spread=Smooth(0,.85f,age);
            Vector3 worldSeat=echoTrace.TransformPoint(Vector3.Lerp(echoChargeOrigin,EchoArrival,Smooth(.10f,1.12f,age)));
            SampleScenicEnergy(energy,worldSeat,1.101f,age<0?GatherTint:EchoGold,
                drawMoment.Held?0:.71f*drawMoment.Charge,release,drawSeed);
            echoFire.transform.localPosition=EchoArrival+new Vector3(.018f,.33f+spread*.48f,.42f);
            echoFire.transform.rotation=WorldCamera.transform.rotation*Quaternion.Euler(0,-13,-18);
            echoFire.transform.localScale=new Vector3(.89f+spread*.99f,1.09f+spread*.82f,1);
            CaseEffect(echoFire,0,Color.Lerp(new Color(1.64f,1.25f,.76f),new Color(.86f,.93f,1.59f),spread),
                release.Fire*.88f,spread*63,age,drawSeed);
            echoCore.transform.localPosition=EchoArrival+new Vector3(0,.082f,-.082f);
            echoCore.transform.rotation=WorldCamera.transform.rotation;
            echoCore.transform.localScale=new Vector3(.49f,.36f,1)*(1+.18f*release.Flash);
            CaseEffect(echoCore,1,new Color(1.61f,1.54f,1.36f),release.Flash*.78f,0,age,drawSeed);
            return worldSeat;
        }
    }
}
