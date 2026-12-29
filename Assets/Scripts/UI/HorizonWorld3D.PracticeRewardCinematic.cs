// Restored from HORIZON c283f7f. See docs/REVEAL_RESTORATION.md.
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private Transform practiceStage,actionTable,chamber;
        private HorizonActor rewardActor;
        private readonly Vector3 caseRest=new Vector3(.12f,.873f,-.05f);
        private readonly Renderer[] caseFire=new Renderer[3];
        private Renderer caseCore,caseWave;
        private readonly LineRenderer[] caseEmbers=new LineRenderer[18];
        private Light caseLight;

        private void BuildDay(RevealReceipt draw,GoalFilms films,RevealTheme theme)
        {
            practiceStage=goalStage;
            bool exterior=theme.Set==PracticeSet.Street || theme.Set==PracticeSet.Track;
            WorldCamera.backgroundColor=exterior ? new Color(.31f,.47f,.56f) : new Color(.09f,.14f,.19f);
            Box(practiceStage,"Floor",new Vector3(0,-.12f,1),new Vector3(15,.22f,13),exterior ? floor : wood);
            if (!exterior)
            {
                Box(practiceStage,"Back wall",new Vector3(0,2.1f,3.25f),new Vector3(11,4.3f,.14f),floor);
                for(int w=0;w<3;w++)
                    Box(practiceStage,"Window pane",new Vector3(-2.75f+w*.67f,2.06f,3.15f),new Vector3(.59f,1.92f,.06f),glass);
                Box(practiceStage,"Window sill",new Vector3(-2.08f,1.07f,3.06f),new Vector3(2.15f,.09f,.31f),ivory);
            }
            actionTable=Group("Action surface",practiceStage);
            actionTable.localPosition=new Vector3(.12f,0,0);
            DressPracticeSet(theme.Set);
            rewardActor=Person("Practitioner",practiceStage,Vector3.zero,cloth).GetComponent<HorizonActor>();
            rewardActor.enabled=false;
            DimPracticeScenery();
            chamber=Group("Released objects",actionTable);
            chamber.localPosition=caseRest;
            revealSubject=BuildTheme(actionTable,theme,false);
            if(theme.Set==PracticeSet.Street || theme.Set==PracticeSet.Track)
            {
                Box(actionTable,"Trackside marker",new Vector3(.12f,.42f,0),new Vector3(.13f,.84f,.13f),teal);
                Box(actionTable,"Marker surface",new Vector3(.12f,.82f,0),new Vector3(1.29f,.086f,.73f),dark);
            }
            int count=draw.Items;
            prizePieces=new Transform[count];
            prizeLandings=new Vector3[count];
            prizeSockets=new Transform[count];
            prizeBeams=new Transform[count];
            PracticeProp[] symbols={PracticeProp.Shoe,PracticeProp.Flower,PracticeProp.Book,PracticeProp.Cup,PracticeProp.Coin,PracticeProp.Model};
            Color[] colors={new Color(.21f,1,.76f),new Color(1,.42f,.26f),new Color(.43f,.66f,1),
                new Color(.98f,.52f,.70f),new Color(1,.70f,.13f),new Color(.74f,.52f,1)};
            for(int i=0;i<count;i++)
            {
                int axis=prizeAxes[i];
                float angle=count==1?0:Mathf.Lerp(-1.10f,1.10f,i/(float)(count-1));
                prizeLandings[i]=new Vector3(PracticeGainSpan(count)*angle/1.10f,.018f,-.33f+Mathf.Abs(angle)*.087f);
                prizePieces[i]=CustomPrize(chamber,draw,films,i) ?? PracticeObject(chamber,symbols[axis]);
                var socket=Group(draw.Labels[i]+" landing",chamber);
                socket.localPosition=prizeLandings[i]-Vector3.up*.055f;
                Disc(socket,"Foot",Vector3.zero,.32f,dark);
                Disc(socket,"Gold lip",Vector3.up*.024f,.28f,gold);
                var beam=Shape(socket,"Column of light",PrimitiveType.Quad,new Vector3(0,.35f,.08f),new Vector3(.31f,.68f,1),rayMaterial);
                effectProperties.Clear();
                effectProperties.SetColor("_Column",colors[axis]);
                beam.GetComponent<Renderer>().SetPropertyBlock(effectProperties);
                effectProperties.Clear();
                prizeBeams[i]=beam; prizeSockets[i]=socket;
                socket.gameObject.SetActive(false);
            }
            Transform effects = Group("Case energy effects", actionTable);
            energy = CreateScenicEnergy(effects);
            caseCore = CaseQuad(effects, "Release core");
            caseWave = CaseQuad(effects, "Tabletop impact wake");
            caseWave.transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < caseFire.Length; i++) caseFire[i] = CaseQuad(effects, "Case flame layer " + i);
            for (int i = 0; i < caseEmbers.Length; i++) caseEmbers[i] = CaseRibbon(effects, "Release ember " + i);
            caseLight = Group("Case light on desk and cast", effects).gameObject.AddComponent<Light>();
            caseLight.type = LightType.Point;
            caseLight.range = 4.6f;
            caseLight.shadows = LightShadows.None;
        }

        private void DimPracticeScenery()
        {
            WorldCamera.backgroundColor=new Color(.045f,.026f,.086f);
            foreach(Renderer surface in practiceStage.GetComponentsInChildren<Renderer>(true))
            {
                var paint=surface.sharedMaterial;
                if(paint==null || paint.shader.name!="HORIZON/LitColor") continue;
                surface.GetPropertyBlock(effectProperties);
                Color c=paint.GetColor("_Color");
                effectProperties.SetColor("_Color",new Color(c.r*.32f,c.g*.23f,c.b*.4f,c.a));
                effectProperties.SetColor("_Emission",paint.GetColor("_Emission")*.18f);
                surface.SetPropertyBlock(effectProperties);
            }
        }

        private Vector3 SampleDay(float age,EnergyRelease release,bool reduced)
        {
            float prizeAge=age-PracticeRewardCinematic.PrizeTime;
            float detail=reduced || caseGainCount==0?0:Smooth(.02f,.45f,prizeAge)*(1-Smooth(1.97f,2.92f,prizeAge));
            FrameTheme(caseRest,age,reduced,1);
            float lean=reduced?0:Smooth(.29f,1.24f,drawMoment.Pose)*(1-Smooth(0,.11f,age));
            float recoil=reduced || caseGainCount==0?0:Smooth(.021f,.15f,age)*(1-Smooth(.24f,.61f,age));
            float approach=reduced?0:Smooth(.66f,1.47f,age);
            var feet=new Vector3(-.58f+.21f*lean-.21f*recoil+.13f*approach,0,.49f-.30f*lean+.31f*recoil-.05f*approach);
            Pose(rewardActor,feet,-26+16*recoil,lean*.8f+.65f*approach,0,-11*lean+15*recoil,lean*.4f+recoil);
            Vector3 center=actionTable.TransformPoint(caseRest+new Vector3(.01f,.33f,-.065f));
            float push=reduced?0:.65f*Smooth(.32f,1.45f,drawMoment.Pose)+
                .35f*Smooth(RevealRhythm.At(1,false),RevealRhythm.Hold(false)-.12f,drawMoment.Pose);
            float pull = reduced ? 0 : .84f*Smooth(.04f,.31f,age)+.16f*Smooth(.59f,1.26f,age);
            float kick = reduced ? 0 : VisualPreferences.Draw.Kick * Smooth(0,.065f,age)*(1-Smooth(.072f,.28f,age));
            float lens = 45 - 7 * push * (1 - pull) + 2.8f*kick;
            float aspect = Mathf.Max(.27f, WorldCamera.aspect);
            float distance = Mathf.Max(2.85f, 1.63f / aspect) + .32f * pull - .36f * push * (1 - pull)
                - .10f*kick;
            float side = Mathf.Lerp(-1.26f,-.58f,push) + .96f * pull;
            if (reduced) side = .22f;
            Vector3 look = center + new Vector3(-.15f-.105f*push+.23f*pull,-.12f-.058f*pull+.04f*kick,.06f);
            look.x+=.212f*push*(1-pull);
            Vector3 camera=look+new Vector3(side,
                .94f-.43f*push+.47f*pull,-distance);
            GatherCamera(ref camera,ref lens);
            Vector3 mark=LastDetail(revealSubject,false);
            if(!reduced) FocusLastDetail(age,false,revealSubject.Motif,mark,ref look,ref camera,ref lens);
            for(int axis=0;axis<prizePieces.Length;axis++)
            {
                if(prizePieces[axis]==null) continue;
                float offset=reduced?0:axis*PracticeRewardCinematic.ObjectSpacing;
                SamplePracticeGain(axis,prizeAge-offset,reduced);
            }
            if(detail>0)
            {
                // The lens is vertical. Fit both outside lanes and the projected radius
                // of a rotated book at maximum lift, including room for the camera tilt.
                const float closeLens=36f;
                Vector3 prizeLook=prizePieces[0].position+Vector3.up*.016f;
                prizeLook.x=chamber.position.x;
                float halfWidth=PracticeGainSpan(caseGainCount)+.26f*PracticeGainScale(caseGainCount)+.055f;
                float fit=halfWidth/(aspect*Mathf.Tan(.5f*closeLens*Mathf.Deg2Rad));
                Vector3 prizeCamera=prizeLook+new Vector3(-.10f,.28f,-Mathf.Max(1.35f,fit));
                look=Vector3.Lerp(look,prizeLook,detail);
                camera=Vector3.Lerp(camera,prizeCamera,detail);
                lens=Mathf.Lerp(lens,closeLens,detail);
            }
            WorldCamera.fieldOfView=lens;
            WorldCamera.transform.position=camera;
            WorldCamera.transform.LookAt(look);
            FitDrawFrame(age,detail,-1);

            Vector3 seam=revealSubject.Root.localPosition+new Vector3(0,.31f,-.10f);
            if(!reduced) seam=Vector3.Lerp(seam,actionTable.InverseTransformPoint(mark),CloseUp(age));
            SamplePracticeCaseLight(age,release,seam,detail,reduced,SystemInfo.graphicsShaderLevel<35);
            return actionTable.TransformPoint(seam);
        }

        private void SamplePracticeCaseLight(float elapsed,EnergyRelease release,Vector3 seam,float detail,bool reduced,bool low)
        {
            float seed=drawSeed;
            Color light=elapsed<0?GatherTint:new Color(1,.51f,.16f);
            float contact=0;
            for(int i=0;i<caseGainCount;i++)
                contact=Mathf.Max(contact,ImmersiveMotion.Punch(elapsed-PracticeRewardCinematic.LandingTime-i*PracticeRewardCinematic.ObjectSpacing,.23f));
            Vector3 key=seam+new Vector3(0,.22f*release.Fire+.02f,-.24f);
            key=Vector3.Lerp(seam+new Vector3(-.28f,.34f,-.84f),key,Smooth(0,.095f,elapsed));
            if(detail>0)
                key=Vector3.Lerp(key,actionTable.InverseTransformPoint(prizePieces[0].position)+
                    new Vector3(-.18f,.34f,-.28f),detail);
            caseLight.transform.localPosition=key;
            caseLight.color = Color.Lerp(light, new Color(1, .89f, .71f), release.Flash);
            caseLight.intensity=reduced?.26f:.10f+.33f*detail+.23f*contact+
                VisualPreferences.Draw.Light*((drawMoment.Held?.09f:.44f)*drawMoment.Charge+release.Flash*1.72f+release.Fire*.63f);
            if (bloom != null) bloom.Echo = low || reduced ? 0 : (release.Flash * .27f + release.Fire * .21f)*VisualPreferences.Draw.Light;
            Vector3 worldSeam = actionTable.TransformPoint(seam);
            SampleScenicEnergy(energy, worldSeam, .012f, light,drawMoment.Held?0:.74f*drawMoment.Charge,release,seed);

            Quaternion view = WorldCamera.transform.rotation;
            caseCore.transform.localPosition = seam + new Vector3(0, .035f, -.095f);
            caseCore.transform.rotation = view;
            caseCore.transform.localScale = Vector3.Lerp(new Vector3(.27f,.11f,1),new Vector3(.82f,.57f,1),
                release.Flash)*(1 + release.Flash*.68f);
            CaseEffect(caseCore, 1, Color.Lerp(light * .83f, new Color(2.4f, 1.99f, 1.55f), release.Flash),
                release.Flash+(drawMoment.Held?.055f:.24f)*drawMoment.Charge, 0, elapsed, seed);

            for (int i = 0; i < caseFire.Length; i++)
            {
                Renderer plume = caseFire[i];
                float spread = .64f*Smooth(0,.38f,elapsed)+.36f*Smooth(.33f,1.48f,elapsed);
                plume.transform.localPosition = seam + new Vector3((i == 0 ? 0 : i == 1 ? -.22f : .20f) * spread,
                    .19f + .33f * spread, i == 0 ? -.14f : i == 1 ? .25f : -.26f);
                plume.transform.rotation = view * Quaternion.Euler(0, (i - 1) * 31, (i - 1) * (18 + 14 * spread));
                float size = Mathf.Lerp(1.26f, 2.08f, spread) * (i == 0 ? 1 : .81f);
                plume.transform.localScale = new Vector3(size, size * 1.19f, 1);
                float opacity = i < (low?1:3)?release.Fire*(i==0?.67f:.37f):0;
                CaseEffect(plume, 0, new Color(2.05f, 1.41f, .93f), opacity, 63 * spread, elapsed, seed);
            }

            // The released energy keeps its launch point while the case recoils.
            Vector3 origin = caseRest + new Vector3(.015f, .31f, -.115f);
            caseWave.transform.localPosition = new Vector3(origin.x, caseRest.y + .018f, origin.z);
            float waveSize = Mathf.Lerp(.30f, 2.12f, Smooth(.06f, 1.12f, elapsed));
            caseWave.transform.localScale = new Vector3(waveSize, waveSize * .84f, 1);
            CaseEffect(caseWave, 2, new Color(1.24f, .47f, .105f), release.Wave * .82f, 0, elapsed, seed);


            for (int i = 0; i < caseEmbers.Length; i++)
            {
                float age = elapsed - (i % 6) * .027f;
                LineRenderer spark = caseEmbers[i];
                if (reduced || age <= 0 || age >= 1.38f || i >= Mathf.RoundToInt((low?6:9+3*3)*VisualPreferences.Draw.Sparks))
                {
                    spark.gameObject.SetActive(false);
                    continue;
                }
                float opacity = Mathf.Clamp01(age * 29) * (1 - Smooth(.27f, 1.38f, age)) * .92f;
                float angle = i * 2.39996f + seed * 7;
                Vector3 velocity = new Vector3(Mathf.Cos(angle) * (1.0f + .11f * (i % 7)),
                    .83f + .24f * (i % 6), Mathf.Sin(angle) * (.63f + .15f * (i % 4)));
                spark.widthMultiplier = .013f + .006f * (i % 4);
                float tail = Mathf.Max(0, age - .08f);
                spark.SetPosition(0, origin + velocity * age - Vector3.up * (1.21f * age * age));
                spark.SetPosition(1, origin + velocity * tail - Vector3.up * (1.21f * tail * tail));
                CaseEffect(spark, 3, Color.Lerp(new Color(2.4f, 1.26f, .32f), new Color(.72f, .22f, .05f), age),
                    opacity, 0, age, seed);
            }
        }

    }
}
