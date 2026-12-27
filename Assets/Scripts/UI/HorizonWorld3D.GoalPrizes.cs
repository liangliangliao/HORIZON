using System.Collections.Generic;
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    // Bind the original two reveal renderers to player-owned traces instead of a card inventory.
    public sealed partial class HorizonWorld3D
    {
        private Transform[] prizePieces,prizeSockets,prizeBeams,echoSockets;
        private Vector3[] prizeLandings;
        private int caseGainCount;
        private MaterialPropertyBlock effectProperties;
        private Renderer[] echoSocketInsets;
        private EchoAperture[] echoApertures;
        private readonly List<Transform> echoActiveObjects=new List<Transform>();
        private readonly List<float> echoObjectScales=new List<float>(), echoObjectHeights=new List<float>();
        private readonly List<Vector3> echoObjectCenters=new List<Vector3>();
        private Transform echoTrace,echoResult;
        private Material caseEffectMaterial;
        private ScenicEnergy energy;
        private float drawSeed,previousDrawTime;
        private AudioClip drawStrike,drawChime;
        private AudioSource goalAudio;
        private Transform focusGem;

        private Transform BuildRelic(Transform parent,GoalFilm film)
        {
            var holder=Group(film.relic,parent);
            var prefab=string.IsNullOrEmpty(film.asset)?null:Resources.Load<GameObject>("GoalArt/"+film.asset+"-relic");
            if (prefab != null)
            {
                Instantiate(prefab,holder,false);
                return holder;
            }
            // Seals use the same mount, with a different 3D silhouette for each act.
            Sculpt(holder,"Medallion",goalRim,Vector3.zero,Vector3.one,gold);
            Orbit(holder,P(0,0,-.013f),.78f,portalLight);
            var face=Disc(holder,P(0,0,.04f),.41f,.11f,goalInk);
            face.localRotation=Quaternion.Euler(90,0,0);
            for(int j=0;j<12;j++)
            {
                float a=j*Mathf.PI/6;
                Gem(holder,P(.45f*Mathf.Cos(a),.45f*Mathf.Sin(a),-.058f),.055f,j%3==0?warmLight:ivory);
            }
            var symbol=Group("Motif",holder);
            symbol.localPosition=P(0,0,-.125f);
            void Bar(float x,float y,float w,float h,float a,Material tint)
            {
                Box(symbol,"Inlay",P(x,y),P(w,h,.075f),tint).localRotation=Quaternion.Euler(0,0,a);
            }
            switch(film.id)
            {
                case "verify":
                    Bar(-.087f,-.075f,.27f,.092f,-46,teal); Bar(.092f,.011f,.46f,.092f,52,warmLight); break;
                case "project": case "orient": case "choose":
                    Orbit(symbol,Vector3.zero,.49f,teal);
                    Bar(0,0,.082f,.59f,film.id=="project"?-47:film.id=="choose"?32:0,warmLight);break;
                case "learn": case "recover": case "care":
                    Gem(symbol,Vector3.zero,.53f,film.id=="care"?pink:goalBlue);break;
                case "consult": case "cooperate":
                    Orbit(symbol,P(-.108f,0),.33f,teal); Orbit(symbol,P(.108f,0,-.025f),.33f,warmLight); break;
                case "commit": case "create":
                    for(int i=0;i<4;i++) Bar((i%2-.5f)*.214f,(i/2-.5f)*.214f,.165f,.165f,0,i==3?warmLight:teal);
                    break;
                default:
                    for(int i=0;i<3;i++) Bar(.159f*(i-1),.071f*(i-1),.11f,.16f+i*.083f,0,i==2?warmLight:teal);
                    break;
            }
            return holder;
        }

        public void BeginGoalDraw(GoalReceipt draw,GoalFilms films)
        {
            BeginGoalStage();
            caseGainCount=draw.Items;
            drawSeed=draw.Seed;
            previousDrawTime=-1;
            if(caseEffectMaterial==null)
            {
                effectProperties=new MaterialPropertyBlock();
                caseEffectMaterial=new Material(Resources.Load<Shader>("HorizonCaseEnergy"));
                materials.Add(caseEffectMaterial);
                goalAudio=gameObject.AddComponent<AudioSource>();
                goalAudio.playOnAwake=false;
                drawStrike=LoadRevealRecording("RevealStrike");
                drawChime=LoadRevealRecording("RevealChime");
            }
            energy=CreateScenicEnergy(goalStage);
            focusGem=Gem(goalStage,P(0,1.08f),.4f,warmLight);
            Disc(goalStage,P(0,.21f),1.29f,.39f,goalInk);
            Disc(goalStage,P(0,.42f),1.23f,.048f,gold);
            Disc(goalStage,P(0,.47f),1.19f,.084f,goalStone);
            Orbit(goalStage,P(0,.5f),2.19f,portalLight,true);
            if(!draw.Echo)
            {
                goalSet.localPosition=P(0,.49f);
                prizePieces=new Transform[caseGainCount];
                prizeBeams=new Transform[caseGainCount];
                prizeSockets=new Transform[caseGainCount];
                prizeLandings=new Vector3[caseGainCount];
                for(int i=0;i<caseGainCount;i++)
                {
                    float lane=caseGainCount==1?0:Mathf.Lerp(-1,1,i/(caseGainCount-1f))*PracticeGainSpan(caseGainCount);
                    prizeLandings[i]=P(lane,.39f,-.18f);
                    prizePieces[i]=BuildRelic(goalSet,films.Find(draw.Relics[i]));
                    prizeSockets[i]=Disc(goalSet,P(lane,.059f,-.18f),.36f,.11f,teal);
                    prizeBeams[i]=Orbit(goalSet,P(lane,.42f,-.14f),.77f,warmLight);
                }
            }
            else
            {
                echoTrace=goalSet;
                echoTrace.localPosition=P(-.03f,-.65f,-2.36f);
                echoResult=Group("Returned traces",echoTrace);
                echoApertures=new EchoAperture[caseGainCount];
                echoSockets=new Transform[caseGainCount];
                echoSocketInsets=new Renderer[caseGainCount];
                echoActiveObjects.Clear(); echoObjectHeights.Clear(); echoObjectScales.Clear(); echoObjectCenters.Clear();
                BuildEchoApertures(goalInk,gold,teal);
                for(int i=0;i<caseGainCount;i++)
                {
                    var socket=Disc(echoTrace,Vector3.zero,caseGainCount>1?.236f:.41f,.107f,goalStone);
                    echoSockets[i]=socket;
                    echoSocketInsets[i]=Orbit(socket,P(0,.53f),.96f,teal,true).GetComponent<Renderer>();
                    echoActiveObjects.Add(BuildRelic(echoResult,films.Find(draw.Relics[i])));
                    echoObjectHeights.Add(.52f);
                    echoObjectScales.Add(1.34f);
                    echoObjectCenters.Add(Vector3.zero);
                }
            }
        }

        public Vector2 SampleGoalDraw(GoalReceipt draw,float time,EnergyRelease release,bool still)
        {
            float age=Mathf.Max(0,time);
            float focus=Smooth(1.8f,2.8f,age);
            var seam=goalStage.TransformPoint(P(0,1.07f));
            int n=draw.Items;
            float kick=still?0:ImmersiveMotion.Punch(age,.49f);
            AimGoalCamera(P(0,.51f-.075f*focus),Mathf.Lerp(3.48f,n>1?3.12f:2.54f,focus)-.37f*kick,
                (still?0:Mathf.Lerp(-9,4,Smooth(.19f,draw.Duration,age))),9-3*focus);
            focusGem.localRotation=Quaternion.Euler(0,age*135,0);
            focusGem.localScale=Vector3.one*(.31f+release.Fire*.39f)*(1-Smooth(1.41f,2.38f,age));
            SampleScenicEnergy(energy,seam,.536f,draw.Echo?EchoCyan:EchoGold,0,release,drawSeed);
            if (draw.Echo) PoseEchoSubjects(new RecordedEchoStory(age,n),still);
            else for(int i=0;i<n;i++)
                SamplePracticeGain(i,age-PracticeRewardCinematic.PrizeTime-i*PracticeRewardCinematic.ObjectSpacing,still);
            if (!still && preferences.sound)
            {
                if(previousDrawTime<0 && drawStrike!=null) goalAudio.PlayOneShot(drawStrike,.63f);
                for(int i=0;i<n;i++) if(previousDrawTime<draw.Contact(i) && age>=draw.Contact(i) && drawChime!=null)
                    goalAudio.PlayOneShot(drawChime,.62f);
            }
            previousDrawTime=age;
            return WorldCamera.WorldToViewportPoint(seam);
        }
    }
}
