#if UNITY_ANDROID && DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Horizon
{
    // Only the separately identified development APK accepts this test intent.
    // The preview APK does not compile this code or touch the test archive.
    internal static class AndroidSmoke
    {
        [Serializable] internal sealed class Report
        {
            public string status, error, graphics, device;
            public int width, height;
            public string[] frames, errors;
        }
        internal static bool Active, SawPause, SawResume;
        internal static readonly List<string> Errors = new List<string>();
        internal static readonly List<string> Frames = new List<string>();
        internal static string DirectoryPath => Path.Combine(Application.persistentDataPath, "android-smoke");
        internal static void Begin()
        {
            if (Active || Application.identifier != "com.liangliangliao.horizon.smoke") return;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
                Active = intent.Call<bool>("getBooleanExtra", "horizonSmoke", false);
            if (!Active) return;
            Directory.CreateDirectory(DirectoryPath);
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                { Errors.Add(message + "\n" + stack); Write("failed", message); }
            };
            Write("starting");
        }
        internal static void NotePause(bool paused)
        { if (!Active) return; if (paused) SawPause=true; else if (SawPause) SawResume=true; }
        internal static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        internal static void Write(string status, string error = "")
        {
            var report=new Report { status=status,error=error,graphics=SystemInfo.graphicsDeviceType.ToString(),
                device=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height,
                frames=Frames.ToArray(),errors=Errors.ToArray() };
            string file=Path.Combine(DirectoryPath,"report.json"), temporary=file+".tmp";
            File.WriteAllText(temporary,JsonUtility.ToJson(report,true));
            if (File.Exists(file)) File.Delete(file); File.Move(temporary,file);
        }
    }

    public sealed partial class HorizonApp
    {
        private bool androidSmokeRewardReturned;
        private void AndroidSmokeFinishReward() { androidSmokeRewardReturned=true; }
        private IEnumerator RunAndroidSmoke()
        {
            IEnumerator flow=AndroidSmokeFlow();
            while (true)
            {
                bool more;
                try { more=flow.MoveNext(); }
                catch (Exception error) { AndroidSmoke.Write("failed",error.ToString()); yield break; }
                if (!more)
                {
                    AndroidSmoke.Write(AndroidSmoke.Errors.Count==0?"passed":"failed",
                        AndroidSmoke.Errors.Count==0?"":"Unity logged a runtime error.");
                    yield break;
                }
                yield return flow.Current;
            }
        }
        private IEnumerator AndroidSmokeFlow()
        {
            AndroidSmoke.Require(world!=null && world.Avatar!=null && root!=null,"Android startup did not finish.");
            AndroidSmoke.Require(root.GetComponentInParent<Canvas>().renderMode==RenderMode.ScreenSpaceOverlay,
                "Smoke must exercise the normal phone canvas.");
            AndroidSmoke.Require(world.WorldCamera.targetTexture==null,"Smoke must render to the phone backbuffer.");
            AndroidSmoke.Require(!world.WorldCamera.allowMSAA && QualitySettings.antiAliasing==0,
                "GLES scene/backbuffer multisampling is inconsistent.");
            AndroidSmoke.Require(GraphicsSettings.TryGetRenderPipelineSettings<RenderGraphSettings>(out var graph) &&
                graph.enableRenderCompatibilityMode,"The GLES compatibility render path was not configured.");
            session=GameSession.StartMasterLife(2,41,RunMode.Quick);
            archive=new ArchiveData { active=session.Snapshot(),seenSecondLife=true,nextRareRun=99 };
            archive.Repair(); archive.preferences.sound=false; archive.preferences.haptics=false;
            archive.wallet.Claim("native-smoke-fixture",142); ApplyPreferences(); ShowHome(); world.SnapCamera();
            yield return new WaitForSecondsRealtime(.5f); yield return new WaitForEndOfFrame();
            if (!AndroidSkyHasBlue())
            {
                IEnumerator diagnosis=DiagnoseAndroidColor();
                while (diagnosis.MoveNext()) yield return diagnosis.Current;
            }
            CaptureAndroidFrame("01-home",world.Avatar);
            HorizonOptics optics=world.WorldCamera.GetComponent<HorizonOptics>();
            optics.FocusDistance=Vector3.Distance(world.WorldCamera.transform.position,world.Avatar.position+Vector3.up);
            optics.Defocus=1; optics.Distortion=.4f;
            yield return new WaitForSecondsRealtime(.2f); yield return new WaitForEndOfFrame();
            CaptureAndroidFrame("01b-depth-focus",world.Avatar);
            AndroidSmoke.Require(AndroidSkyHasBlue(),"The custom depth focus pass lost the GLES blue channel.");
            optics.Clear();
            GameObject[] home=root.Cast<Transform>().Where(t=>t.gameObject.activeSelf).Select(t=>t.gameObject).ToArray();
            string actual=JsonUtility.ToJson(session.Snapshot()); Rect viewport=world.WorldCamera.rect;
            SmokeButton("Master hub"); yield return null; SmokeButton("Master feature 0"); yield return null;
            imagineGoal="找工作"; imagineFailures=1; ShowImagineSetup(); SmokeButton("Start imagination");
            for (int step=0;step<16;step++)
            {
                yield return new WaitForSecondsRealtime(.5f); yield return new WaitForEndOfFrame();
                AndroidSmoke.Require(overlay!=null && overlay.name=="Imagination run","Imagination page was replaced unexpectedly.");
                AndroidSmoke.Require(home.All(g=>g!=null && !g.activeInHierarchy),"Home controls leaked through the transparent page.");
                AndroidSmoke.Require(root.Cast<Transform>().Count(t=>t.gameObject.activeInHierarchy)==1,"Multiple full-screen pages are active.");
                HorizonActor actor=world.GetComponentsInChildren<HorizonActor>().Single(a=>a.name=="Cinematic player");
                CaptureAndroidFrame("02-imagine-"+step+"-"+archive.imagination.phase,actor.transform);
                if (archive.imagination.phase==ImaginePhase.Complete) break;
                Button next=overlay.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.interactable &&
                    (b.name=="Continue imagination" || b.name=="Preparation action 0" || b.name=="Recovery action 0"));
                AndroidSmoke.Require(next!=null,"The next imagination action is unavailable."); next.onClick.Invoke();
            }
            AndroidSmoke.Require(archive.imagination.phase==ImaginePhase.Complete,"The imagination sequence did not complete.");
            AndroidSmoke.Require(archive.imagination.frames.Count==5,"The phone did not capture all five actual memory keyframes.");
            foreach(MemoryFrame memoryFrame in archive.imagination.frames)
                AndroidSmoke.Require(HorizonWorld3D.IsMemoryJpeg(Convert.FromBase64String(memoryFrame.jpeg),128,96),"A native memory keyframe could not be decoded.");
            Shader projection=Resources.Load<Shader>("HorizonProjection");
            AndroidSmoke.Require(projection!=null && projection.isSupported,"The APK's projection Shader Graph is unavailable.");
            AndroidSmoke.Require(JsonUtility.ToJson(session.Snapshot())==actual,"Imagination changed the real life.");
            SmokeButton("Master back"); yield return null; SmokeButton("Master back"); yield return null;
            AndroidSmoke.Require(home.All(g=>g.activeInHierarchy),"Home was not restored after returning.");
            AndroidSmoke.Require(world.WorldCamera.rect==viewport,"The home viewport was not restored.");
            SmokeButton("Settings"); yield return null;
            AndroidSmoke.Require(VisualPreferences.Paused && world.WorldCamera.enabled,"Pause removed the scene camera.");
            Vector3 position=world.WorldCamera.transform.position;
            yield return new WaitForSecondsRealtime(.5f);
            AndroidSmoke.Require(world.WorldCamera.transform.position==position,"The paused camera moved.");
            SmokeButton("Close settings"); yield return new WaitForSecondsRealtime(.5f); yield return new WaitForEndOfFrame();
            AndroidSmoke.Require(!VisualPreferences.Paused,"Settings did not resume the scene.");
            CaptureAndroidFrame("03-returned-home",world.Avatar);
            AndroidSmoke.SawPause=false; AndroidSmoke.SawResume=false;
            AndroidSmoke.Write("await_background");
            float deadline=Time.realtimeSinceStartup+90;
            while (!AndroidSmoke.SawResume && Time.realtimeSinceStartup<deadline) yield return null;
            AndroidSmoke.Require(AndroidSmoke.SawPause && AndroidSmoke.SawResume,"Android did not complete a background/foreground transition.");
            yield return new WaitForSecondsRealtime(.5f); yield return new WaitForEndOfFrame();
            AndroidSmoke.Require(world.WorldCamera.enabled && home.All(g=>g.activeInHierarchy),"Resume left the phone blank.");
            CaptureAndroidFrame("04-resumed-home",world.Avatar);
            AndroidSmoke.Require(TMPro.TMP_Settings.instance!=null,"TextMeshPro settings are missing from the APK.");
            // Reproduce the completed reward's system-back path with a real
            // generated pattern event, and inject KEYCODE_BACK from the host.
            var model=new PlayerBehavioralModel(); model.Observe(new[] {
                new BehaviorObservation { id="native-a",run=1,day=1,key="decision-reopen",nodeId="first" },
                new BehaviorObservation { id="native-b",run=2,day=1,key="decision-reopen",nodeId="second" } });
            var rewardLife=GameSession.StartMasterLife(3,41,RunMode.MirrorRun,model);
            rewardLife.LockDecision(rewardLife.Hand[1].Id);
            for(int i=0;i<4;i++) rewardLife.ExecuteDecisionStep(); rewardLife.Choose(rewardLife.Master.decision.cardId);
            DomainEvent reward=rewardLife.Master.events.Single(e=>e.kind==DomainEventKind.PatternBroken);
            androidSmokeRewardReturned=false;
            // Capture the authored opening on the rendered GLES backbuffer.
            // A slow shader compilation frame must not advance to the product shot.
            world.Cinematics.enabled=false;
            try
            {
                PlayMasterSpectacle(reward,AndroidSmokeFinishReward);
                AndroidSmoke.Require(overlay.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Length>=4,
                    "The reward did not create its cinematic captions.");
                world.Cinematics.Advance(.50f);
                yield return null; yield return new WaitForEndOfFrame();
                AndroidSmoke.Require(home.All(g=>!g.activeInHierarchy),"Home leaked through the reward movie.");
                HorizonActor actor=world.GetComponentsInChildren<HorizonActor>().SingleOrDefault(a=>a.name=="Cinematic player");
                AndroidSmoke.Require(actor!=null,"The reward's opening performance has no visible actor.");
                CaptureAndroidFrame("05-reward-visible",actor.transform);
                SmokeButton("Skip cinematic");
            }
            finally { world.Cinematics.enabled=true; }
            yield return null;
            AndroidSmoke.Write("await_back"); deadline=Time.realtimeSinceStartup+30;
            while (!androidSmokeRewardReturned && Time.realtimeSinceStartup<deadline) yield return null;
            AndroidSmoke.Require(androidSmokeRewardReturned && overlay==null && home.All(g=>g.activeInHierarchy),
                "Android back bypassed the reward continuation and left the interface hidden.");
            AndroidSmoke.Require(reward.acknowledged && world.WorldCamera.rect==viewport,"Reward back did not restore the scene.");
            yield return new WaitForSecondsRealtime(.5f); yield return new WaitForEndOfFrame();
            CaptureAndroidFrame("06-reward-back-home",world.Avatar);
            // Verify the relay material on the actual GLES backbuffer.
            foreach(DomainEventKind kind in new[] {DomainEventKind.Cascade,DomainEventKind.CausalSingularity})
            {
                DomainEvent causal=AndroidCausalEvent(kind);
                androidSmokeRewardReturned=false;
                world.Cinematics.enabled=false;
                try
                {
                    PlayMasterSpectacle(causal,AndroidSmokeFinishReward);
                    var relay=new CausalRelayPlan(world.Cinematics.Current);
                    Shader beam=Resources.Load<Shader>("HorizonCausalBeam");
                    AndroidSmoke.Require(beam!=null && beam.isSupported,"The native causal beam shader is unavailable.");
                    float first=relay.Nodes[0].ActivationTime+.03f;
                    world.Cinematics.Advance(first);
                    yield return null; yield return new WaitForEndOfFrame();
                    AndroidSmoke.Require(world.GetComponentsInChildren<Renderer>().Any(r=>
                        r.name.StartsWith("Director driven causal light shaft") && r.enabled),
                        "The native causal cue did not activate a light shaft.");
                    // The close shot deliberately hides bystanders. Inspect the
                    // actual lit source and preserve all backbuffer/contrast checks.
                    Transform relays=world.GetComponentsInChildren<Transform>().Single(t=>t.name=="Pooled actual causal relays");
                    Transform source=relays.GetChild(relay.Nodes[0].Index);
                    AndroidSmoke.Require(source.GetComponentsInChildren<Renderer>().Any(r=>r.enabled && r.gameObject.activeInHierarchy),
                        "The actual native source has no visible renderer.");
                    Shader iris=Resources.Load<Shader>("HorizonCinemaIris");
                    AndroidSmoke.Require(iris!=null && iris.isSupported,"The native attention iris shader is unavailable.");
                    Renderer evidence=source.Find("Evidence metal base").GetComponent<Renderer>();
                    CaptureAndroidFrame("08-causal-"+kind+"-first",source,Vector3.up*.1f,evidence);
                    world.Cinematics.Advance(relay.ImpactTime-first+.03f);
                    yield return null; yield return new WaitForEndOfFrame();
                    CaptureAndroidFrame("08-causal-"+kind+"-impact",source,Vector3.up*.1f,evidence);
                    SmokeButton("Skip cinematic"); yield return null; SmokeButton("Continue master event"); yield return null;
                    AndroidSmoke.Require(androidSmokeRewardReturned && overlay==null && home.All(g=>g.activeInHierarchy),
                        "The native causal movie did not restore the phone controls.");
                }
                finally { world.Cinematics.enabled=true; }
            }
            // Exercise the player's recording/export controls. The short shots
            // above can finish before the recorder's startup/resume warmup on a
            // slow emulator. Wait for actual rendered frames, never inject timing.
            AndroidSmoke.Write("recording_performance");
            SmokeButton("Settings"); yield return null; SmokeButton("Performance report"); yield return null;
            SmokeButton("Restart performance recording");
            for(int frame=0;frame<100;frame++) yield return null;
            AndroidSmoke.Require(world.PerformanceReport().scenes.Sum(s=>s.frames)>=60,
                "Normal quality did not record foreground frames after warmup; focused="+Application.isFocused);
            SmokeButton("Settings"); yield return null;
            int pausedFrames=world.PerformanceReport().scenes.Sum(s=>s.frames);
            for(int frame=0;frame<10;frame++) yield return null;
            AndroidSmoke.Require(world.PerformanceReport().scenes.Sum(s=>s.frames)==pausedFrames,
                "Performance recording included paused settings frames.");
            SmokeButton("Toggle 4"); yield return null; SmokeButton("Close settings");
            AndroidSmoke.Require(Application.targetFrameRate==30,"Battery quality did not set its frame target.");
            for(int frame=0;frame<100;frame++) yield return null;
            yield return new WaitForEndOfFrame(); CaptureAndroidFrame("07-battery-home",world.Avatar);
            AndroidSmoke.Require(AndroidSkyHasBlue(),"Battery quality lost the GLES blue channel.");
            SmokeButton("Settings"); yield return null; SmokeButton("Performance report"); yield return null;
            SmokeButton("Copy performance report");
            string performance=File.ReadAllText(Path.Combine(Application.persistentDataPath,"horizon-performance.json"));
            HorizonPerformanceReport recorded=JsonUtility.FromJson<HorizonPerformanceReport>(performance);
            AndroidSmoke.Require(recorded.scenes.Where(s=>s.targetFps==60).Sum(s=>s.frames)>=60 &&
                recorded.scenes.Where(s=>s.targetFps==30).Sum(s=>s.frames)>=60,
                "The exported report is missing standard or battery quality samples.");
            File.WriteAllText(Path.Combine(AndroidSmoke.DirectoryPath,"performance.json"),performance);
            SmokeButton("Back from performance"); yield return null;
            SmokeButton("Toggle 4"); yield return null; SmokeButton("Close settings");
            AndroidSmoke.Write("playing_energy_reveal");
            IEnumerator reveal=AndroidRevealSmoke();
            while(reveal.MoveNext()) yield return reveal.Current;
        }

        private IEnumerator AndroidRevealSmoke()
        {
            Shader fieldShader=Resources.Load<Shader>("HorizonRevealField");
            AndroidSmoke.Require(fieldShader!=null && fieldShader.isSupported,"The native reveal field is unavailable.");
            for(int seed=1;seed<=512;seed++)
            {
                session=GameSession.StartMasterLife(2,seed,RunMode.Quick);
                if(session.Hand.Any(card=>card.Id=="ask" && session.CanPlay(card))) break;
            }
            archive.active=session.Snapshot(); archive.pendingFeedback=null; archive.playGuide.completed=true;
            BuildBoard(); yield return null;
            CardPlayed(root.GetComponentsInChildren<HorizonCardDrag>().Single(card=>card.name=="ask"));
            RectTransform take=practicePage;
            AndroidSmoke.Require(take!=null,"The native practice page did not open.");
            SmokeButton("Practice difficulty 2");
            for(int step=0;step<40 && take.Find("Screen energy release")==null;step++)
            {
                Button next=take.GetComponentsInChildren<Button>().FirstOrDefault(button=>button.IsInteractable() &&
                    (button.name=="Next shot" || button.name=="Practice route B"));
                if(next!=null) next.onClick.Invoke();
                yield return null;
            }
            Transform fieldRect=take.Find("Screen energy release");
            AndroidSmoke.Require(fieldRect!=null && session.HasChosen && archive.pendingFeedback!=null,"The native case did not reach a committed release.");
            var field=fieldRect.GetComponent<CinematicRevealGraphic>();
            Transform body=world.GetComponentsInChildren<Transform>().Single(t=>t.name=="Action • Connection");
            var actual=new PracticeRewardCinematic(session.Actions.Single());
            int captureRate=Time.captureFramerate;
            try
            {
                Time.captureFramerate=12;
                float[] timings={-RevealRhythm.Silence-.23f,-RevealRhythm.Silence-.001f,0,.48f};
                string[] phases={"charge","hold","flash","wave"};
                int index=0;
                for(int frame=0;frame<Mathf.CeilToInt(12*(PracticeRewardCinematic.Duration+2));frame++)
                {
                    yield return new WaitForEndOfFrame();
                    if(index==timings.Length)
                    {
                        if(practiceHeading.text!="今日已入账") continue;
                        AndroidSmoke.Require(!field.gameObject.activeInHierarchy,"The case field is still covering the prize.");
                        AndroidSmoke.Require(practiceMeter.text==actual.Changes(PracticeRewardCinematic.Duration,true,false),
                            "The settlement number did not match the committed native receipt.");
                        CaptureAndroidFrame("09-case-receipt",world.PracticeRewardSubject,Vector3.up*.13f);
                        index++;
                        break;
                    }
                    if(!field.gameObject.activeInHierarchy || field.material.GetVector("_Cue").x<timings[index]) continue;
                    if(phases[index]=="hold")
                        AndroidSmoke.Require(field.material.GetVector("_Cue").x<0 && field.material.GetVector("_Energy").x==0,
                            "A flash preceded the case's silent hold on Android.");
                    AndroidSmoke.Require(string.IsNullOrEmpty(practiceMeter.text) &&
                        !world.PracticeRewardSubject.gameObject.activeInHierarchy,"The case disclosed the prize during the release.");
                    CaptureAndroidFrame("09-case-"+phases[index++],body,Vector3.up*.29f);
                }
                AndroidSmoke.Require(index==timings.Length+1,"The native case did not show all reveal stages.");
            }
            finally
            {
                Time.captureFramerate=captureRate;
                practicePage=null; CloseMasterPage(); busy=false;
            }

            ActionRecord action=session.Actions.Single();
            while(session.Day<action.echoDay)
            {
                if(session.NeedsStation) session.VisitStation();
                session.Advance();
                if(session.Day==action.echoDay) break;
                if(session.HasPredictionReview) session.MarkPredictionReviewed();
                if(session.CanPredict) session.SkipPrediction();
                session.Choose(session.Hand.First(session.CanPlay).Id);
            }
            DomainEvent echo=session.Master.events.Single(e=>e.kind==DomainEventKind.TimeEcho && e.receipt?.sourceDay==action.day);
            world.Cinematics.enabled=false;
            try
            {
                PlayMasterSpectacle(echo,()=>{});
                var plan=world.Cinematics.Current;
                AndroidSmoke.Require(plan.RecordedEcho,"The native replay lost its real source.");
                int results=plan.Outcome.Changes.Count(change=>change.Amount>0);
                world.Cinematics.Advance(.08f);
                yield return null; yield return new WaitForEndOfFrame();
                Transform marks=world.GetComponentsInChildren<Transform>().Single(t=>t.name=="Recorded source arriving on the time route");
                Transform seal=marks.GetChild(0);
                AndroidSmoke.Require(marks.Find("ArchiveReader/Bronze")?.GetComponentInChildren<MeshRenderer>()!=null,
                    "The original bronze reader is missing from the APK.");
                CaptureAndroidFrame("10-echo-origin",seal,Vector3.zero);
                world.Cinematics.Advance(1.16f-world.Cinematics.Elapsed);
                yield return null;
                float focusAt=world.Cinematics.Elapsed;
                SmokeButton("Focus reward charge");
                AndroidSmoke.Require(world.Cinematics.Elapsed==focusAt,"Focusing advanced the reveal clock.");
                world.Cinematics.Advance(.17f);
                yield return null;
                AndroidSmoke.Require(marks.Find("Reader seam light 1").GetComponent<LineRenderer>().widthMultiplier>.016f,
                    "The reader seam did not respond to touch.");
                world.Cinematics.Advance(RecordedEchoStory.GuideAt(1)+.24f-world.Cinematics.Elapsed);
                yield return null; yield return new WaitForEndOfFrame();
                CaptureAndroidFrame("10-echo-guides",marks.Find("Echo guide 2"),Vector3.up*.10f);
                world.Cinematics.Advance(RecordedEchoStory.HoldAt+.07f-world.Cinematics.Elapsed);
                yield return null; yield return new WaitForEndOfFrame();
                CaptureAndroidFrame("10-echo-charge",seal,Vector3.zero);
                var caption=overlay.GetComponent<CinematicCaption>();
                Transform contact=marks.Find("Stable echo receipt anchor");
                Transform items=marks.Find("Assembled actual resources");
                Transform echoField=overlay.Find("Screen energy release");
                world.Cinematics.Advance(RecordedEchoStory.ImpactAt+.075f-world.Cinematics.Elapsed);
                yield return null; yield return new WaitForEndOfFrame();
                AndroidSmoke.Require(!items.gameObject.activeInHierarchy && caption.Multiplier.text.Length==0,
                    "The echo prize was exposed at the flash.");
                CaptureAndroidFrame("10-echo-burst",contact,Vector3.up*.12f);
                world.Cinematics.Advance(RecordedEchoStory.ImpactAt+.48f-world.Cinematics.Elapsed);
                yield return null; yield return new WaitForEndOfFrame();
                AndroidSmoke.Require(echoField.gameObject.activeInHierarchy && !items.gameObject.activeInHierarchy,
                    "The wide release and prize overlapped.");
                var readerLeaf=contact.Find("Opening reader leaves/Archive leaf hinge -1/Enamel shutter")
                    .GetComponent<Renderer>();
                CaptureAndroidFrame("10-echo-wave",contact,Vector3.up*.20f,evidence:readerLeaf);
                world.Cinematics.Advance(RecordedEchoStory.RevealAt+.19f-world.Cinematics.Elapsed);
                yield return null; yield return new WaitForEndOfFrame();
                var beats=new CinematicTextChoreography(plan);
                float second=plan.Cues.First(cue=>!cue.NodeHit && cue.Phase==CinematicPhase.SecondReveal).Time;
                string expected=plan.Outcome.SampleRecordedEcho(world.Cinematics.Elapsed,beats.MultiplierTime,second,beats.SettlementTime,false).Copy;
                string copy=caption.Multiplier.text;
                AndroidSmoke.Require(!echoField.gameObject.activeInHierarchy && !string.IsNullOrEmpty(copy) &&
                    copy==expected.Replace('　','\n') && world.WorldCamera.fieldOfView<36,
                    "The native replay did not hold a clean close-up of the recorded prize.");
                Transform reward=items.Cast<Transform>().Single(item=>item.gameObject.activeInHierarchy);
                CaptureAndroidFrame("10-echo-local",reward,Vector3.zero);
                world.Cinematics.Advance(RecordedEchoStory.SettleFor(results)+.46f-world.Cinematics.Elapsed);
                yield return null; yield return new WaitForEndOfFrame();
                string settledCopy=string.Join("\n",plan.Outcome.Changes.Where(change=>change.Amount>0).Select(change=>change.Copy()));
                AndroidSmoke.Require(!echoField.gameObject.activeInHierarchy && caption.Multiplier.text==settledCopy &&
                    items.Cast<Transform>().Count(item=>item.gameObject.activeInHierarchy)==results,
                    "The native replay did not settle all recorded prizes and receipt rows.");
                // The final camera frames the results. The old reader point can fall on a flat case panel.
                Transform wallet=items.Find(nameof(RewardObjectKind.MoneyWallet));
                Renderer walletCase=wallet?.Find("Bevelled fitted case")?.GetComponent<Renderer>();
                AndroidSmoke.Require(walletCase!=null,"The settled cash reward has no visible case.");
                CaptureAndroidFrame("10-echo-settle",walletCase.transform,Vector3.zero,evidence:walletCase);
                SmokeButton("Skip cinematic"); yield return null; SmokeButton("Continue master event");
            }
            finally { world.Cinematics.enabled=true; }
        }

        private void SmokeButton(string name)
        {
            Button button=root.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name && b.interactable);
            AndroidSmoke.Require(button!=null,"Missing visible button: "+name); button.onClick.Invoke();
        }
        private static DomainEvent AndroidCausalEvent(DomainEventKind kind)
        {
            for(int seed=15;seed<19;seed++)
            {
                var life=GameSession.StartMasterLife(3,seed,RunMode.LongRun);
                while(life.CompletedRun==null)
                {
                    while(life.HasPredictionReview) life.MarkPredictionReviewed();
                    if(life.CanPredict) life.SkipPrediction();
                    if(life.NeedsStation) life.VisitStation();
                    if(life.HasChosen) { life.Advance(); continue; }
                    CardSpec[] available=life.Hand.Where(life.CanPlay).ToArray();
                    CardSpec chosen=available.FirstOrDefault(c=>c.GivesSupport && life.Day%3==0) ??
                        available.FirstOrDefault(c=>c.Kind==CardKind.Growth && life.Energy>=4 && c.Id!="imagine") ?? available.Last();
                    life.Choose(chosen.Id);
                    DomainEvent source=life.Master.events.FirstOrDefault(e=>e.kind==kind);
                    if(source!=null) return source.Copy();
                }
            }
            throw new InvalidOperationException("The original rules did not reach native "+kind);
        }
        private Color AndroidSkyColor(Texture2D frame)
        {
            Rect sky=world.WorldCamera.rect;
            return frame.GetPixel((int)(frame.width*.04f),(int)(frame.height*(sky.yMax-.02f)));
        }
        private bool AndroidSkyHasBlue()
        {
            Texture2D frame=ScreenCapture.CaptureScreenshotAsTexture();
            try { Color sample=AndroidSkyColor(frame); return sample.b>sample.r && sample.b>.025f; }
            finally { if(frame!=null) Destroy(frame); }
        }
        // A failing device retains comparisons for diagnosis. Always restore
        // its normal settings before the unchanged release-blocking assertion.
        private IEnumerator DiagnoseAndroidColor()
        {
            Camera view=world.WorldCamera;
            var data=view.GetUniversalAdditionalCameraData();
            var pipeline=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            bool post=data.renderPostProcessing,hdr=view.allowHDR,batcher=pipeline.useSRPBatcher;
            try
            {
                // The render path is serialized during the build. Its setter
                // is forbidden in players, including development diagnostics.
                for(int variant=0;variant<4;variant++)
                {
                    data.renderPostProcessing=variant!=1 && variant!=2 && post;
                    view.allowHDR=variant!=2 && hdr;
                    pipeline.useSRPBatcher=variant!=3 && batcher;
                    yield return new WaitForSecondsRealtime(.5f); yield return new WaitForEndOfFrame();
                    Texture2D frame=ScreenCapture.CaptureScreenshotAsTexture();
                    try
                    {
                        string name="00-render-diagnostic-"+variant;
                        File.WriteAllBytes(Path.Combine(AndroidSmoke.DirectoryPath,name+".png"),frame.EncodeToPNG());
                        Debug.Log("HORIZON Android color diagnostic: "+variant+"; sky="+AndroidSkyColor(frame)+
                            "; post="+data.renderPostProcessing+"; hdr="+view.allowHDR+
                            "; batcher="+pipeline.useSRPBatcher);
                    }
                    finally { if(frame!=null) Destroy(frame); }
                }
            }
            finally
            {
                data.renderPostProcessing=post; view.allowHDR=hdr;
                pipeline.useSRPBatcher=batcher;
            }
            yield return new WaitForSecondsRealtime(.5f); yield return new WaitForEndOfFrame();
        }
        private void CaptureAndroidFrame(string name,Transform actor,Vector3? focusOffset=null,Renderer evidence=null)
        {
            AndroidSmoke.Require(world.WorldCamera.enabled && actor.gameObject.activeInHierarchy,"The scene actor/camera is hidden.");
            Texture2D frame=ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                AndroidSmoke.Require(frame!=null && frame.width>100 && frame.height>200,"The phone did not produce a frame.");
                // Retain the normal backbuffer frame even if the visibility
                // assertion fails, so the actual rendering failure is reviewable.
                File.WriteAllBytes(Path.Combine(AndroidSmoke.DirectoryPath,name+".png"),frame.EncodeToPNG());
                if (name=="01-home")
                {
                    Color sample=AndroidSkyColor(frame);
                    AndroidSmoke.Require(sample.b>sample.r && sample.b>.025f,
                        "The Android night sky lost its blue channel: "+sample);
                }
                Vector3 point=world.WorldCamera.WorldToScreenPoint(actor.position+(focusOffset??Vector3.up*1.3f));
                AndroidSmoke.Require(point.z>0 && point.x>0 && point.x<frame.width && point.y>0 && point.y<frame.height,"The scene actor is outside the phone viewport.");
                // A point on the action can be in the middle of a white page, or
                // entirely inside the gold flare. Sample the projected subject and
                // its edges, staying clear of the caption and button bands.
                bool reveal=name.StartsWith("09-case-") || name.StartsWith("10-echo-");
                int radius=Mathf.Max(12,reveal?frame.width/5:frame.width/24);
                int left=Mathf.Max(0,(int)point.x-radius),right=Mathf.Min(frame.width,(int)point.x+radius);
                int bottom=Mathf.Max(0,(int)point.y-radius),top=Mathf.Min(frame.height,(int)point.y+radius);
                if(reveal)
                {
                    left=Mathf.Max(left,frame.width/25);
                    right=Mathf.Min(right,frame.width-frame.width/25);
                    bottom=Mathf.Max(bottom,Mathf.CeilToInt(frame.height*.365f));
                    top=Mathf.Min(top,Mathf.FloorToInt(frame.height*.77f));
                }
                if(evidence!=null)
                {
                    AndroidSmoke.Require(evidence.enabled && evidence.gameObject.activeInHierarchy,"The native evidence base is hidden: "+name);
                    // The source centre intentionally flares with uniform
                    // light. Inspect the actual solid base, not an arbitrary
                    // central patch or the whole frame (which includes HUD).
                    Bounds bounds=evidence.bounds; Vector2 min=new Vector2(frame.width,frame.height),max=Vector2.zero;
                    for(int corner=0;corner<8;corner++)
                    {
                        Vector3 at=bounds.center+Vector3.Scale(bounds.extents,new Vector3(
                            (corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1));
                        Vector3 projected=world.WorldCamera.WorldToScreenPoint(at);
                        AndroidSmoke.Require(projected.z>0 && projected.x>=frame.width*.04f && projected.x<=frame.width*.96f &&
                            projected.y>=frame.height*.22f && projected.y<=frame.height*.80f,
                            "The native evidence base is cropped or behind a caption band: "+name);
                        min=Vector2.Min(min,new Vector2(projected.x,projected.y)); max=Vector2.Max(max,new Vector2(projected.x,projected.y));
                    }
                    AndroidSmoke.Require(max.x-min.x>12 && max.y-min.y>12,"The native evidence base is too small to inspect: "+name);
                    left=Mathf.FloorToInt(min.x); right=Mathf.CeilToInt(max.x);
                    bottom=Mathf.FloorToInt(min.y); top=Mathf.CeilToInt(max.y);
                }
                // Check spatial variation within each channel. max(R,G,B) is
                // constant on a gold-to-ivory gradient when red clips to 1.
                Vector3 low=Vector3.one,high=Vector3.zero,total=Vector3.zero,squares=Vector3.zero;
                int count=0;
                for(int y=bottom;y<top;y+=3)
                    for(int x=left;x<right;x+=3)
                    {
                        Color c=frame.GetPixel(x,y);
                        Vector3 rgb=new Vector3(c.r,c.g,c.b);
                        low=Vector3.Min(low,rgb); high=Vector3.Max(high,rgb);
                        total+=rgb; squares+=Vector3.Scale(rgb,rgb); count++;
                    }
                AndroidSmoke.Require(count>=16,"No visible subject area: "+name);
                Vector3 mean=total/count;
                Vector3 variance=squares/count-Vector3.Scale(mean,mean);
                Vector3 range=high-low;
                float contrast=Mathf.Max(range.x,range.y,range.z);
                float deviation=Mathf.Sqrt(Mathf.Max(0,Mathf.Max(variance.x,variance.y,variance.z)));
                float maximum=Mathf.Max(high.x,high.y,high.z);
                Debug.Log("HORIZON native visibility: "+name+"; region="+left+","+bottom+"–"+right+","+top+
                    "; range="+contrast.ToString("F4")+"; deviation="+deviation.ToString("F4")+"; max="+maximum.ToString("F4"));
                AndroidSmoke.Require(contrast>.045f && maximum>.12f && deviation>.01f,
                    "The Android 3D viewport is blank or uniformly gray: "+name);
                AndroidSmoke.Frames.Add(name); AndroidSmoke.Write("running");
            }
            finally { if (frame!=null) Destroy(frame); }
        }
    }
}
#endif
