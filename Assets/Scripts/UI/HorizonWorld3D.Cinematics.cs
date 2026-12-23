using System;
using System.Collections.Generic;
using System.Linq;
using Horizon.Game;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Cinemachine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        public CinematicDirector Cinematics { get; private set; }
        private Transform cinematicStage, moviePlayer, movieFuture, movieFriend, movieAnchor, movieBarrier;
        private readonly List<Transform> movieNodes = new List<Transform>(), movieTiles = new List<Transform>(), movieFragments = new List<Transform>(), movieOrbit = new List<Transform>();
        private readonly List<LineRenderer> movieLines = new List<LineRenderer>(), pastLines = new List<LineRenderer>();
        private ParticleSystem movieParticles;
        private Light movieLight;
        private RewardPlan moviePlan;
        private CinematicPhase moviePhase;
        private float moviePhaseTime, movieImpactTime;
        private Vector3 savedCameraPosition, savedCameraLook;
        private Rect savedCameraRect;
        private float savedFov, savedFog;
        private AudioClip impactTone, nodeTone, heartbeatTone;
        private readonly Dictionary<DomainEventKind, AudioClip> cinematicTones = new Dictionary<DomainEventKind, AudioClip>();
        private MaterialPropertyBlock movieProperties;
        private readonly Dictionary<Transform, Renderer[]> movieRenderers = new Dictionary<Transform, Renderer[]>();
        private readonly Dictionary<Transform, Color> movieColors = new Dictionary<Transform, Color>();
        private bool movieMuted;
        private CinemachineBrain cinematicBrain;
        private CinemachineCamera cinematicCamera;

        private void InitializeCinematics()
        {
            Cinematics = gameObject.AddComponent<CinematicDirector>(); Cinematics.Initialize(this);
            cinematicBrain = WorldCamera.gameObject.AddComponent<CinemachineBrain>();
            cinematicBrain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate; cinematicBrain.IgnoreTimeScale = true;
            cinematicBrain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
            cinematicCamera = new GameObject("HORIZON cinematic shot rig").AddComponent<CinemachineCamera>();
            cinematicCamera.transform.SetParent(transform, false); cinematicCamera.gameObject.SetActive(false);
            cinematicStage = Group("HORIZON cinematic stage"); cinematicStage.localPosition = new Vector3(32,0,0);
            movieProperties = new MaterialPropertyBlock();
            effectProperties = new MaterialPropertyBlock();
            Box(cinematicStage,"Time space floor",new Vector3(0,-.3f,2),new Vector3(15,.25f,19),dark);
            moviePlayer=Person("Cinematic player",cinematicStage,new Vector3(0,0,-.5f),cloth);
            movieFuture=Person("Future self cut in",cinematicStage,new Vector3(0,0,6),ivory);
            movieFriend=Person("Relationship other person",cinematicStage,new Vector3(2.2f,0,2),teal);
            movieAnchor=Group("Victory anchor",cinematicStage);
            Ring(movieAnchor,"Possible future doorway",new Vector3(0,1.5f,6),1.35f,portalLight,true);
            // Everyday scene modules accompany the future, rather than a palace.
            Box(movieAnchor,"Future work desk",new Vector3(1.7f,.9f,6),new Vector3(1.45f,.12f,.7f),wood);
            Box(movieAnchor,"Future open task",new Vector3(1.7f,1.15f,6),new Vector3(.52f,.42f,.07f),teal);
            Box(movieAnchor,"Living room floor",new Vector3(1.1f,-.15f,6.1f),new Vector3(4,.1f,2.5f),wood);
            Box(movieAnchor,"Room back wall",new Vector3(1.1f,1.25f,7.3f),new Vector3(4,2.7f,.12f),ivory);
            Box(movieAnchor,"Window recess",new Vector3(.3f,1.7f,7.2f),new Vector3(1.5f,1.1f,.07f),teal);
            Box(movieAnchor,"Window mullion",new Vector3(.3f,1.7f,7.14f),new Vector3(.06f,1.1f,.05f),ivory);
            Box(movieAnchor,"Reading seat",new Vector3(1.8f,.47f,5.25f),new Vector3(.55f,.15f,.55f),teal);
            Box(movieAnchor,"Reading chair back",new Vector3(1.8f,.86f,5.02f),new Vector3(.55f,.75f,.09f),teal);
            for(int i=0;i<4;i++) Box(movieAnchor,"Desk support "+i,new Vector3(1.7f+(i%2==0?-.6f:.6f),.42f,6+(i<2?-.26f:.26f)),new Vector3(.07f,.85f,.07f),wood);
            for(int i=0;i<3;i++) Box(movieAnchor,"Study book "+i,new Vector3(2.1f,1.01f+i*.07f,6),new Vector3(.3f,.05f,.4f),i%2==0?ivory:teal);
            movieBarrier=Box(cinematicStage,"Historical interruption",new Vector3(0,.1f,2),new Vector3(1.7f,.1f,.3f),gold);
            for(int i=0;i<24;i++)
            {
                movieTiles.Add(Box(cinematicStage,"Path step "+i,new Vector3(0,-.09f,-1+i*.34f),new Vector3(1.25f,.09f,.3f),floor));
                movieNodes.Add(Shape(cinematicStage,"Causal node "+i,PrimitiveType.Sphere,Vector3.zero,Vector3.one*.16f,teal));
                movieLines.Add(CausalLine(cinematicStage,"Cause beam "+i,Vector3.zero,Vector3.forward,portalLight,.028f));
            }
            for(int i=0;i<5;i++) pastLines.Add(CausalLine(cinematicStage,"Recorded interrupted timeline "+i,Vector3.zero,Vector3.forward,glass,.04f));
            for(int i=0;i<32;i++) movieFragments.Add(Box(cinematicStage,"Time fracture fragment "+i,Vector3.zero,new Vector3(.16f,.045f,.3f),teal));
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                movieOrbit.Add(Shape(cinematicStage,"Future orbit "+MasterSpecification.OrbitNames[i],PrimitiveType.Sphere,
                    new Vector3(Mathf.Cos(a)*2,1.7f+Mathf.Sin(a)*1.1f,4.2f),Vector3.one*.22f,dark));
            }
            movieLight=new GameObject("Cinematic warm state",typeof(Light)).GetComponent<Light>();
            movieLight.transform.SetParent(cinematicStage,false); movieLight.transform.localPosition=new Vector3(0,3,0);
            movieLight.type=LightType.Point; movieLight.range=10; movieLight.shadows=LightShadows.None;
            var particleObject=new GameObject("Pooled cinematic impact",typeof(ParticleSystem)); particleObject.transform.SetParent(cinematicStage,false);
            movieParticles=particleObject.GetComponent<ParticleSystem>(); var main=movieParticles.main;
            main.playOnAwake=false; main.loop=false; main.startLifetime=.8f; main.startSpeed=3; main.startSize=.08f;
            main.maxParticles=128; main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=movieParticles.emission; emission.enabled=false;
            var shape=movieParticles.shape; shape.shapeType=ParticleSystemShapeType.Sphere; shape.radius=.15f;
            var renderer=movieParticles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=portalLight; renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            InitializeCinematicStaging();
            InitializeJackpotStage();
            renderer.renderMode=ParticleSystemRenderMode.Mesh; renderer.mesh=rewardStar; renderer.sharedMaterial=teal;
            main.startRotation3D=true;
            main.startRotationX=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            main.startRotationY=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            main.startRotationZ=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            var spin=movieParticles.rotationOverLifetime; spin.enabled=true; spin.separateAxes=true;
            spin.x=1.3f; spin.y=2.1f; spin.z=.8f;
            var shrink=movieParticles.sizeOverLifetime; shrink.enabled=true;
            shrink.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
            cinematicStage.gameObject.SetActive(false);
            impactTone=ShortCueTone("Synchronous low impact",65,.24f); nodeTone=ShortCueTone("Causal node hit",220,.12f); heartbeatTone=ShortCueTone("Quiet heartbeat",48,.16f);
        }
        private AudioClip ShortCueTone(string name,float frequency,float duration)
        {
            const int rate=22050; var samples=new float[(int)(duration*rate)];
            bool low=frequency<90;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,progress=t/duration;
                float attack=Mathf.Min(1,t/.004f),release=Mathf.Min(1,(duration-t)/.025f);
                float envelope=attack*release*Mathf.Exp(-t*(low?9:15));
                float phase=2*Mathf.PI*frequency*(t-(low?.38f:.08f)*t*t/duration);
                float fundamental=Mathf.Sin(phase),harmonic=Mathf.Sin(phase*(low?2:2.76f));
                float shimmer=Mathf.Sin(phase*4.17f)*Mathf.Exp(-t*35);
                samples[i]=Mathf.Clamp((fundamental*.56f+harmonic*.17f+shimmer*.1f)*envelope,-.85f,.85f);
            }
            AudioClip clip=AudioClip.Create(name,samples.Length,1,rate,false); clip.SetData(samples,0); sounds.Add(clip); return clip;
        }
        public void BeginCinematic(RewardPlan plan,bool fullscreen)
        {
            EndImaginationScene(); moviePlan=plan; moviePhase=CinematicPhase.Anticipation; moviePhaseTime=0;
            cinematicOverviewRequested=false;
            movieImpactTime=plan.Cues.First(c=>!c.NodeHit && c.Phase==CinematicPhase.Impact).Time;
            savedCameraPosition=cameraPosition; savedCameraLook=cameraLook; savedCameraRect=WorldCamera.rect;
            savedFov=WorldCamera.fieldOfView; savedFog=RenderSettings.fogDensity;
            if(systemScenery!=null) systemScenery.gameObject.SetActive(false);
            // The scene itself occupies the complete phone. Typography and
            // controls are translucent overlays; they no longer crop the movie
            // into a narrow strip between two black UI regions.
            cinematicStage.gameObject.SetActive(true); WorldCamera.rect=new Rect(0,0,1,1);
            cinematicCamera.gameObject.SetActive(true);
            movieFuture.localPosition = new Vector3(0,0,6); movieFuture.localScale = Vector3.one;
            movieAnchor.localPosition = Vector3.zero; ResetMovieColor(movieAnchor);
            movieAnchor.Find("Future work desk").localScale=new Vector3(1.45f,.12f,.7f);
            movieAnchor.Find("Future work desk").gameObject.SetActive(true); movieAnchor.Find("Future open task").gameObject.SetActive(true);
            moviePlayer.gameObject.SetActive(true); moviePlayer.localPosition=new Vector3(0,0,-.5f); moviePlayer.localRotation=Quaternion.Euler(0,180,0);
            moviePlayer.localScale=Vector3.one; ResetMovieColor(moviePlayer); ResetMovieColor(movieFuture); ResetMovieColor(movieFriend);
            moviePlayer.GetComponent<HorizonActor>().SetNeutral(); moviePlayer.GetComponent<HorizonActor>().Walking=false;
            moviePlayer.GetComponent<HorizonActor>().TiredUntil=0; moviePlayer.GetComponent<HorizonActor>().Pointing=false;
            movieFuture.gameObject.SetActive(false); movieFriend.gameObject.SetActive(plan.Objects.Any(o=>o.Kind==RewardObjectKind.ConnectionRing));
            movieAnchor.gameObject.SetActive(plan.Event.kind==DomainEventKind.VictoryAnchor || plan.Event.kind==DomainEventKind.Victory);
            movieBarrier.gameObject.SetActive(plan.Event.kind==DomainEventKind.PatternBroken);
            foreach(Transform x in movieFragments) x.gameObject.SetActive(false);
            foreach(LineRenderer x in pastLines) x.gameObject.SetActive(false);
            foreach(Transform x in movieOrbit) x.gameObject.SetActive(false);
            foreach(Transform x in movieNodes) { x.gameObject.SetActive(false); x.localScale=Vector3.one*.16f; }
            foreach(LineRenderer x in movieLines) { x.gameObject.SetActive(false); x.widthMultiplier=.028f; ResetMovieColor(x.transform); }
            foreach(Transform x in movieTiles) { x.gameObject.SetActive(true); x.localScale=new Vector3(1.25f,.09f,.3f); ResetMovieColor(x); }
            movieLight.intensity=0; movieLight.transform.localPosition=new Vector3(0,3,0); movieLight.range=10;
            if(plan.RecordedEcho)
            {
                movieParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                PrepareRecordedEcho();
                SampleCinematic(0);
                return;
            }
            PrepareRewardObjects(plan); PrepareCausalScene(); PrepareCinematicStaging();
            PrepareJackpotStage(plan,true);
            PrepareOrbitCinematic();
            if(plan.Event.kind==DomainEventKind.Victory) PrepareFutureDoor();
            PrepareCausalRelays();
            PrepareCinemaProduction();
            PrepareCinemaTension();
            PrepareImmersion();
            PrepareLifeAction();
            PrepareCinematicOverview();
            movieParticles.GetComponent<ParticleSystemRenderer>().sharedMaterial=spectacle.Style==RewardSpectacleStyle.Loss?pink:
                spectacle.Style==RewardSpectacleStyle.Legendary?gold:spectacle.Style==RewardSpectacleStyle.Mystery?rewardCrystal:teal;
            movieParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var budget = movieParticles.main; budget.maxParticles = ParticleBudget;
            movieParticles.Play();
            SampleCinematic(0);
        }
        private void PrepareCausalScene()
        {
            DomainEventKind kind=moviePlan.Event.kind; RewardReceipt receipt=moviePlan.Event.receipt;
            if(kind==DomainEventKind.Cascade || kind==DomainEventKind.CausalSingularity || kind==DomainEventKind.TimeEcho || kind==DomainEventKind.Overdrive)
            {
                int count=Mathf.Min(24,receipt?.causes.Count??0);
                for(int i=0;i<count;i++)
                {
                    Transform node=movieNodes[i]; node.gameObject.SetActive(true); node.name="D"+receipt.causes[i].day+" · "+receipt.causes[i].label;
                    node.localPosition=new Vector3(Mathf.Sin(i*1.6f)*1.5f,.7f+i*.07f,-1+i*.30f); SetMovieColor(node,Palette.Muted*.3f);
                    if(i>0) { movieLines[i].gameObject.SetActive(true); MovieLine(movieLines[i],movieNodes[i-1].localPosition,node.localPosition); }
                }
            }
            if(kind==DomainEventKind.PatternBroken)
            {
                int count=Mathf.Min(5,receipt?.pastFailures.Count??0);
                for(int i=0;i<count;i++) { pastLines[i].name=receipt.pastFailures[i].label; MovieLine(pastLines[i],new Vector3((i-2)*.8f,.06f,-2),new Vector3(0,.08f,2)); }
            }
            if(kind==DomainEventKind.RealityConvergence)
            {
                for(int i=0;i<3;i++) { movieLines[i].name=i==0?"IMAGINATION":i==1?"SIMULATION":"REALITY";
                    movieLines[i].gameObject.SetActive(true); MovieLine(movieLines[i],new Vector3((i-1)*3,.35f,-1),new Vector3((i-1)*1.6f,1.3f,3)); }
            }
            if(receipt?.predictionRecorded==true || kind==DomainEventKind.DecisionLocked)
            {
                for(int i=0;i<2;i++) { movieLines[i].gameObject.SetActive(true); MovieLine(movieLines[i],new Vector3((i-1)*.55f,.1f,-1),new Vector3((i-1)*1.5f,.3f,5)); }
            }
        }
        public void ApplyCinematicCue(CinematicCue cue)
        {
            if(moviePlan==null) return;
#if UNITY_EDITOR
            recordedSoundTime=cue.Time;
#endif
            if(cue.NodeHit)
            {
                if(cue.NodeIndex<movieNodes.Count) { SetMovieColor(movieNodes[cue.NodeIndex],Palette.Mint); MovieBurst(movieNodes[cue.NodeIndex].position,8); }
                CueSound(RelayVoice(cue.NodeIndex),.65f); MasterHaptics.Cue(28,80,preferences); return;
            }
            moviePhase=cue.Phase; moviePhaseTime=cue.Time;
            if(moviePlan.RecordedEcho) { ApplyRecordedEchoCue(cue); return; }
            if(cue.Phase==CinematicPhase.Charge) PlayTensionCharge();
            if(cue.Phase==CinematicPhase.Escalation && moviePlan.Event.kind==DomainEventKind.Overdrive)
                CueSound(nodeTone,.75f);
            if(cue.Phase==CinematicPhase.Charge && moviePlan.Event.tier==RewardTier.Mythic) CueSound(heartbeatTone,.5f);
            if(cue.Phase==CinematicPhase.HitStop)
            {
                foreach (HorizonActor actor in cinematicStage.GetComponentsInChildren<HorizonActor>(true)) actor.MotionRate=0;
                movieParticles.Pause(); movieMuted=true;
                audioSource.Stop(); if(ambience!=null) ambience.mute=true;
            }
            if(cue.Phase==CinematicPhase.HeroMoment && movieMuted) { movieMuted=false; UpdateAudio(); moviePlayer.GetComponent<HorizonActor>().MotionRate=1; movieParticles.Play(); }
            if(cue.Phase==CinematicPhase.Impact)
            {
                movieMuted=false; UpdateAudio();
                foreach (HorizonActor actor in cinematicStage.GetComponentsInChildren<HorizonActor>(true)) actor.MotionRate=1;
                movieParticles.Play();
                Vector3 hit=cinematicStage.TransformPoint(relayPlan?.MergeNode is CausalRelayNode merge ?
                    new Vector3(merge.X,merge.Y,merge.Z) : new Vector3(0,1.3f,2));
                float strength=cinematicEnergy?.Strength??0;
                bool celebrating=cinematicEnergy?.Celebrates==true;
                if(celebrating && moviePlan.Orbit==null && !moviePlan.RecordedEcho && (relayPlan==null || relayPlan.Nodes.Count==0 || relayPlan.MergeNode!=null))
                {
                    MovieBurst(hit,Mathf.RoundToInt(6+38*strength));
                    CueSound(ImpactVoice(moviePlan.Event.kind),.26f+.57f*strength);
                    if(moviePlan.Event.tier>=RewardTier.Major) PlayRevealShimmer(.22f+.3f*strength);
                    MasterHaptics.Impact(moviePlan.Event,preferences);
                    if(!preferences.reducedMotion) { shake=moviePlan.Event.tier>=RewardTier.Epic?.085f:.022f; if(bloom!=null) bloom.Echo=.45f*VisualPreferences.Draw.Light; }
                }
                bool losing = spectacle.Style==RewardSpectacleStyle.Loss;
                if(losing) moviePlayer.GetComponent<HorizonActor>().TiredUntil = Time.unscaledTime + moviePlan.Duration;
                else if(celebrating) moviePlayer.GetComponent<HorizonActor>().Celebrate();
                foreach(Transform node in movieNodes) if(node.gameObject.activeSelf) SetMovieColor(node,Palette.Mint);
            }
            if(LifeActionPlaying && cue.Phase==CinematicPhase.HeroMoment && !preferences.reducedMotion &&
                (cinemaTension==null || !cinemaTension.Enabled))
            {
                float silence=moviePlan.Cues.First(c=>!c.NodeHit && c.Phase==CinematicPhase.HitStop).Time;
                if(silence>cue.Time) PlayTensionCharge(silence-cue.Time);
                MasterHaptics.Cue(24,45,preferences);
            }
            if(cue.Phase==CinematicPhase.SecondReveal && moviePlan.Event.tier>=RewardTier.Epic)
            {
                movieFuture.gameObject.SetActive(true); movieFuture.GetComponent<HorizonActor>().Pointing=true;
                CueSound(nodeTone,.5f);
                if(cinemaTension!=null && cinemaTension.SourceCloseup) CueSound(impactTone,.33f);
                else if(cinematicEnergy!=null && cinematicEnergy.Celebrates && !moviePlan.RecordedEcho) PlayRevealShimmer(.6f);
            }
        }
        private void CueSound(AudioClip clip,float volume)
        {
            // Capture the mix before the monitor mute. Editor exports run with
            // sound off, while the actual audio device still obeys preferences.sound.
            volume *= VisualPreferences.Draw.CueLevel;
            // The ordinary UI shares a quiet 0.18 monitor bus. Give only these
            // two full-screen sequences more headroom over the room ambience.
            if(caseVisualStarted && caseLight!=null || moviePlan!=null && moviePlan.RecordedEcho)
                volume*=1.85f;
            if(volume <= 0 || clip == null) return;
#if UNITY_EDITOR
            if((moviePlan!=null || caseVisualStarted) && !paused && !movieMuted && !caseSilent && clip!=null)
                recordedCinemaSounds.Add(new RecordedCinemaSound { Time=recordedSoundTime,Volume=volume,Clip=clip });
#endif
            if(!paused && preferences.sound && !movieMuted) { audioSource.pitch=1; audioSource.PlayOneShot(clip,volume); }
        }
        private AudioClip ImpactVoice(DomainEventKind kind)
        {
            if(kind==DomainEventKind.PatternBroken || kind==DomainEventKind.RealityConvergence || kind==DomainEventKind.CausalSingularity) return impactTone;
            if(cinematicTones.TryGetValue(kind,out AudioClip clip)) return clip;
            float frequency=kind==DomainEventKind.TimeEcho?174:kind==DomainEventKind.FailAndAgain || kind==DomainEventKind.Comeback?85:110;
            clip=ShortCueTone(kind+" impact voice",frequency,kind==DomainEventKind.FailAndAgain?.6f:.25f); cinematicTones.Add(kind,clip); return clip;
        }
        private void MovieBurst(Vector3 position,int requested)
        {
            if(preferences.reducedMotion) return;
            if(moviePlan!=null && (moviePlan.Event.kind==DomainEventKind.RealityNode || moviePlan.Event.kind==DomainEventKind.RealityConvergence)) return;
            movieParticles.transform.position=position;
            int remaining = Mathf.Max(0, ParticleBudget - movieParticles.particleCount);
            movieParticles.Emit(Mathf.Min(Mathf.RoundToInt(requested*VisualPreferences.Draw.Sparks), remaining));
        }
        private void SetMovieColor(Transform item,Color tint)
        {
            if (movieColors.TryGetValue(item, out Color prior) && prior == tint) return;
            movieColors[item] = tint;
            foreach(Renderer renderer in MovieRenderers(item))
            { movieProperties.Clear(); movieProperties.SetColor("_Color",tint); movieProperties.SetColor("_BaseColor",tint); movieProperties.SetColor("_Emission",tint*.25f); renderer.SetPropertyBlock(movieProperties); }
        }
        private Renderer[] MovieRenderers(Transform item)
        { if (!movieRenderers.TryGetValue(item, out Renderer[] bindings)) { bindings=item.GetComponentsInChildren<Renderer>(true); movieRenderers.Add(item,bindings); } return bindings; }
        private void ResetMovieColor(Transform item)
        { foreach(Renderer renderer in MovieRenderers(item)) renderer.SetPropertyBlock(null); movieColors.Remove(item); }
        private static void MovieLine(LineRenderer line,Vector3 from,Vector3 to)
        { for(int i=0;i<line.positionCount;i++) { float p=i/(float)(line.positionCount-1); line.SetPosition(i,Vector3.Lerp(from,to,p)+Vector3.up*Mathf.Sin(p*Mathf.PI)*.16f); } }
        private static float Smooth(float a,float b,float t) { return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t)); }
        public void SampleCinematic(float time)
        {
            if(moviePlan==null) return;
            if(moviePlan.RecordedEcho)
            {
                SampleCinemaTension(time);
                SampleRecordedEchoStage(time);
                return;
            }
            RestoreShotOccluders();
            if (moviePhase == CinematicPhase.HitStop) time = moviePhaseTime;
            SampleCinemaTension(time);
            if(tensionFrame.Silent) time=tensionFrame.PoseTime;
            // Every staging layer must see this sample, including a seek into
            // the silent hold. A previous-frame envelope changed the fitted
            // camera target once even though the subject pose was frozen.
            energyFrame=cinematicEnergy?.Sample(time,preferences.reducedMotion) ?? default(CinematicEnergyFrame);
            float impactSpan=Mathf.Min(.75f,Mathf.Max(.02f,moviePlan.Duration*.78f-movieImpactTime));
            float progress=time/moviePlan.Duration, impact=Smooth(movieImpactTime,movieImpactTime+impactSpan,time);
            bool frozen=moviePhase==CinematicPhase.HitStop;
            DomainEventKind kind=moviePlan.Event.kind; RewardReceipt receipt=moviePlan.Event.receipt;
            Vector3 camera=new Vector3(4.6f,3.6f,-6.8f),look=new Vector3(0,1.1f,2);
            if(moviePlan.Event.tier>=RewardTier.Epic)
            {
                camera=Vector3.Lerp(new Vector3(4.6f,3.6f,-7.8f),new Vector3(.8f,2.3f,-4.4f),Smooth(.1f,.43f,progress));
                Vector3 reveal=CinematicStoryboard.AllowsExtremeWide(moviePlan.Event.kind)?new Vector3(6,5.8f,-12):new Vector3(4.6f,3.6f,-7.8f);
                camera=Vector3.Lerp(camera,reveal,Smooth(.55f,.85f,progress));
            }
            if(kind==DomainEventKind.TimeEcho)
            {
                float rewindAt=moviePlan.Cues.First(c=>!c.NodeHit && c.Phase==CinematicPhase.Escalation).Time;
                float sourceAt=moviePlan.Cues.First(c=>!c.NodeHit && c.Phase==CinematicPhase.HeroMoment).Time;
                float returnAt=moviePlan.Cues.First(c=>!c.NodeHit && c.Phase==CinematicPhase.Impact).Time;
                float attributionAt=moviePlan.Cues.First(c=>!c.NodeHit && c.Phase==CinematicPhase.SecondReveal).Time;
                Vector3 source=new Vector3(0,1,-1); foreach(Transform node in movieNodes) if(node.gameObject.activeSelf) { source=node.localPosition; break; }
                look=Vector3.Lerp(new Vector3(0,1,2),source,Smooth(rewindAt,sourceAt,time));
                look=Vector3.Lerp(look,new Vector3(0,1,2),Smooth(returnAt,attributionAt,time));
                int count=receipt?.causes.Count??0;
                for(int i=0;i<Mathf.Min(count,24);i++) if(time>=returnAt+(i/(float)Mathf.Max(1,count))*(attributionAt-returnAt)) SetMovieColor(movieNodes[i],Palette.Mint);
            }
            if(kind==DomainEventKind.PatternBroken)
            {
                int count=Mathf.Min(5,receipt?.pastFailures.Count??0);
                for(int i=0;i<count;i++) { pastLines[i].gameObject.SetActive(progress>.09f+i*.028f); SetMovieColor(pastLines[i].transform,Color.Lerp(Palette.Muted,Palette.Mint,impact));
                    MovieLine(pastLines[i],new Vector3((i-2)*.8f-impact*(i-2)*.5f,.06f-impact*.2f,-2),new Vector3(impact*(i-2)*.85f,.08f,2-impact*2)); }
                moviePlayer.localPosition=new Vector3(0,0,Mathf.Lerp(-.5f,1.72f,Smooth(0,.31f,progress))+impact*2.6f);
                moviePlayer.GetComponent<HorizonActor>().Walking=!frozen && (progress<.32f || impact>0 && impact<1);
                movieBarrier.localScale=new Vector3(1.7f*(1-impact),.1f,.3f);
                for(int i=0;i<movieFragments.Count;i++)
                {
                    Transform fragment=movieFragments[i]; fragment.gameObject.SetActive(impact>0 && (i<(preferences.batterySaver?8:32)));
                    float side=i%2==0?-1:1;
                    fragment.localPosition=new Vector3(side*(.25f+impact*(1+i%5)*.7f),.2f+Mathf.Sin(impact*Mathf.PI)*(.4f+i%3*.3f),2+impact*(i%7-3)*.35f);
                    fragment.localRotation=Quaternion.Euler(impact*i*11,impact*i*19,impact*90); fragment.localScale=new Vector3(.16f,.045f,.3f)*(1-impact*.8f);
                }
                for(int i=12;i<movieTiles.Count;i++) movieTiles[i].localScale=new Vector3(1.25f,.09f,.3f)*Smooth(.45f+(i-12)*.014f,.6f+(i-12)*.014f,progress);
            }
            if(kind==DomainEventKind.RealityConvergence)
            {
                for(int i=0;i<3;i++) { Vector3 end=Vector3.Lerp(new Vector3((i-1)*1.6f,1.3f,3),new Vector3(0,1.3f,3),impact);
                    MovieLine(movieLines[i],new Vector3((i-1)*3,.35f,-1),end); SetMovieColor(movieLines[i].transform,progress>.09f+i*.1f?i==2?Palette.Gold:Palette.Mint:Palette.Muted); }
                look=new Vector3(0,1.2f,3);
            }
            if(kind==DomainEventKind.OrbitActivated || kind==DomainEventKind.AllLinked)
            {
                movieFuture.gameObject.SetActive(true); moviePlayer.gameObject.SetActive(false); movieFuture.localPosition=new Vector3(0,0,4.2f);
                for(int i=0;i<8;i++) { movieOrbit[i].gameObject.SetActive(true); bool lit=((receipt?.orbitBits??0)&(1<<i))!=0;
                    SetMovieColor(movieOrbit[i],lit && (i!=receipt?.orbitIndex || impact>0)?Palette.Mint:Palette.Muted*.35f); }
                look=new Vector3(0,1.5f,4.2f); movieFuture.localScale=Vector3.one*(kind==DomainEventKind.AllLinked?1+impact*.18f:1);
            }
            if(receipt?.predictionRecorded==true && (kind==DomainEventKind.Synchronized || kind==DomainEventKind.Surprise))
            {
                float merge=Smooth(.15f,.55f,progress); float divergence=kind==DomainEventKind.Surprise?1:-1;
                Vector3 start = Vector3.Lerp(new Vector3(.5f,.1f,-1), new Vector3(-.55f,.1f,-1), kind==DomainEventKind.Synchronized?merge:0);
                MovieLine(movieLines[1],start,new Vector3(Mathf.Lerp(1.5f,divergence*1.5f,merge),.3f,5));
                SetMovieColor(movieLines[1].transform,kind==DomainEventKind.Surprise?Palette.Gold:Palette.Mint);
            }
            if(kind==DomainEventKind.DecisionLocked) { SetMovieColor(movieLines[1].transform,Palette.Muted*.15f); SetMovieColor(movieLines[0].transform,Palette.Mint); moviePlayer.localPosition=new Vector3(0,0,impact*1.8f); }
            if(kind==DomainEventKind.FailAndAgain) { moviePlayer.localPosition=new Vector3(0,-impact*.75f,impact*.5f); moviePlayer.localRotation=Quaternion.Euler(impact*18,180,0); for(int i=10;i<15;i++) movieTiles[i].gameObject.SetActive(false); }
            if(kind==DomainEventKind.Comeback) { moviePlayer.localPosition=new Vector3(0,Mathf.Lerp(-.75f,0,Smooth(.1f,.5f,progress)),impact*2); moviePlayer.GetComponent<HorizonActor>().Walking=impact>0 && impact<1; }
            if(kind==DomainEventKind.Overdrive || kind==DomainEventKind.HorizonChanged)
            { RenderSettings.fogDensity=Mathf.Lerp(.045f,.004f,impact); foreach(Transform node in movieNodes) if(node.gameObject.activeSelf) SetMovieColor(node,Color.Lerp(Palette.Muted*.15f,Palette.Mint,impact)); }
            SampleRewardObjects(time,impact);
            MaterialReward mood = moviePlan.Objects.FirstOrDefault(o=>o.Kind==RewardObjectKind.WarmLamp);
            movieLight.color=mood!=null?Color.Lerp(new Color(.3f,.48f,.8f),new Color(1,.64f,.3f),mood.Amount>0?impact:1-impact):Palette.Mint;
            float pulseAtImpact=time>=movieImpactTime?Mathf.Clamp01(1-(time-movieImpactTime)/.25f):0;
            movieLight.intensity=Mathf.Max(impact,pulseAtImpact)*(moviePlan.Event.tier>=RewardTier.Epic?2:1);
            SampleCinematicStaging(time,impact,ref camera,ref look);
            SampleCausalRelays(time,ref camera,ref look);
            SampleJackpotStage(time,ref camera,ref look);
            SampleImmersion(time,ref camera,ref look);
            optics.Glow=SystemInfo.graphicsDeviceType==GraphicsDeviceType.OpenGLES3 && !preferences.reducedMotion?
                Mathf.Clamp01(.24f+energyFrame.Inward*.2f+energyFrame.Burst*.36f):0;
            if(preferences.reducedMotion) camera=new Vector3(5,4,-8);
            FrameCinematicOverview(time,ref camera,ref look);
            SampleLifeAction(time,ref camera,ref look);
            FrameShowcaseInReadingAperture(time,ref camera,ref look);
            SampleOrbitCinematic(time,ref camera,ref look);
            SampleVictoryArrival(time,ref camera,ref look);
            FrameCinematicSafety(time,ref camera,ref look);
            WorldCamera.transform.position=cinematicStage.TransformPoint(camera);
            if(!preferences.reducedMotion && !frozen && !tensionFrame.Silent && moviePlan.Orbit==null)
            {
                float anticipation=Mathf.Pow(Mathf.Max(energyFrame.Inward,lifePressure),4)*(.008f+.018f*(int)moviePlan.Event.tier/6f);
                WorldCamera.transform.position+=new Vector3(Mathf.Sin(time*65),Mathf.Cos(time*73),0)*(shake+anticipation)*VisualPreferences.Draw.Kick;
            }
            ApplyCinematicCamera(look,CinematicFieldOfView(time));
            if(optics.Defocus>.001f && focusTarget!=null && focusTarget.gameObject.activeSelf)
                optics.FocusDistance=Mathf.Max(.1f,WorldCamera.WorldToViewportPoint(focusTarget.position).z);
            SampleCinemaProduction(time);
            FrameCinematicLabels();
            shake=Mathf.MoveTowards(shake,0,Time.unscaledDeltaTime*.32f);
        }

        private void ApplyCinematicCamera(Vector3 look,float lens)
        {
            WorldCamera.transform.LookAt(cinematicStage.TransformPoint(look)); WorldCamera.fieldOfView=lens;
            cinematicCamera.transform.SetPositionAndRotation(WorldCamera.transform.position, WorldCamera.transform.rotation);
            cinematicCamera.Lens.FieldOfView = WorldCamera.fieldOfView;
            cinematicCamera.Lens.NearClipPlane = .1f; cinematicCamera.Lens.FarClipPlane = 80;
            cinematicBrain.ManualUpdate();
            // Manual replay can sample several shots in the same Unity frame.
            // Keep the physical camera on this sampled pose even when the rig
            // returns its earlier same-frame state.
            WorldCamera.transform.SetPositionAndRotation(cinematicCamera.transform.position,cinematicCamera.transform.rotation);
            WorldCamera.fieldOfView=lens;
        }
        private float CinematicFieldOfView(float time)
        {
            if(tensionFrame.Silent) time=tensionFrame.PoseTime;
            float authored=moviePlan.Event.tier>=RewardTier.Epic?Mathf.Lerp(39,48,Smooth(.55f,.85f,time/moviePlan.Duration)):38;
            return preferences.reducedMotion?authored:authored-energyFrame.Inward*2.4f+energyFrame.Recoil*1.5f;
        }
        private void SampleRewardObjects(float time,float impact)
        {
            float progress=time/moviePlan.Duration;
            for(int i=0;i<movieObjects.Count;i++)
            {
                Transform item=movieObjects[i]; MaterialReward reward=movieObjectReceipts[i];
                float available=Mathf.Max(.06f,moviePlan.Duration-movieImpactTime-.06f);
                float stagger=Mathf.Min(i*.035f,available*.15f), span=Mathf.Min(.65f,Mathf.Max(.04f,available-stagger));
                float arrival=Smooth(movieImpactTime+stagger,movieImpactTime+stagger+span,time);
                float angle=(i%5)*Mathf.PI*.4f+progress*2;
                Vector3 start=new Vector3(Mathf.Cos(angle)*1.5f,2.3f+Mathf.Sin(angle)*.25f,1+Mathf.Sin(angle)*.7f);
                Vector3 target=new Vector3(0,1.1f,1.1f);
                if(reward.Kind==RewardObjectKind.FocusLens) target=new Vector3(0,1.5f,-.25f+i*.08f);
                if(reward.Kind==RewardObjectKind.WarmLamp) target=new Vector3((i%3-1)*1.2f,.8f,1.2f);
                if(reward.Kind==RewardObjectKind.ConnectionRing) target=new Vector3(1.1f,1.2f,1);
                if(reward.Kind==RewardObjectKind.RealityMilestone) { start=new Vector3(0,4.5f,2); target=new Vector3(0,.55f,2); arrival=Smooth(movieImpactTime-.3f,movieImpactTime,time); }
                if(reward.Kind==RewardObjectKind.RouteLock) target=new Vector3(-.55f,.55f,1.8f);
                if(reward.Kind==RewardObjectKind.ConvergencePrism) target=new Vector3(0,1.3f,3);
                if(reward.Kind==RewardObjectKind.ReservoirCore) target=new Vector3(0,1.2f,2);
                if(reward.Amount<0) { Vector3 swap=start; start=target; target=swap; SetMovieColor(item,Color.Lerp(Palette.Muted,Palette.Muted*.2f,arrival)); }
                item.localPosition=Vector3.Lerp(start,target,arrival);
                float presentationScale=1+.16f*Mathf.Log10(Mathf.Max(1,moviePlan.PresentationMultiplier));
                float size=Smooth(0,movieImpactTime,time)*(.45f+reward.Scale*.18f)*presentationScale;
                if(reward.Kind==RewardObjectKind.EnergyCell && reward.Amount>0) { item.localPosition=Vector3.Lerp(start,moviePlayer.localPosition+Vector3.up*1.1f,arrival); size*=1-arrival*.95f; }
                item.localScale=Vector3.one*Mathf.Max(.001f,size); item.localRotation=Quaternion.Euler(0,Mathf.Lerp(progress*160,0,arrival),0);
                SampleRewardDevice(item,reward,arrival);
                if(reward.Kind==RewardObjectKind.ConnectionRing)
                { movieLines[3].gameObject.SetActive(true); MovieLine(movieLines[3],moviePlayer.localPosition+Vector3.up,movieFriend.localPosition+Vector3.up); movieLines[3].widthMultiplier=reward.Amount>0?.025f+impact*.04f:.065f-impact*.055f; }
                if(reward.Kind==RewardObjectKind.ReservoirCore)
                { Transform lid=item.Find("Storage lid"); if(lid!=null) lid.localPosition=new Vector3(0,.55f+impact*.75f,0); }
            }
        }
        public void PauseCinematic(bool value)
        {
            if(moviePlan==null) return;
            bool held=moviePhase==CinematicPhase.HitStop || tensionFrame.Silent;
            foreach(HorizonActor actor in cinematicStage.GetComponentsInChildren<HorizonActor>(true)) actor.MotionRate=value?0:held?0:1;
            if(value || held) movieParticles.Pause(); else movieParticles.Play();
            if(value) audioSource.Pause(); else audioSource.UnPause();
        }
        public void EndCinematic()
        {
            if(moviePlan==null) return;
            ResetCinematicStaging();
            ResetCinemaTension();
            ResetImmersion();
            ResetCinemaProduction();
            ResetCausalRelays();
            if(orbitCinematicStage!=null) orbitCinematicStage.gameObject.SetActive(false);
            if(moviePlan.RecordedEcho)
            {
                echoActor?.Release();
                if(echoTrace!=null) echoTrace.gameObject.SetActive(false);
                if(bloom!=null) bloom.Echo=0;
            }
            if(futureDoorFrame!=null) futureDoorFrame.gameObject.SetActive(false);
            movieAnchor.Find("Possible future doorway").gameObject.SetActive(true);
            ResetJackpotStage();
            EndLifeAction();
            cinematicOverviewRequested=false;
            moviePlan=null; cinematicStage.gameObject.SetActive(false); movieParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            cinematicCamera.gameObject.SetActive(false);
            cameraPosition=savedCameraPosition; cameraLook=savedCameraLook; WorldCamera.rect=savedCameraRect; WorldCamera.fieldOfView=savedFov;
            RenderSettings.fogDensity=savedFog; movieMuted=false; audioSource.Stop(); UpdateAudio(); shake=0; SnapCamera();
            foreach (HorizonActor actor in cinematicStage.GetComponentsInChildren<HorizonActor>(true)) actor.MotionRate=1;
        }
    }
}
