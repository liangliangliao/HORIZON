using System.IO;
using System.Collections;
using System.Reflection;
using System.Linq;
using Horizon.Game;
using Horizon.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Horizon.Tests
{
    public sealed class FeedbackInteractionTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void UnstartedBlockedAndForeignPointerReleasesCannotPlay()
        {
            var go = new GameObject("Gesture", typeof(RectTransform), typeof(HorizonCardDrag));
            try
            {
                var drag = go.GetComponent<HorizonCardDrag>();
                int plays = 0;
                drag.Played = _ => plays++;
                drag.IsOverTarget = _ => true;
                var first = new PointerEventData(null) { pointerId = 1 };
                drag.OnEndDrag(first);
                Assert.AreEqual(0, plays, "A release alone is not an action.");
                drag.CanBegin = _ => false;
                drag.OnBeginDrag(first); drag.OnEndDrag(first);
                Assert.AreEqual(0, plays, "An overlay or another finger can own input.");
                drag.CanBegin = _ => true;
                drag.OnBeginDrag(first);
                drag.OnEndDrag(new PointerEventData(null) { pointerId = 2 });
                Assert.AreEqual(0, plays);
                drag.OnEndDrag(first); drag.OnEndDrag(first);
                Assert.AreEqual(1, plays, "A completed gesture is consumed once.");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PersistedReceiptsKeepActualChangesAndReadingPosition()
        {
            var receipt = new FeedbackRecord { kind = FeedbackKind.Echoes, runNumber = 2, day = 7,
                page = 1, presented = true, stardust = 6 };
            receipt.beats.Add(new FeedbackBeat { source = "刻意练习", sourceDay = 4, delta = new ResourceDelta(0,0,0,0,0,3) });
            receipt.beats.Add(new FeedbackBeat { source = "早点休息", sourceDay = 5, delta = new ResourceDelta(1) });
            FeedbackRecord restored = JsonUtility.FromJson<FeedbackRecord>(JsonUtility.ToJson(receipt));
            Assert.AreEqual(1, restored.page); Assert.IsTrue(restored.presented);
            Assert.AreEqual(3, restored.beats[0].delta.ability);
            Assert.AreEqual(1, restored.beats[1].delta.energy);
            Assert.AreEqual(6, restored.stardust);
            Assert.AreEqual("今天 · 立即恢复", PlayExperience.DestinationLabel(CardCatalog.FindById("rest"), 1));
            Assert.That(PlayExperience.DestinationLabel(CardCatalog.FindById("practice"), 11), Does.Contain("截止日之后"));
        }

        [Test]
        public void SculptedMeshesHaveFiniteGeometryAndOutwardPortalNormals()
        {
            Mesh[] meshes = { HorizonSculpt.SoftBlock(), HorizonSculpt.Leaf(), HorizonSculpt.Torus(2,0.08f) };
            try
            {
                foreach (Mesh mesh in meshes)
                {
                    Assert.Greater(mesh.vertexCount, 8);
                    foreach (Vector3 v in mesh.vertices)
                        Assert.IsFalse(float.IsNaN(v.x) || float.IsInfinity(v.y) || float.IsNaN(v.z));
                    foreach (int index in mesh.triangles) Assert.That(index, Is.InRange(0,mesh.vertexCount - 1));
                }
                Assert.Greater(meshes[2].normals[0].x, 0.5f, "The portal's outer surface faces outwards.");
            }
            finally { foreach (Mesh mesh in meshes) Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void ArtShadersImportWithoutCompilationErrors()
        {
            foreach (string name in new[] { "HorizonLit", "HorizonGlow", "HorizonAtmosphere", "HorizonContact", "HorizonBloom", "HorizonRewardAura", "HorizonRevealField" })
            {
                Shader shader = Resources.Load<Shader>(name);
                Assert.IsNotNull(shader, name);
                foreach (var message in ShaderUtil.GetShaderMessages(shader))
                    Assert.AreNotEqual(UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error, message.severity,
                        name + ": " + message.message);
            }
        }

        [UnityTest]
        public IEnumerator LocalMovieHidesLateCreatedReceiptAndRestoresItOnSkipAndCancel()
        {
            yield return new EnterPlayMode();
            var app=Object.FindObjectOfType<HorizonApp>();
            if(app==null) app=new GameObject("Local movie isolation test").AddComponent<HorizonApp>();
            yield return null;
            typeof(HorizonApp).GetMethod("Clear",Private).Invoke(app,new object[] {false});
            var root=(RectTransform)typeof(HorizonApp).GetField("root",Private).GetValue(app);
            var world=(HorizonWorld3D)typeof(HorizonApp).GetField("world",Private).GetValue(app);
            world.ShowBoard();
            Call(app,"BindLocalCinematicCopy");
            var card=View.Panel(root,"Late receipt card",Palette.Panel,.05f,.1f,.95f,.6f).gameObject;
            card.AddComponent<PanelEntrance>();
            var button=View.Button(card.transform,"Must not accept input","继续",()=>{},0,0,1,.2f,Palette.Mint,Palette.Ink);
            var e=new DomainEvent {id="isolation",kind=DomainEventKind.TimeEcho,tier=RewardTier.Major,title="TIME ECHO",detail="来自过去的行动。",receipt=new RewardReceipt {sourceDay=2}};
            world.PresentMasterEvent(e);
            var late=View.Panel(root,"Created after Started",Palette.Panel,.05f,.65f,.95f,.9f).gameObject;
            yield return null; yield return null;
            Assert.AreEqual(new Rect(0,0,1,1),world.WorldCamera.rect);
            Assert.IsTrue(card.GetComponentsInParent<CanvasGroup>().Any(g=>g.alpha==0));
            Assert.AreEqual(0,late.GetComponentInParent<CanvasGroup>().alpha);
            Assert.IsTrue(card.GetComponentsInParent<CanvasGroup>().Any(g=>!g.blocksRaycasts));
            Assert.IsFalse(button.IsInteractable());
            Canvas canvas=root.GetComponentInParent<Canvas>();
            var target=new RenderTexture(540,960,24); target.Create();
            var pixels=new Texture2D(540,960,TextureFormat.RGB24,false);
            var ui=new GameObject("Local isolation evidence camera",typeof(Camera)).GetComponent<Camera>();
            ui.enabled=false; ui.cullingMask=1<<5; ui.nearClipPlane=.1f; ui.farClipPlane=20; ui.targetTexture=target;
            RenderMode mode=canvas.renderMode; Camera old=canvas.worldCamera; float distance=canvas.planeDistance;
            try
            {
                foreach(Transform child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=5;
                canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=ui; canvas.planeDistance=5;
                Canvas.ForceUpdateCanvases(); HorizonPortraitRenderer.Render(world,ui,canvas,target);
                RenderTexture previous=RenderTexture.active; RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,540,960),0,0); pixels.Apply(); RenderTexture.active=previous;
                string directory=System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(),"artifacts","cinematics");
                System.IO.Directory.CreateDirectory(directory);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory,"fixture-local-receipt-isolation.png"),pixels.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode=mode; canvas.worldCamera=old; canvas.planeDistance=distance;
                target.Release(); Object.Destroy(target); Object.Destroy(pixels); Object.Destroy(ui.gameObject);
            }
            yield return new WaitForSecondsRealtime(.35f);
            world.Cinematics.SkipPending(); yield return null;
            Assert.IsTrue(card.GetComponents<CanvasGroup>().All(g=>g.alpha==1)); Assert.IsTrue(button.IsInteractable());
            e.id="cancel-isolation"; world.PresentMasterEvent(e); yield return null;
            world.Cinematics.CancelAll(); yield return null;
            Assert.AreEqual(root,late.transform.parent);
            Assert.IsFalse(root.Find("Reward cinematic captions").gameObject.activeSelf);
            Call(app,"BindLocalCinematicCopy"); e.id="new-page-before-old-destroy"; world.PresentMasterEvent(e);
            yield return null;
            Assert.AreEqual(1,root.GetComponentsInChildren<CinematicCaption>(true).Count(c=>c.gameObject.activeInHierarchy),
                "A cancelled caption must not resurrect when the replacement page starts in the same frame.");
            world.Cinematics.SkipPending();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator MultipleEchoReceiptsWaitAndResumeAtTheUnreadBeat()
        {
            yield return new EnterPlayMode();
            HorizonApp app = Object.FindObjectOfType<HorizonApp>();
            if (app == null) app = new GameObject("Receipt test").AddComponent<HorizonApp>();
            yield return null;
            var session = new GameSession(2,15, 4);
            var archive = new ArchiveData { active = session.Snapshot(), nextRareRun = 99 };
            archive.wallet.Claim("test echoes",6);
            archive.pendingFeedback = new FeedbackRecord { kind = FeedbackKind.Echoes, runNumber = 2, day = 1,
                title = "两条回声", description = "实际变化", stardust = 6 };
            archive.pendingFeedback.beats.Add(new FeedbackBeat { title = "努力回来了", source = "练习", sourceDay = 1,
                destinationDay = 1, delta = new ResourceDelta(0,0,0,0,0,3), meaning = "第一条" });
            archive.pendingFeedback.beats.Add(new FeedbackBeat { title = "休息回来了", source = "休息", sourceDay = 1,
                destinationDay = 1, delta = PracticeReward.FromTicks(new[] { 882, -7, 0, 0, 0, 0 }), meaning = "第二条" });
            Set(app,"session",session); Set(app,"archive",archive); Call(app,"ShowFeedback");
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.IsNull(ButtonNamed(app,"Play prize draw"));
            ButtonNamed(app,"Review echo details").onClick.Invoke();
            Assert.IsNull(ButtonNamed(app,"Play prize draw"));
            yield return new WaitForSecondsRealtime(0.35f);
            Button next = ButtonNamed(app,"Continue result");
            Assert.That(next.GetComponentInChildren<Text>().text, Does.Contain("下一条回声"));
            next.onClick.Invoke(); next.onClick.Invoke(); yield return null;
            Assert.AreEqual(1,archive.pendingFeedback.page);
            Assert.IsNotNull(archive.pendingFeedback,"A double tap cannot skip the next receipt.");
            Assert.AreEqual(1,session.Day);
            Assert.AreEqual(6,archive.wallet.stardust);
            var restored = JsonUtility.FromJson<ArchiveData>(PlayerPrefs.GetString("HORIZON.PROTOTYPE.V1"));
            restored.Repair(); Set(app,"archive",restored); Call(app,"ContinueRun"); yield return null;
            Assert.AreEqual(1,restored.pendingFeedback.page);
            Assert.AreEqual(6,restored.wallet.stardust);
            Assert.IsFalse(Get<RectTransform>(app,"root").GetComponentsInChildren<RewardCounter>().Length > 0,
                "Resuming an already presented result does not replay collection.");
            string text = string.Join(" ",System.Array.ConvertAll(Get<RectTransform>(app,"root").GetComponentsInChildren<Text>(), t => t.text));
            Assert.That(text, Does.Contain("第二条"));
            Assert.That(text, Does.Contain("+0.0882"));
            Assert.That(text, Does.Contain("-0.0007"));
            yield return new WaitForSecondsRealtime(0.3f);
            ButtonNamed(app,"Continue result").onClick.Invoke(); yield return null;
            Assert.IsNull(restored.pendingFeedback);
            Assert.AreEqual(1,Get<GameSession>(app,"session").Day);
            PlayerPrefs.DeleteKey("HORIZON.PROTOTYPE.V1");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(1100000)]
        public IEnumerator ThemePreviewsUseBothRealDirectorsWithoutChangingTheSave()
        {
            yield return new EnterPlayMode();
            var app=Object.FindObjectOfType<HorizonApp>() ?? new GameObject("Preview tests").AddComponent<HorizonApp>();
            yield return null;
            var root=Get<RectTransform>(app,"root");
            var world=Get<HorizonWorld3D>(app,"world");
            var archive=new ArchiveData {nextRareRun=99};
            archive.Repair();
            archive.preferences.sound=false;
            archive.preferences.haptics=false;
            archive.preferences.reducedMotion=false;
            Set(app,"archive",archive);
            Set(app,"busy",false);
            Call(app,"ApplyPreferences");
            Call(app,"DrawSettings");
            string before=JsonUtility.ToJson(archive);
            var canvas=root.GetComponentInParent<Canvas>();
            var priorMode=canvas.renderMode;
            var priorCamera=canvas.worldCamera;
            float priorDistance=canvas.planeDistance;
            int rate=Time.captureFramerate;
            var camera=new GameObject("Theme review camera",typeof(Camera)).GetComponent<Camera>();
            camera.enabled=false; camera.cullingMask=1<<5; camera.nearClipPlane=.1f; camera.farClipPlane=20;
            var target=new RenderTexture(360,640,24); target.Create(); camera.targetTexture=target;
            var pixels=new Texture2D(360,640,TextureFormat.RGB24,false);
            try
            {
                const int fps=24;
                Time.captureFramerate=fps;
                world.Cinematics.enabled=false;
                world.WorldCamera.aspect=9f/16;
                foreach(string id in new[]{"jog","study","tidy","dinner","smalljob"})
                foreach(bool echo in new[]{false,true})
                {
                    var button=ButtonNamed(app,(echo?"Echo ":"Today ")+id);
                    Assert.NotNull(button);
                    button.onClick.Invoke();
                    string path="artifacts/theme-preview/"+id+(echo?"-echo":"-today");
                    Directory.CreateDirectory(path);
                    string subject=(echo?"Return of ":"Action • ")+RevealTheme.For(id).Motif;
                    int last=-1,frame=0;
                    byte[] mix=null;
                    bool visible=false,arcsVisible=false,arcsHeld=false;
                    float maxLength=echo?RecordedEchoStory.DurationFor(6):PracticeRewardCinematic.Duration;
                    while(Get<bool>(app,"themePreview") && frame<(maxLength+1)*fps)
                    {
                        if(last==Time.frameCount) { yield return null; continue; }
                        last=Time.frameCount;
                        var stage=world.GetComponentsInChildren<Transform>().FirstOrDefault(o=>o.name==subject);
                        if(stage!=null && stage.GetComponentsInChildren<Renderer>().Any(r=>r.enabled)) visible=true;
                        if(stage!=null)
                        {
                            var arc=stage.Find("Gathering arc 0");
                            Assert.NotNull(arc);
                            if(arc.gameObject.activeInHierarchy) arcsVisible=true;
                            float seconds=frame/(float)fps;
                            if(seconds>=RevealRhythm.Hold(echo)+.085f && seconds<RevealRhythm.Impact(echo))
                            {
                                Assert.IsFalse(arc.gameObject.activeInHierarchy);
                                arcsHeld=true;
                            }
                        }
                        foreach(Transform child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=5;
                        canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=5;
                        HorizonPortraitRenderer.Render(world,camera,canvas,target);
                        var previous=RenderTexture.active;
                        try
                        {
                            RenderTexture.active=target;
                            pixels.ReadPixels(new Rect(0,0,360,640),0,0); pixels.Apply();
                        }
                        finally { RenderTexture.active=previous; }
                        File.WriteAllBytes(Path.Combine(path,$"frame-{frame++:D5}.jpg"),pixels.EncodeToJPG(92));
                        if(frame%(fps/2)==0) mix=echo?world.RecordedCinemaPcm():world.RecordedPracticePcm();
                        if(echo) world.Cinematics.Advance(1f/fps);
                        yield return null;
                    }
                    Assert.IsTrue(visible,subject);
                    Assert.IsTrue(arcsVisible && arcsHeld,subject+" missed the sweep or the still beat");
                    Assert.IsFalse(Get<bool>(app,"themePreview"),"Preview failed to return to settings: "+id);
                    Assert.IsNotNull(mix);
                    Assert.IsTrue(mix.Any(v=>v!=0));
                    // The hold must be silent in both timelines, even after the last close pair.
                    int quiet=Mathf.CeilToInt((RevealRhythm.Hold(echo)+.01f)*22050)*2;
                    int impact=Mathf.CeilToInt(RevealRhythm.Impact(echo)*22050)*2;
                    Assert.Greater(mix.Length,impact);
                    Assert.IsTrue(mix.Skip(quiet).Take(impact-quiet).All(v=>v==0),subject+" silent pause");
                    Assert.IsTrue(mix.Skip(quiet-22050).Take(22050).Any(v=>v!=0),subject+" approach sound");
                    File.WriteAllBytes(Path.Combine(path,"cues.pcm"),mix);
                    Assert.AreEqual(before,JsonUtility.ToJson(archive));
                    yield return null;
                }
            }
            finally
            {
                Call(app,"EndThemePreview");
                Call(app,"CloseSettings");
                canvas.renderMode=priorMode; canvas.worldCamera=priorCamera; canvas.planeDistance=priorDistance;
                world.Cinematics.enabled=true; Time.captureFramerate=rate; world.WorldCamera.ResetAspect();
                camera.targetTexture=null; target.Release(); Object.Destroy(target); Object.Destroy(pixels); Object.Destroy(camera.gameObject);
            }
            yield return new ExitPlayMode();
        }

        private static Button ButtonNamed(HorizonApp app,string name)
        { return System.Array.Find(Get<RectTransform>(app,"root").GetComponentsInChildren<Button>(), b => b.name == name); }
        private static T Get<T>(HorizonApp app,string name) { return (T)typeof(HorizonApp).GetField(name,Private).GetValue(app); }
        private static void Set(HorizonApp app,string name,object value) { typeof(HorizonApp).GetField(name,Private).SetValue(app,value); }
        private static void Call(HorizonApp app,string name) { typeof(HorizonApp).GetMethod(name,Private).Invoke(app,null); }
    }
}
