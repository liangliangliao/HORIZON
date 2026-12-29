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

        // Use the runtime stage, overlay and clocks. Frames are sampled by elapsed
        // time so software rendering speed on the CI machine cannot change the cut.
        // Only this test renders hundreds of frames on the Linux software GPU.
        [UnityTest, NUnit.Framework.Timeout(2400000)]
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
            // The software render may take several minutes. Keep the effects
            // on the game clock, including exactly 8,820 silent samples per cut.
            var soundtrack=new System.Collections.Generic.List<short>();
            byte[] Read()
            {
                Canvas.ForceUpdateCanvases();
                world.BackgroundCamera.Render();world.WorldCamera.Render();camera.Render();
                var prev=RenderTexture.active; RenderTexture.active=output;
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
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
                Still("start");Tap("Accounting example");Tap("Local plan");Still("accounting");Tap("Adopt plan");
                Tap("New goal");Type("Goal title","从零基础到独立胜任软件测试工程师");Type("Situation","零基础，每周 6 小时");
                Still("prompt");Tap("Local plan");Still("map");Tap("Adopt plan");
                Tap("All goals");Still("goals");Tap("Select goal 1");Still("today");Tap("Current action");Still("step");
                var bank=GoalFilms.Read(GoalPlanTests.Asset("Films"));
                var examples=archive.goals.Selected.steps.Concat(GoalPlanTests.Example("Accounting").steps)
                    .Select(step=>step.task).ToArray();
                foreach(var film in bank.scenes)
                {
                    string title=examples.FirstOrDefault(task=>task.kind==film.id)?.title ??
                        (film.id=="care"?"陪家人走一段路":film.id=="recover"?"停下来做一次呼吸练习":"每天走完一公里");
                    Call("PlayGoalFilm",film,title,(Action)(()=>{}));
                    var tick=Get<Action<float>>("goalTick");Set("goalTick",null);
                    if(film.id=="project" || film.id=="practice" || film.id=="cooperate")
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
                    yield return Movie(receipt.FilmDuration,tick,true);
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
                    yield return Movie(draw.FilmDuration,tick,true);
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
                    yield return Movie(1.4f,Advance);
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
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;
                output.Release(); Object.Destroy(pixels);Object.Destroy(output);Object.Destroy(camera.gameObject);
                Call("ShowGoals");
            }
        }
    }
}
