using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Horizon.Game;
using Horizon.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Horizon.Tests
{
    public sealed class GoalStudioTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private HorizonApp app;
        private ArchiveData archive;
        private RectTransform root;
        private HorizonWorld3D world;
        private void Set(string name,object value) => typeof(HorizonApp).GetField(name,Hidden).SetValue(app,value);
        private T Get<T>(string name) => (T)typeof(HorizonApp).GetField(name,Hidden).GetValue(app);
        private void Call(string method,params object[] args) => typeof(HorizonApp).GetMethod(method,Hidden).Invoke(app,args);
        private void Tap(string name)
        {
            var button=root.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name);
            Assert.NotNull(button,name); Assert.True(button.interactable,name);
            button.onClick.Invoke();
        }
        private void Type(string name,string text)
        {
            var field=root.GetComponentsInChildren<InputField>().Single(f=>f.name==name);
            field.text=text;
        }

        private void CheckRehearsalLayout()
        {
            // Direct children occupy separate rows, including the duplicate
            // back control at the bottom of a life simulation.
            var overlay=Get<RectTransform>("overlay");
            var regions=overlay.Cast<RectTransform>().Where(r=>r.name!="Master shade" &&
                r.gameObject.activeInHierarchy).ToArray();
            var bounds=new Rect[regions.Length];
            for(int i=0;i<regions.Length;i++)
            {
                var rect=regions[i];
                bounds[i]=new Rect(rect.anchorMin,rect.anchorMax-rect.anchorMin);
                Assert.That(bounds[i].xMin,Is.GreaterThanOrEqualTo(0),rect.name);
                Assert.That(bounds[i].yMin,Is.GreaterThanOrEqualTo(0),rect.name);
                Assert.That(bounds[i].xMax,Is.LessThanOrEqualTo(1),rect.name);
                Assert.That(bounds[i].yMax,Is.LessThanOrEqualTo(1),rect.name);
                for(int j=0;j<i;j++)
                    Assert.False(bounds[i].Overlaps(bounds[j]),rect.name+" overlaps "+regions[j].name);
            }
        }

        [UnityTest]
        public IEnumerator RehearsalDisplaysTheSetbackAndChoicesTogetherWithoutObscuringNavigation()
        {
            yield return new EnterPlayMode();
            yield return null;
            Setup();
            Call("ShowImagineSetup");
            Type("Imagine goal","向评审小组讲解自己的作品");
            Tap("Imagine two failures");
            CheckRehearsalLayout();
            Tap("Start imagination");
            var run=archive.imagination;
            Assert.AreEqual(2,run.RequiredFailures);
            CheckRehearsalLayout();
            Tap("Continue imagination");
            CheckRehearsalLayout();
            Tap("Preparation action 2");
            CheckRehearsalLayout();
            for(int i=0;i<2;i++)
            {
                Tap("Continue imagination");
                Assert.AreEqual(ImaginePhase.Recover,run.phase);
                CheckRehearsalLayout();
                var text=Get<RectTransform>("overlay").GetComponentsInChildren<Text>().Single(t=>t.name=="Imagine beat");
                Assert.AreEqual(run.timeline.Last(b=>b.phase==ImaginePhase.Failure).text,text.text);
                Tap("Recovery action "+i);
                CheckRehearsalLayout();
            }
            Tap("Continue imagination");
            Assert.AreEqual(ImaginePhase.Complete,run.phase);
            CheckRehearsalLayout();
            Assert.AreEqual(2,run.memories.Count);
            Assert.AreEqual(0,archive.goals.plans.Count);
            yield return new ExitPlayMode();
        }

        private void Setup()
        {
            app=Object.FindObjectOfType<HorizonApp>();
            if(app==null) app=new GameObject("Goal experience").AddComponent<HorizonApp>();
            archive=new ArchiveData();
            archive.Repair();
            archive.preferences.sound=archive.preferences.haptics=false;
            archive.preferences.reducedMotion=false;
            Set("archive",archive); Set("session",null);
            Set("saveStore",new ArchiveStore(Path.Combine(Application.temporaryCachePath,"goal-test-"+Guid.NewGuid().ToString("N")+".json")));
            world=Get<HorizonWorld3D>("world"); root=Get<RectTransform>("root");
            Call("ApplyPreferences"); Call("ShowGoals");
        }

        private sealed class Reply : IAITransport
        {
            public AIRequest request;
            public Task<AIResponse> Send(AIRequest value,CancellationToken cancellation)
            { request=value;return Task.FromResult(new AIResponse(200,GoalPlanTests.Asset("Testing"))); }
        }

        private sealed class WorkshopReply : IAITransport
        {
            public int calls;
            public AIRequest last;
            public Task<AIResponse> Send(AIRequest request,CancellationToken cancellation)
            {
                calls++;
                last=request;
                string value=request.Method=="GET"?"{\"status\":\"running\"}":
                    request.Body.Contains("RehearsalRisks")?RehearsalVideoTests.Risks():
                    request.Body.Contains("RehearsalMethods")?RehearsalVideoTests.Methods():
                    request.Body.Contains("RehearsalScript")?RehearsalVideoTests.Script():"{\"id\":\"test-job\"}";
                return Task.FromResult(new AIResponse(200,value));
            }
        }

        private WorkshopReply MockWriter()
        {
            archive.ai.provider=AIProvider.DeepSeek;
            archive.ai.connection=AIConnection.Gateway;
            archive.ai.gatewayEndpoint="https://example.org";
            Get<AISessionSecrets>("aiSecrets").Set(archive.ai.provider,archive.ai.connection,"test-only");
            var mock=new WorkshopReply();
            Set("aiTransport",mock);
            return mock;
        }

        // EnterPlayMode reloads the domain. Keep scope captures out of the
        // iterator so Unity never needs to restore an outer closure.
        private static RehearsalDraft DraftFor(ArchiveData source,string scope) =>
            source.goals.rehearsals.Single(x=>x.scope==scope);

        [UnityTest]
        public IEnumerator TwoChoiceRoundsAndExplicitVideoConfirmationNeverRecordARealAction()
        {
            yield return new EnterPlayMode();
            yield return null;
            Setup();
            Tap("Testing example");Tap("Local plan");Tap("Adopt plan");
            var plan=archive.goals.Selected;
            var mock=MockWriter();
            Tap("Plan map");Tap("Step 1");Tap("Future rehearsal");Tap("Back goals");Tap("Back goals");Tap("Back goals");
            Tap("Rehearse today");Tap("AI rehearsal");Tap("Whole goal");
            Type("Rehearsal subject","单独预演整个目标");
            Tap("This action");Tap("Generate risks");
            yield return null;
            Tap("Confirm selection");
            Assert.AreEqual(1,mock.calls);
            Tap("Pick 0");Tap("Next");Tap("Pick 9");Tap("Confirm selection");
            yield return null;
            Tap("Pick 0");Tap("Next");Tap("Pick 6");Tap("Confirm selection");
            string taskScope="task:"+plan.id+":";
            var d=DraftFor(archive,taskScope+"0");
            var future=DraftFor(archive,taskScope+"1");
            Assert.IsEmpty(future.risks);
            Assert.IsEmpty(future.methodPicks);
            Assert.AreEqual(2,d.Covered);
            Assert.AreEqual(15,d.seconds); Assert.AreEqual("3D 动画",d.style);
            Tap("Select video service");Tap("Model 1");
            Type("Video key","secret-movie");
            Assert.AreEqual(InputField.ContentType.Password,root.GetComponentsInChildren<InputField>().Single().contentType);
            Tap("Save video settings");Type("Duration","1");Tap("Write script");
            Assert.AreEqual(2,mock.calls);
            Type("Duration","12");Tap("Style 1");Tap("Write script");
            yield return null;
            Assert.AreEqual(12,d.seconds); Assert.AreEqual("写实电影",d.style);
            Type("Video prompt","edited-prompt");Tap("Review submission");
            Assert.AreEqual(3,mock.calls);
            Tap("Send video");
            yield return null;
            Assert.AreEqual(4,mock.calls);
            Assert.That(mock.last.Body,Does.Contain("edited-prompt").And.Contain("12"));
            Assert.AreEqual("Bearer secret-movie",mock.last.Headers["Authorization"]);
            Assert.AreEqual("test-job",d.jobId);
            Tap("Stop waiting");Tap("Send video");
            yield return null;
            Assert.AreEqual("GET",mock.last.Method);
            StringAssert.EndsWith("/test-job",mock.last.Url);
            Tap("Stop waiting");Tap("Back goals");Tap("Adopt methods");
            Assert.AreEqual(0,plan.Count);
            Assert.AreEqual(d.ActionSummary,plan.Next.response);
            Assert.AreEqual(d.RiskSummary,plan.Next.obstacle);
            var restored=Get<ArchiveStore>("saveStore").Load();
            Assert.That(JsonUtility.ToJson(restored),Does.Not.Contain("secret-movie").And.Not.Contain("test-only"));
            var saved=restored.goals.rehearsals.Single(x=>x.Pending);
            Assert.AreEqual(taskScope+"0",saved.scope);
            Assert.AreEqual("edited-prompt",saved.prompt);
            var untouched=DraftFor(restored,taskScope+"1");
            Assert.False(untouched.Pending);
            Assert.IsEmpty(untouched.riskPicks);
            Assert.IsEmpty(untouched.methodPicks);
            Assert.AreEqual("单独预演整个目标",DraftFor(restored,"plan:"+plan.id).subject);
            Tap("All goals");Tap("My rehearsals");Tap("Open rehearsal 0");Tap("My film");
            Assert.NotNull(GameObject.Find("Copy job"));
            Assert.AreEqual(5,mock.calls);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator TwoPlansRequireEvidenceAndResumeAtTheReveal()
        {
            yield return new EnterPlayMode();
            yield return null;
            Setup();
            Tap("Accounting example"); Tap("Local plan"); Tap("Adopt plan");
            var book=archive.goals;
            var first=book.Selected;
            Tap("Current action"); Tap("Begin practice"); Tap("Skip film");
            Tap("Record practice"); Assert.AreEqual(0,first.Count);
            Type("Evidence","已核对考试院的专业目录"); Tap("Record practice");
            Assert.AreEqual(1,first.Count);
            Assert.AreEqual(GoalReveal.Immediate,book.pending);
            var saved=Get<ArchiveStore>("saveStore").Load();
            Assert.AreEqual(GoalReveal.Immediate,saved.goals.pending);
            Set("archive",saved); archive=saved; book=saved.goals;
            Call("ShowGoals"); Tap("Settle goal"); Tap("Settle goal");
            Assert.AreEqual(GoalReveal.None,book.pending);
            var mock=new Reply();
            archive.ai.provider=AIProvider.DeepSeek;
            archive.ai.connection=AIConnection.Gateway;
            archive.ai.gatewayEndpoint="https://example.org";
            Get<AISessionSecrets>("aiSecrets").Set(AIProvider.DeepSeek,AIConnection.Gateway,"private-test-token");
            Set("aiTransport",mock);
            Tap("New goal");
            Type("Goal title","软件测试"); Type("Plan prompt","weekend-only"); Tap("Save brief");
            Tap("Generate plan");
            yield return null;
            Assert.That(mock.request.Body,Does.Contain("weekend-only").And.Not.Contain("private-test-token"));
            Assert.AreEqual(1,book.plans.Count);
            Tap("Step 0"); Tap("Edit step"); Type("Title","列出真实需求");
            Tap("Select film"); Tap("Film project"); Tap("Save step"); Tap("Back goals"); Tap("Adopt plan");
            Assert.AreEqual(2,book.plans.Count);
            Assert.AreEqual("project",book.Selected.Next.task.kind);
            Assert.AreEqual("列出真实需求",book.Selected.Next.task.title);
            Assert.AreEqual(0,book.Selected.Count);
            Tap("All goals"); Tap("Select goal 0");
            Assert.AreEqual(first.id,book.current); Assert.AreEqual(1,book.Selected.Count);
            archive.preferences.reducedMotion=true; Call("ApplyPreferences");
            Tap("Current action");Tap("Begin practice");
            Type("Evidence","已列出毕业需要的条件");Tap("Record practice");
            Assert.AreEqual(GoalReveal.Immediate,book.pending); Tap("Settle goal");
            Assert.AreEqual(GoalReveal.Echo,book.pending); Tap("Settle goal");
            Assert.AreEqual(GoalReveal.None,book.pending); Assert.AreEqual(2,book.Selected.Count);
            Assert.AreEqual(0,book.plans[1].Count);
            Assert.That(JsonUtility.ToJson(archive),Does.Not.Contain("private-test-token"));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator LifeDrawResumesBeforeTheReceiptAndNeverCreditsTwice()
        {
            yield return new EnterPlayMode();
            yield return null;
            Setup();
            var life=new GameSession(1,15,4);
            Set("session",life);
            archive.active=life.Snapshot();
            Call("CommitAction",life.Hand[2].Id);
            int stars=archive.wallet.stardust;
            var save=Get<ArchiveStore>("saveStore");
            var saved=save.Load();
            Assert.AreEqual(0,saved.pendingFeedback.drawsSeen);
            Set("archive",saved);archive=saved;
            Call("ContinueRun");
            Assert.NotNull(GameObject.Find("Case energy effects"));
            Assert.IsTrue(Get<bool>("busy"));
            var tick=Get<Action<float>>("goalTick");
            tick(.91f);
            Tap("Focus reward charge");
            tick(.14f);
            Assert.IsTrue(GameObject.Find("Gathering arc 0").activeInHierarchy);
            Assert.IsNull(GameObject.Find("Revealed gain count"));
            Assert.AreEqual(0,archive.pendingFeedback.drawsSeen);
            tick(RevealRhythm.Hold(false)-1.05f+.08f);
            Assert.IsNull(GameObject.Find("Focus reward charge"));
            Assert.IsNull(GameObject.Find("Gathering arc 0"));
            Assert.IsNull(GameObject.Find("Revealed gain count"));
            Assert.AreEqual(0,archive.pendingFeedback.drawsSeen);
            tick(.53f);
            Assert.NotNull(GameObject.Find("Revealed gain count"));
            tick(PracticeRewardCinematic.Duration);
            Assert.AreEqual(1,save.Load().pendingFeedback.drawsSeen);
            yield return new WaitForSecondsRealtime(.4f);
            Tap("Replay life draw");
            Tap("Skip life draw");
            Assert.AreEqual(stars,archive.wallet.stardust);
            Assert.AreEqual(1,Get<GameSession>("session").Actions.Count);
            Assert.IsNull(GameObject.Find("Cinematic reveal"));
            Assert.NotNull(root.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Continue result"));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator FromRehearsalToEvidenceToNewPlanWithoutAutomaticFilms()
        {
            yield return new EnterPlayMode();
            yield return null;
            Setup();
            Tap("Testing example"); Tap("Local plan"); Tap("Adopt plan");
            Tap("Goal settings"); Tap("Toggle 5"); Tap("Toggle 6"); Tap("Close settings");
            Assert.True(archive.preferences.skipImmediate && archive.preferences.skipEcho);
            Tap("Rehearse today"); Tap("Example 0");
            Type("Fallback","先试一个用例"); Tap("Save rehearsal");
            var plan=archive.goals.Selected;
            Assert.AreEqual(0,plan.Count);
            Assert.True(plan.Next.Rehearsed);
            Tap("Current action");Tap("Begin practice");Tap("Skip film");
            Tap("Review Used");Type("Evidence","已走通一条用例");Tap("Record practice");
            Assert.AreEqual(1,plan.Count);
            Assert.AreEqual(GoalReveal.None,archive.goals.pending);
            Assert.IsNull(Get<Action<float>>("goalTick"));
            Assert.IsNull(GameObject.Find("Cinematic reveal"));
            var story=Get<ArchiveStore>("saveStore").Load();
            Assert.AreEqual(RehearsalReview.Used,story.goals.Selected.steps[0].review);
            Assert.True(story.preferences.skipImmediate && story.preferences.skipEcho);
            Tap("Reuse response");Tap("Save rehearsal");
            Assert.AreEqual("先试一个用例",plan.Next.response);
            Assert.False(plan.Next.started);
            Tap("Plan map");Tap("Step 0");Tap("Replay action");
            Assert.NotNull(Get<Action<float>>("goalTick"),"Manual playback is independent of automatic films.");
            Tap("Settle goal");Tap("Settle goal");
            Assert.AreEqual(1,plan.Count);
            Assert.AreEqual(GoalReveal.None,archive.goals.pending);
            Tap("Back goals");Tap("Step 1");Tap("Edit step");Tap("Select film");
            Tap("More films");Tap("More films");Tap("Film release");Tap("Save step");
            Assert.AreEqual("release",plan.Next.task.kind);
            yield return new ExitPlayMode();
        }

        // Use the runtime stage, overlay and clocks. Frames are sampled by elapsed
        // time so software rendering speed on the CI machine cannot change the cut.
        // Only this test renders hundreds of frames on the Linux software GPU.
        [UnityTest, NUnit.Framework.Timeout(3600000)]
        public IEnumerator CaptureGoalStageAndBothOriginalRenderers()
        {
            yield return new EnterPlayMode();
            yield return null;
            Setup();
            yield return Capture();
            yield return new ExitPlayMode();
        }

        private IEnumerator Capture()
        {
            const int width=360, height=640, fps=12;
            var canvas=root.GetComponentInParent<Canvas>();
            var output=new RenderTexture(width,height,24);output.Create();
            var pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
            var camera=new GameObject("Goal camera").AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.Depth;camera.cullingMask=1<<5;
            camera.nearClipPlane=.1f; camera.farClipPlane=20; camera.targetTexture=output; camera.depth=21;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=5;
            world.BackgroundCamera.targetTexture=world.WorldCamera.targetTexture=output;
            string visuals=Path.GetFullPath("artifacts/visuals");
            string frames=Path.GetFullPath("artifacts/goal-frames");
            Directory.CreateDirectory(visuals);Directory.CreateDirectory(frames);
            yield return null;yield return null;
            int frame=0;
            bool allDraws=Environment.GetEnvironmentVariable("HORIZON_CAPTURE_ALL_DRAWS")=="1";
            // Exercise a small tablet and a phone with a simulated cut-out. Both
            // cameras and the screen-space UI render into the same target.
            IEnumerator Resize(int w,int h,bool cutout=false)
            {
                var old=output;
                var oldPixels=pixels;
                output=new RenderTexture(w,h,24); output.Create();
                pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
                camera.targetTexture=world.BackgroundCamera.targetTexture=world.WorldCamera.targetTexture=output;
                world.WorldCamera.aspect=(float)w/h;
                root.anchorMin=cutout?new Vector2(.014f,.04f):Vector2.zero;
                root.anchorMax=cutout?new Vector2(.986f,.94f):Vector2.one;
                world.SetFilmArea(root.anchorMin,root.anchorMax);
                old.Release(); Object.Destroy(oldPixels);Object.Destroy(old);
                yield return null;
                Canvas.ForceUpdateCanvases();
            }
            // The software render may take several minutes. Keep the effects
            // on the game clock, including exactly 8,820 silent samples per cut.
            var soundtrack=new System.Collections.Generic.List<short>();
            byte[] Read()
            {
                Canvas.ForceUpdateCanvases();
                world.BackgroundCamera.Render();world.WorldCamera.Render();camera.Render();
                var prev=RenderTexture.active; RenderTexture.active=output;
                pixels.ReadPixels(new Rect(0,0,output.width,output.height),0,0);pixels.Apply();
                RenderTexture.active=prev;
                return pixels.EncodeToPNG();
            }
            void Prepare()
            {
                foreach(var child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=5;
                View.RefreshText(canvas.transform);
            }
            void Still(string id)
            {
                Prepare(); var png=Read();
                Assert.Greater(png.Length,5000,id);
                File.WriteAllBytes(Path.Combine(visuals,"8g-"+id+".png"),png);
            }
            IEnumerator Movie(float duration,Action<float> advance,bool reveal=false)
            {
                Prepare();
                int framesInShot=Mathf.CeilToInt(duration*fps);
                int samples=RevealSoundtrack.SampleAt((frame+framesInShot)/(float)fps)-soundtrack.Count;
                if(reveal)
                {
                    var pcm=world.CaptureDrawSound(samples);
                    Assert.IsTrue(pcm.Any(v=>Mathf.Abs(v)>.02f));
                    foreach(var v in pcm) soundtrack.Add((short)Mathf.RoundToInt(Mathf.Clamp(v,-1,1)*32767));
                }
                else soundtrack.AddRange(new short[samples]);
                for(int k=0;k<framesInShot;k++)
                {
                    if(k>0)advance(1f/fps);
                    File.WriteAllBytes(Path.Combine(frames,"frame-"+frame++.ToString("0000")+".png"),Read());
                    if(k%12==0)yield return null;
                }
            }
            // Keep all five draw clocks, keyframes and audio assertions in CI.
            // Recording every duplicate movie at software-GPU speed is optional.
            void CheckTrack(RevealReceipt draw,Action<float> tick)
            {
                var pcm=world.CaptureDrawSound(RevealSoundtrack.SampleAt(draw.FilmDuration));
                int hit=RevealSoundtrack.SampleAt(draw.Impact);
                Assert.True(pcm.Take(hit-8820).Any(s=>Mathf.Abs(s)>.02f));
                Assert.True(pcm.Skip(hit-8820).Take(8820).All(s=>s==0));
                Assert.True(pcm.Skip(hit).Any(s=>Mathf.Abs(s)>.02f));
                int frames=Mathf.CeilToInt(draw.FilmDuration*fps);
                for(int i=1;i<frames;i++) tick(1f/fps);
            }
            void DrawStills(string id,RevealReceipt draw,Action<float> tick)
            {
                float third=RevealRhythm.At(2,draw.Echo);
                tick(third);Still(id+"-gather");
                tick(draw.Impact-.20f-third);Still(id+"-hold");
                Assert.IsNull(GameObject.Find("Revealed gain count"));
                Assert.IsNull(GameObject.Find("Focus reward charge"));
                tick(.57f);Still(id+"-impact");
                tick(2.64f);Still(id+"-slot");
                tick(draw.Life?draw.Duration-3.41f:draw.Duration);Still(id+"-receipt");
            }
            try
            {
                Still("start");Call("ShowIntro");Still("intro");Call("ShowGoals");
                Tap("Goal settings"); Still("settings"); Tap("Close settings"); Call("ShowGoals");
                Tap("Accounting example");Tap("Local plan");Still("accounting");Tap("Adopt plan");
                Tap("New goal");Type("Goal title","从零基础到独立胜任软件测试工程师");Type("Situation","零基础，每周 6 小时");
                Still("prompt");Tap("Local plan");Still("map");Tap("Adopt plan");
                Tap("All goals");Still("goals");Tap("Select goal 1");Still("today");Tap("Current action");Still("step");
                // Offline fixtures drive the actual Unity pages. No AI or video provider is contacted.
                var oldAI=archive.ai;
                archive.ai=new AISettings();
                MockWriter();
                Tap("Rehearse step");Tap("AI rehearsal");
                Type("Rehearsal subject","测试待办应用的新建功能");
                Type("Rehearsal conditions","今天下班后只有十分钟，我要留下可复查的测试记录。");
                Still("studio-start");Tap("Generate risks");yield return null;
                Tap("Pick 0");Still("studio-risks");
                Tap("Next");Tap("Pick 9");Still("studio-risks2");
                Tap("Confirm selection");yield return null;
                Tap("Pick 0");Still("studio-methods");Tap("Next");Tap("Pick 6");Still("studio-methods2");
                Tap("Inspect 6");Still("studio-why");Tap("Back goals");Tap("Confirm selection");Still("studio-format");
                Tap("Select video service");Still("studio-model");Type("Video key","preview-only");Tap("Save video settings");Tap("Write script");
                yield return null;
                Still("studio-edit");Tap("Read full prompt");Still("studio-full");Tap("Back goals");
                Tap("Review submission");Still("studio-review");Tap("Back goals");
                yield return Resize(360,800,true); Still("studio-tall");
                yield return Resize(480,640); Still("studio-tablet");
                yield return Resize(width,height);
                Tap("Keep script");
                Call("ShowGoals"); Tap("All goals"); Tap("My rehearsals"); Still("studio-library");
                archive.ai=oldAI;
                Get<AISessionSecrets>("aiSecrets").Clear();
                Set("aiTransport",null);
                Call("ShowGoals");Tap("Current action");
                var bank=GoalFilms.Read(GoalPlanTests.Asset("Films"));
                Tap("Rehearse step");Tap("Example 1");Still("rehearse");
                Tap("Save rehearsal");Tap("Begin practice");Tap("Skip film");Tap("Review Changed");
                Type("Evidence","先走通新建和删除。完成状态没有保存，已写下复现步骤。");
                Still("record");
                archive.preferences.skipImmediate=archive.preferences.skipEcho=true;
                Tap("Record practice");Still("review");
                Tap("Review done");
                // Start a fresh draft for the independent all-steps recording below.
                var selected=archive.goals.Selected;
                var replacement=GoalPlanTests.Example("Testing");replacement.title=selected.title;
                archive.goals.plans[archive.goals.plans.IndexOf(selected)]=replacement;
                archive.goals.current=replacement.id;
                archive.preferences.skipImmediate=archive.preferences.skipEcho=false;
                foreach(var size in new[]{(360,800,true),(480,640,false)})
                {
                    yield return Resize(size.Item1,size.Item2,size.Item3);
                    string suffix=size.Item3?"-tall":"-tablet";
                    Call("ShowGoals");Still("home"+suffix);
                    Tap("Goal settings"); Still("settings"+suffix); Tap("Close settings");
                    Call("PlayGoalFilm",bank.Find("serve"),"为社区做一次具体的事",(Action)(()=>{}));
                    var advance=Get<Action<float>>("goalTick");Set("goalTick",null);
                    advance(3.7f); Still("action"+suffix);
                    Assert.AreEqual(new Rect(0,0,1,1),world.WorldCamera.rect);
                    var trial=GoalPlanTests.Example("Testing");
                    trial.steps[0].evidence="完成了尝试";trial.steps[0].finished="2026-01-01";
                    Call("PlayGoalReveal",trial,0,GoalReveal.Immediate,true,(Action)(()=>{}));
                    advance=Get<Action<float>>("goalTick");Set("goalTick",null);
                    advance(7.02f);Still("draw"+suffix);
                    advance(3.25f);Still("prize"+suffix);
                }
                yield return Resize(width,height);
                var examples=archive.goals.Selected.steps.Concat(GoalPlanTests.Example("Accounting").steps)
                    .Select(step=>step.task).ToArray();
                var topics=new System.Collections.Generic.Dictionary<string,string>{
                    ["begin"]="从一个功能开始",["courage"]="向评审小组讲解自己的方案",["author"]="为这次创作定下验收标准",
                    ["control"]="为可能变动的报名时间准备备选方案",["release"]="给同伴自主选择任务的机会",
                    ["repair"]="修复并复测一个实际缺陷",["teach"]="教会新人复现一个问题",
                    ["serve"]="为社区做一次具体的事",["renew"]="从上次的作品开始下一轮尝试",
                    ["boundary"]="拒绝额外任务，保护一次专注时间"
                };
                foreach(var film in bank.scenes)
                {
                    string title=topics.TryGetValue(film.id,out string topic)?topic:examples.FirstOrDefault(task=>task.kind==film.id)?.title ??
                        (film.id=="care"?"陪家人走一段路":film.id=="recover"?"停下来做一次呼吸练习":"每天走完一公里");
                    Call("PlayGoalFilm",film,title,(Action)(()=>{}));
                    var tick=Get<Action<float>>("goalTick");Set("goalTick",null);
                    if(film.id=="project" || film.id=="practice" || film.id=="cooperate" || topics.ContainsKey(film.id))
                        yield return Movie(film.duration,tick);
                    Call("PlayGoalFilm",film,title,(Action)(()=>{}));
                    tick=Get<Action<float>>("goalTick");Set("goalTick",null);
                    tick(film.duration*.52f);
                    Still(film.id);
                    Assert.NotNull(GameObject.Find("Theatre of action"));
                    yield return null;
                }
                var plan=archive.goals.Selected;
                for(int i=0;i<plan.steps.Count;i++)
                {
                    var step=plan.Next;
                    archive.goals.Start(step);
                    string trace=i==plan.steps.Count-1?"提交了测试报告和可复现的回归脚本":
                        i==plan.steps.Count-2?"和同伴确认了发布前要修的两个缺陷":"已核对并记录本步的实际结果";
                    Assert.True(archive.goals.Record(step,trace,new DateTime(2026,1,1).AddDays(i)));
                    archive.goals.Acknowledge(plan,GoalReveal.Immediate);
                    if(archive.goals.pending!=GoalReveal.None) archive.goals.Acknowledge(plan,archive.goals.pending);
                }
                foreach(var phase in new[]{GoalReveal.Immediate,GoalReveal.Echo,GoalReveal.Finale})
                {
                    var receipt=new GoalReceipt(plan,plan.Count-1,phase);
                    Call("PlayGoalReveal",plan,receipt.Index,phase,true,(Action)(()=>{}));
                    var tick=Get<Action<float>>("goalTick");Set("goalTick",null);
                    DrawStills(phase.ToString(),receipt,tick);
                    Call("PlayGoalReveal",plan,receipt.Index,phase,true,(Action)(()=>{}));
                    tick=Get<Action<float>>("goalTick");Set("goalTick",null);
                    if(phase!=GoalReveal.Echo || allDraws) yield return Movie(receipt.FilmDuration,tick,true);
                    else CheckTrack(receipt,tick);
                    Assert.AreEqual(GoalReveal.None,archive.goals.pending);
                    yield return null;
                }
                foreach(var kind in new[]{FeedbackKind.Choice,FeedbackKind.Echoes})
                {
                    var record=new FeedbackRecord { showDraw=true,kind=kind,day=kind==FeedbackKind.Choice?1:4 };
                    record.beats.Add(new FeedbackBeat { cardId="study",title="专心自习",sourceDay=1,source="专心自习",
                        delta=new ResourceDelta(-1,0,2,0,0,1) });
                    var draw=new RevealReceipt(record,0);
                    Call("PlayDraw",draw,false,"","",(Action)(()=>{}));
                    var tick=Get<Action<float>>("goalTick");Set("goalTick",null);
                    DrawStills("life-"+kind,draw,tick);
                    Assert.NotNull(GameObject.Find(draw.Echo?"ArchiveReader":"Action surface"));
                    if(draw.Echo) Assert.NotNull(GameObject.Find("ArchiveReader").GetComponentInChildren<MeshRenderer>());
                    Call("PlayDraw",draw,false,"","",(Action)(()=>{}));
                    tick=Get<Action<float>>("goalTick");Set("goalTick",null);
                    if(allDraws) yield return Movie(draw.FilmDuration,tick,true);
                    else CheckTrack(draw,tick);
                }

                Call("ShowGoals");Tap("All goals");Tap("Select goal 0");
                plan=archive.goals.Selected;
                Still("departure");
                for(int i=1;i<=plan.steps.Count;i++)
                {
                    var step=plan.Next;
                    archive.goals.Start(step);
                    Assert.True(archive.goals.Record(step,"已核对并记录本步的实际结果",new DateTime(2026,1,1).AddDays(i)));
                    archive.goals.Acknowledge(plan,GoalReveal.Immediate);
                    if(archive.goals.pending!=GoalReveal.None) archive.goals.Acknowledge(plan,archive.goals.pending);
                    if(i!=1 && i!=7 && i!=plan.steps.Count) continue;
                    Call("ShowGoals");Still(plan.Complete?"arrived":i==7?"half":"first");
                    var walker=Get<JourneyGraphic>("journey");
                    float time=0;
                    void Advance(float dt)
                    {
                        time+=dt;
                        Call("PlaceGoalTraveller",plan,true);
                        typeof(JourneyGraphic).GetField("elapsed",Hidden).SetValue(walker,time);
                        walker.SetVerticesDirty();
                    }
                    Advance(0);
                    yield return Movie(i==7?5.2f:1.4f,Advance);
                }
                string audioPath=Path.Combine(visuals,"GoalEffects.pcm");
                using(var audio=new BinaryWriter(File.Create(audioPath)))
                    foreach(short sample in soundtrack) audio.Write(sample);
                string encoder=Path.GetFullPath("tools/media/ffmpeg");
                if(File.Exists(encoder))
                {
                    var start=new System.Diagnostics.ProcessStartInfo(encoder,
                        $"-v error -y -framerate {fps} -i \"{frames}/frame-%04d.png\" -f s16le -ar 22050 -ac 1 -i \"{audioPath}\" -frames:v {frame} -c:a aac -b:a 96k -c:v libx264 -threads 2 -preset fast -pix_fmt yuv420p -movflags +faststart \"{visuals}/GoalFilms.mp4\"")
                        {UseShellExecute=false,CreateNoWindow=true};
                    using(var process=System.Diagnostics.Process.Start(start))
                    {
                        Assert.True(process.WaitForExit(120000));
                        Assert.AreEqual(0,process.ExitCode);
                    }
                }
            }
            finally
            {
                camera.targetTexture=world.WorldCamera.targetTexture=world.BackgroundCamera.targetTexture=null;
                world.WorldCamera.ResetAspect();Call("ApplySafeArea");
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;
                output.Release(); Object.Destroy(pixels);Object.Destroy(output);Object.Destroy(camera.gameObject);
                Call("ShowGoals");
            }
        }
    }
}
