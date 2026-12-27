using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp : MonoBehaviour
    {
        private const string SaveKey = "HORIZON.PROTOTYPE.V1";
        private const string FingerHint = "按住上方，凝视未来";
        private ArchiveData archive;
        private GameSession session;
        private RectTransform root;
        private RectTransform overlay;
        private HorizonWorld3D world;
        private bool busy;
        private int mapIndex;
        private int stationStage;
        private readonly int[] forecastOffsets = new int[6];
        private int requestedLifeLength = 12;
        private Rect lastSafeArea;
        private int viewGeneration;
        private HorizonProgress Vision { get { return HorizonProgress.Resolve(session, archive.journey, archive.calibrations); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindObjectOfType<HorizonApp>() == null)
                new GameObject("HORIZON Runtime").AddComponent<HorizonApp>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            View.Font = ChooseFont();
            archive = LoadArchive();
            if (archive.journey.Visit(DateTime.Now.ToString("yyyy-MM-dd"))) Save();
            world = new GameObject("HORIZON 3D diorama").AddComponent<HorizonWorld3D>();
            world.Initialize();
            world.SetTheme(archive.wallet.theme);
            ApplyPreferences();
            DontDestroyOnLoad(world.gameObject);

            var canvasObject = new GameObject("HORIZON Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            root = View.Rect(canvasObject.transform, "Safe area", 0, 0, 1, 1);
            ApplySafeArea();
            if (FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(events);
            }
            DontDestroyOnLoad(gameObject);
            DontDestroyOnLoad(canvasObject);
        }

        private void Start()
        {
            if (archive.goals.pending == GoalReveal.None && archive.pendingFeedback != null) ContinueRun();
            else ShowGoals();
        }

        private void Update()
        {
            if (!Screen.safeArea.Equals(lastSafeArea)) ApplySafeArea();
            if (!VisualPreferences.Paused && overlay == null && Application.isPlaying) goalTick?.Invoke(Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack();
            if (backRequested && !busy && overlay == null) { backRequested = false; ShowSettings(); }
            if (!storageNoticeShown && !busy && overlay == null && !string.IsNullOrEmpty(saveStore?.Notice)) ShowStorageNotice();
        }

        private static Font ChooseFont()
        {
            Font bundled = Resources.Load<Font>("HorizonSansSC");
            if (bundled != null) return bundled;
            string[] preferred = { "Noto Sans CJK SC", "Noto Sans SC", "PingFang SC",
                "Microsoft YaHei", "Droid Sans Fallback", "Source Han Sans" };
            string[] installed = Font.GetOSInstalledFontNames();
            foreach (string name in preferred)
                foreach (string installedName in installed)
                    if (installedName.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                        return Font.CreateDynamicFontFromOSFont(installedName, 44);
            return Font.CreateDynamicFontFromOSFont(new[] { "Arial Unicode MS", "Arial" }, 44);
        }

        private ArchiveData LoadArchive()
        {
            saveStore = new ArchiveStore(System.IO.Path.Combine(Application.persistentDataPath, "HORIZON.life.json"), SaveKey);
            return saveStore.Load();
        }

        private void Save()
        {
            if (archive == null) return;
            if (session != null && (archive.active?.runNumber == session.RunNumber || archive.runs.Contains(session.CompletedRun)))
                archive.CaptureMaster(session);
            if (session != null && (archive.active?.runNumber == session.RunNumber ||
                session.CompletedRun != null && archive.runs.Contains(session.CompletedRun))) archive.journey.Observe(session);
            if (saveStore == null) saveStore = new ArchiveStore(System.IO.Path.Combine(Application.persistentDataPath, "HORIZON.life.json"), SaveKey);
            if (!IsPractice) saveStore.Save(archive);
            if (parallelPlaying) SaveParallelSession();
        }

        private void ApplySafeArea()
        {
            Rect safe = Screen.safeArea;
            lastSafeArea = safe;
            root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        }

        private void Clear(bool immersive = false)
        {
            CancelAIRequest();
            viewGeneration++;
            goalBack = null;
            goalTick = null;
            goalSettingsReturn = null;
            if (world != null) world.EndGoalStage();
            journey = null;
            reviseAimButton = null;
            settingsVisible = false;
            SetPaused(false);
            if (world != null) world.Focus(false);
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                GameObject previous = root.GetChild(i).gameObject;
                previous.SetActive(false);
                Destroy(previous);
            }
            overlay = null;
            busy = false;
            if (!immersive) Backdrop();
        }

        private void Backdrop()
        {
            View.Fill(root, "Readable header", Palette.Ink, 0, 0.91f, 1, 1);
            View.Fill(root, "Readable actions", new Color(0.014f, 0.035f, 0.06f, 0.98f), 0, 0, 1, 0.445f);
        }

        private void ShowIntro()
        {
            Clear();
            View.Fill(root, "Black", Color.black, 0, 0, 1, 1);
            View.Label(root, "First question", "你想走向怎样的未来？", 51, Palette.Text,
                TextAnchor.MiddleCenter, 0.08f, 0.48f, 0.92f, 0.59f);
            View.Button(root, "Goals", "我的目标行动", ShowGoals, .14f,.61f,.86f,.692f,Amber,Night,36);
            View.Button(root, "Intro story chapters", "开始故事挑战", ShowChapterSelection,
                0.14f, 0.36f, 0.86f, 0.44f, Palette.Mint, Palette.Ink, 36);
            View.Button(root, "Look", "自由探索一生", () => StartCoroutine(IntroSequence()),
                0.25f, 0.255f, 0.75f, 0.325f, Palette.Panel, Palette.Text, 30);
        }

        private IEnumerator IntroSequence()
        {
            Clear();
            int generation = viewGeneration;
            world.ShowStation(0, false);
            View.Fill(root, "Black", new Color(0.012f, 0.025f, 0.043f, 0.63f), 0, 0, 1, 1);
            View.Fill(root, "Horizon", Palette.Mint, 0.1f, 0.47f, 0.9f, 0.471f);
            yield return new WaitForSeconds(0.8f);
            View.Label(root, "Promise", "想法还没有写成未来。今天，你会做什么？", 36,
                Palette.Text, TextAnchor.MiddleCenter, 0.08f, 0.29f, 0.92f, 0.39f);
            yield return new WaitForSeconds(3.5f);
            if (generation == viewGeneration) StartNewRun();
        }

        private void StartNewRun()
        {
            archive.pendingFeedback = null;
            archive.pendingMoment = null;
            archive.ghostOpen = archive.stationMemoryOpen = false;
            session = GameSession.StartMasterLife(archive.NextRunNumber, Guid.NewGuid().GetHashCode(),
                requestedLifeLength == 30 && requestedMasterMode == RunMode.Quick ? RunMode.ThirtyDays : requestedMasterMode, archive.me, archive.futureMemories, archive.knowledgeSkills);
            foreach (string tool in archive.worldview.Take(3)) if (session.UsesExpedition) session.SetWorldview(tool, true);
            requestedMasterMode = RunMode.Quick;
            requestedLifeLength = 12;
            archive.stationRun = archive.stationBeat = 0;
            archive.active = session.Snapshot();
            Save();
            BuildBoard();
            if (session.RunNumber == 1) { archive.playGuide.completed = true; Save(); }
        }

        private void ContinueRun()
        {
            if (archive.pendingFeedback != null && archive.pendingFeedback.kind == FeedbackKind.Deadline)
            {
                ShowDeadlineResult(archive.runs[archive.runs.Count - 1]);
                return;
            }
            if (archive.active == null) { StartNewRun(); return; }
            try
            {
                session = GameSession.Restore(archive.active);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not resume HORIZON run: " + exception.Message);
                StartNewRun();
                return;
            }
            if (archive.pendingFeedback != null) { ShowFeedback(); return; }
            if (session.NeedsStation)
            {
                ShowInRunStation(archive.stationRun == session.RunNumber ? archive.stationBeat : 0);
                return;
            }
            if (session.HasChosen && session.Day < session.Deadline)
            {
                StartCoroutine(AdvanceDay());
                return;
            }
            if (session.HasPredictionReview)
            {
                ShowPredictionReview();
                return;
            }
            BuildBoard();
            if (!archive.playGuide.completed && archive.playGuide.run == session.RunNumber && session.Day == 1)
                ShowPlayGuidePage(archive.playGuide.page, true);
        }

        private void ShowHome()
        {
            Clear();
            world.ShowBoard();
            WalletButton(root);
            View.Label(root, "Logo", "H O R I Z O N", 57, Palette.Text,
                TextAnchor.MiddleCenter, 0.08f, 0.82f, 0.92f, 0.91f);
            if (!IsPractice) View.Button(root, "Goals", "我的目标行动", ShowGoals,.12f,.612f,.88f,.697f,Amber,Night,35);
            View.Button(root, "Continue", "继续一生", ContinueRun, 0.12f, 0.245f, 0.88f, 0.317f,
                Palette.Mint, Palette.Ink, 37);
            View.Button(root, "Map", "时间地图", () => ShowMap(false), 0.12f, 0.154f, 0.49f, 0.23f,
                Palette.Panel, Palette.Text);
            View.Button(root, "Station", "未来站", ShowStation, 0.51f, 0.154f, 0.88f, 0.23f,
                Palette.Panel, Palette.Text);
            View.Button(root, "Echoes", "回声档案", ShowEchoArchive, 0.12f, 0.066f, 0.88f, 0.139f,
                Palette.Panel, Palette.Text);
            View.Button(root, "Journey", "时间视野 · " + JourneyProgress.Name(archive.journey.Chapter), ShowJourney,
                0.14f, 0.763f, 0.86f, 0.804f, Palette.Deep, Palette.Muted, 24);
            BuildMasterHome();
            AddPracticeEntry(root);
            View.Button(root, "Story chapters", "故事挑战 · 穿过困难，走向未来", ShowChapterSelection,
                0.12f, 0.413f, 0.88f, 0.496f, Palette.Mint, Palette.Ink, 35);
        }

        private void BuildBoard()
        {
            if (archive.pendingFeedback != null) { ShowFeedback(); return; }
            if (session != null && session.HasPredictionReview) { ShowPredictionReview(); return; }
            if (session != null && session.CanPredict) { ShowPrediction(); return; }
            Clear(true);
            if (session == null) return;
            world.ShowBoard();
            BuildProjectBoard();
            world.SetTimeline(session.Actions, session.Deadline);
            if (ShowChapterMoment()) return;
            if (session.UsesExpedition && ShowMirrorEncounter()) return;
            if (TryRareMoment()) return;
            if (session.RunNumber == 2 && session.CatalogVersion >= 2 && session.Day == 1 && !archive.seenSecondLife)
                ShowSecondLife();
        }

        private void WalletButton(Transform parent)
        {
            View.Button(parent, "Stardust wallet", "星尘 " + archive.wallet.stardust, ShowThemes,
                0.60f, 0.95f, 0.81f, 0.988f, Palette.Panel, Palette.Gold, 25);
            View.Button(parent, "Settings", "设置", ShowSettings,
                0.825f, 0.95f, 0.945f, 0.988f, Palette.Panel, Palette.Muted, 22);
        }

        private void ShowThemes()
        {
            if (busy || overlay != null) return;
            overlay = View.Rect(root, "Scenery wardrobe", 0, 0, 1, 1);
            View.Fill(overlay, "Wardrobe shade", new Color(0.008f, 0.022f, 0.035f, 0.95f), 0, 0, 1, 1, true);
            View.Label(overlay, "Wardrobe title", "给你的未来换一种颜色", 43, Palette.Text,
                TextAnchor.MiddleCenter, 0.06f, 0.8f, 0.94f, 0.9f);
            Text balance = View.Label(overlay, "Balance", "星尘 " + archive.wallet.stardust, 35, Palette.Gold,
                TextAnchor.MiddleCenter, 0.1f, 0.71f, 0.9f, 0.78f);
            string[] names = { "夜航 · 蓝色城市", "黎明 · 琥珀天空", "极光 · 紫色梦境" };
            for (int i = 0; i < 3; i++)
            {
                int theme = i;
                float y = 0.58f - i * 0.135f;
                bool owned = archive.wallet.ownedThemes.Contains(i);
                string suffix = archive.wallet.theme == i ? "已使用" : owned ? "已拥有" : RewardWallet.ThemeCost(i) + " 星尘";
                View.Button(overlay, "Theme " + i, names[i] + "\n" + suffix, () =>
                {
                    if (!archive.wallet.SelectTheme(theme))
                    {
                        balance.text = "还需 " + (RewardWallet.ThemeCost(theme) - archive.wallet.stardust) + " 星尘";
                        return;
                    }
                    world.SetTheme(theme);
                    Save();
                    Destroy(overlay.gameObject);
                    overlay = null;
                    if (session != null && !session.HasChosen) BuildBoard(); else ShowHome();
                    ShowThemes();
                }, 0.1f, y, 0.9f, y + 0.105f, Palette.Panel, i == archive.wallet.theme ? Palette.Mint : Palette.Text, 31);
            }
            View.Label(overlay, "Cosmetic only", "行动、回声、因果链都会获得星尘。\n星尘用于场景外观，三种颜色遵循相同规则。", 27,
                Palette.Muted, TextAnchor.MiddleCenter, 0.09f, 0.155f, 0.91f, 0.265f);
            View.Button(overlay, "Close wardrobe", "返回", () => { Destroy(overlay.gameObject); overlay = null; },
                0.2f, 0.065f, 0.8f, 0.13f, Palette.Mint, Palette.Ink);
        }

        private void ShowGoal()
        {
            if (session?.Master?.chapter != null) { ShowChapterProgress(); return; }
            if (busy || overlay != null || session == null) return;
            overlay = View.Rect(root, "How to play", 0, 0, 1, 1);
            View.Fill(overlay, "Goal shade", new Color(0.01f, 0.028f, 0.048f, 0.97f), 0, 0, 1, 1, true);
            View.Label(overlay, "Goal title", "第 " + session.Deadline + " 天 · 带着准备好的自己抵达", 39, Palette.Text,
                TextAnchor.MiddleCenter, 0.06f, 0.84f, 0.94f, 0.94f);
            View.Label(overlay, "Core rule", "先想象一个方向，每天亲手做一件事。\n成长、恢复与支援，一起构成截止日的准备。", 30,
                Palette.Muted, TextAnchor.MiddleCenter, 0.07f, 0.715f, 0.93f, 0.825f);
            string[] titles = { "成长准备 · 努力需要时间兑现", "状态准备 · 照顾抵达时的自己", "支持准备 · 留下连接与生活余量" };
            for (int i = 0; i < 3; i++)
            {
                float y = 0.545f - i * 0.15f;
                View.Panel(overlay, "Gate progress", Palette.Panel, 0.075f, y, 0.925f, y + 0.135f, 25);
                View.Label(overlay, "Gate name", titles[i], 32, Palette.Mint,
                    TextAnchor.MiddleLeft, 0.115f, y + 0.074f, 0.885f, y + 0.126f);
                View.Label(overlay, "Gate progress", PlayExperience.GateReason(session, i), 26, Palette.Text,
                    TextAnchor.MiddleLeft, 0.115f, y + 0.01f, 0.885f, y + 0.075f);
            }
            View.Label(overlay, "All states", "精力 " + session.Energy + "   心情 " + session.Mood + "   专注 " + session.Insight +
                "\n关系 " + session.Relation + "   金钱 " + session.Money + "   能力 " + session.Ability + "    / 上限 10", 28,
                Palette.Gold, TextAnchor.MiddleCenter, 0.07f, 0.145f, 0.93f, 0.235f);
            View.Button(overlay, "Got it", "明白了，回到今天", () => {
                archive.journey.Remember(LifeLesson.Preparation); Save();
                Destroy(overlay.gameObject); overlay = null;
            },
                0.13f, 0.055f, 0.87f, 0.125f, Palette.Mint, Palette.Ink, 30);
        }

        private void ShowFeedback()
        {
            if (TryMasterSpectacle(RenderFeedbackReceipt)) return;
            RenderFeedbackReceipt();
        }

        private void ContinueFeedback()
        {
            if (busy || archive.pendingFeedback == null) return;
            FeedbackRecord receipt = archive.pendingFeedback;
            if (receipt.kind == FeedbackKind.Echoes && receipt.beats != null &&
                receipt.beats.Exists(b => b.sourceDay > 0 && b.sourceDay < receipt.day))
                archive.journey.Remember(LifeLesson.Returns);
            if (receipt.beats != null && receipt.page < receipt.beats.Count - 1)
            {
                receipt.page++;
                Save();
                ShowFeedback();
                return;
            }
            FeedbackKind kind = receipt.kind;
            archive.pendingFeedback = null;
            Save();
            if (kind == FeedbackKind.Choice)
            {
                if (session.NeedsStation) StartCoroutine(EnterStation());
                else StartCoroutine(AdvanceDay());
            }
            else if (session.HasPredictionReview) ShowPredictionReview();
            else BuildBoard();
        }

        private void ResultText(Transform parent, string description)
        {
            RectTransform viewport = View.Rect(parent, "Readable explanation", 0.065f, 0.33f, 0.935f, 0.78f);
            viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            RectTransform content = View.Rect(viewport, "Result content", 0, 1, 1, 1);
            content.pivot = new Vector2(0.5f, 1);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Text text = View.Label(content, "Result explanation", description, 30, Palette.Mint,
                TextAnchor.UpperLeft, 0, 0, 1, 1);
            text.resizeTextForBestFit = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            scroll.content = content;
            scroll.verticalNormalizedPosition = 1;
        }

        private void StarBurst(int amount, Vector2 start)
        {
            if (archive.preferences.reducedMotion) return;
            ReceiptPulse(root, start, Palette.Gold);
            for (int i = 0; i < Mathf.Clamp(amount * 3, 6, 20); i++)
            {
                RectTransform coin = View.Rect(root, "Collected stardust",
                    start.x - 0.009f, start.y - 0.005f, start.x + 0.009f, start.y + 0.005f);
                var star = coin.gameObject.AddComponent<StardustGraphic>();
                star.color = Palette.Gold; star.raycastTarget = false;
                var flight = coin.gameObject.AddComponent<RewardFlight>();
                flight.StartPoint = start;
                flight.Index = i;
            }
        }

        private void PrepareDeadlineFeedback(RunRecord run, int actionStars)
        {
            int stars = actionStars + archive.wallet.Claim("run:" + run.number + ":deadline", 5 + run.boss.passed * 8);
            archive.pendingFeedback = new FeedbackRecord
            {
                kind = FeedbackKind.Deadline, runNumber = run.number, day = GameSession.RunLength(run),
                title = "你点亮了 " + run.boss.passed + " / 3 道门", stardust = stars
            };
        }

        private void ShowPrediction()
        {
            if (session.UsesSixPredictionAxes) { ShowExpandedPrediction(true); return; }
            Clear();
            int generation = viewGeneration;
            Array.Clear(forecastOffsets, 0, forecastOffsets.Length);
            View.Fill(root, "Prediction hush", new Color(0.01f, 0.03f, 0.05f, 0.75f), 0, 0, 1, 1);
            View.Label(root, "Day", "DAY " + session.Day.ToString("00") + " / " + session.Deadline, 31, Palette.Muted,
                TextAnchor.MiddleCenter, 0.1f, 0.88f, 0.9f, 0.94f);
            View.Label(root, "Prediction title", "画下三天后的自己", 47, Palette.Text,
                TextAnchor.MiddleCenter, 0.06f, 0.77f, 0.94f, 0.85f);
            View.Label(root, "Prediction note", "现在：精力 " + session.Energy + " · 心情 " + session.Mood + " · 专注 " + session.Insight + "\n三天后会怎样？用 + / - 写下你的预测。", 28,
                Palette.Muted, TextAnchor.MiddleCenter, 0.07f, 0.7f, 0.93f, 0.77f);
            string[] names = { "精力", "心情", "专注" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                float x = 0.14f + i * 0.29f;
                View.Label(root, "Axis name", names[i], 31, Palette.Text,
                    TextAnchor.MiddleCenter, x - 0.035f, 0.625f, x + 0.18f, 0.68f);
                Image track = View.Fill(root, "Draw future", new Color(0.04f, 0.11f, 0.14f, 0.88f),
                    x, 0.33f, x + 0.15f, 0.625f, true);
                View.Fill(track.transform, "Zero", new Color(0.84f, 0.88f, 0.85f, 0.4f),
                    0.12f, 0.498f, 0.88f, 0.502f);
                RectTransform marker = View.Panel(track.transform, "Forecast mark", Palette.Mint,
                    0.23f, 0.47f, 0.77f, 0.53f, 23).rectTransform;
                Text value = View.Label(root, "Forecast value", "不变", 27, Palette.Mint,
                    TextAnchor.MiddleCenter, x - 0.05f, 0.26f, x + 0.2f, 0.32f);
                PredictionAxisDrag axis = track.gameObject.AddComponent<PredictionAxisDrag>();
                Action<int> change = next =>
                {
                    if (generation != viewGeneration) return;
                    forecastOffsets[index] = next;
                    axis.Initialize(next);
                    float center = 0.1f + (next + 3) / 6f * 0.8f;
                    marker.anchorMin = new Vector2(0.23f, center - 0.03f);
                    marker.anchorMax = new Vector2(0.77f, center + 0.03f);
                    value.text = Direction(next);
                };
                axis.Changed = change;
                View.Button(track.transform, "Prediction increase " + index, "+", () => change(Mathf.Min(3, forecastOffsets[index] + 1)),
                    0.1f, 0.82f, 0.9f, 0.98f, Palette.Panel, Palette.Text, 30);
                View.Button(track.transform, "Prediction decrease " + index, "-", () => change(Mathf.Max(-3, forecastOffsets[index] - 1)),
                    0.1f, 0.02f, 0.9f, 0.18f, Palette.Panel, Palette.Text, 30);
            }
            View.Label(root, "Seal line", "预测不是答案，是你此刻理解世界的方式。", 29,
                Palette.Text, TextAnchor.MiddleCenter, 0.08f, 0.19f, 0.92f, 0.25f);
            View.Button(root, "Lock prediction", "封存预测  /  LOCK", () =>
            {
                if (generation != viewGeneration || !session.CanPredict) return;
                session.LockPrediction(forecastOffsets[0], forecastOffsets[1], forecastOffsets[2]);
                archive.active = session.Snapshot();
                Save();
                BuildBoard();
            }, 0.15f, 0.105f, 0.85f, 0.175f, Palette.Mint, Palette.Ink, 31);
            View.Button(root, "Skip prediction", "先玩下去，暂不预测", () =>
            {
                if (generation != viewGeneration || !session.CanPredict) return;
                session.SkipPrediction();
                archive.active = session.Snapshot();
                Save();
                BuildBoard();
            }, 0.18f, 0.025f, 0.82f, 0.083f, Palette.Panel, Palette.Muted, 27);
        }

        private static string Direction(int value)
        {
            return value == 0 ? "不变" : value > 0 ? "上升 " + value : "下降 " + -value;
        }

        private void ShowPredictionReview()
        {
            Clear();
            int generation = viewGeneration;
            PredictionRecord prediction = session.Prediction;
            bool close = prediction.accurate;
            View.Fill(root, "Comparison hush", new Color(0.01f, 0.03f, 0.05f, 0.82f), 0, 0, 1, 1);
            View.Label(root, "Day", "DAY " + prediction.dueDay.ToString("00") + " / DAY " + prediction.sourceDay.ToString("00"), 29, Palette.Muted,
                TextAnchor.MiddleCenter, 0.08f, 0.89f, 0.92f, 0.95f);
            View.Label(root, "Verdict", close ? "SYNCHRONIZED" : "SURPRISE", 53,
                close ? Palette.Mint : Palette.Gold, TextAnchor.MiddleCenter,
                0.04f, 0.75f, 0.96f, 0.85f);
            View.Label(root, "Verdict line", close ? "你看见了一部分即将到来的自己。" :
                "这里，与你想的不一样。", 33, Palette.Text,
                TextAnchor.MiddleCenter, 0.06f, 0.69f, 0.94f, 0.76f);
            string[] names = prediction.sixAxes ? new[] { "精力", "心情", "专注", "关系", "金钱", "能力" } : new[] { "精力", "心情", "专注" };
            int[] expected = { prediction.energy, prediction.mood, prediction.insight, prediction.relation, prediction.money, prediction.ability };
            int[] actual = { prediction.actualEnergy, prediction.actualMood, prediction.actualInsight, prediction.actualRelation, prediction.actualMoney, prediction.actualAbility };
            View.Label(root, "Legend", "琥珀 · 你的预测       薄荷 · 真实结果", 24, Palette.Muted,
                TextAnchor.MiddleCenter, 0.08f, 0.62f, 0.92f, 0.68f);
            for (int i = 0; i < names.Length; i++)
            {
                float y = (prediction.sixAxes ? 0.576f : 0.55f) - i * (prediction.sixAxes ? 0.055f : 0.115f);
                View.Label(root, "Axis name", names[i], prediction.sixAxes ? 24 : 29, Palette.Text,
                    TextAnchor.MiddleLeft, 0.11f, y + 0.015f, 0.27f, y + 0.068f);
                View.Fill(root, "Comparison rail", new Color(0.44f, 0.65f, 0.64f, 0.52f),
                    0.31f, y + 0.032f, 0.81f, y + 0.034f);
                float scale = Mathf.Max(3, Mathf.Abs(actual[i]));
                float forecastX = 0.31f + (expected[i] + scale) / (scale * 2) * 0.5f;
                float actualX = 0.31f + (actual[i] + scale) / (scale * 2) * 0.5f;
                View.Panel(root, "Forecast point", Palette.Gold,
                    forecastX - 0.012f, y + 0.035f, forecastX + 0.012f, y + 0.048f, 13);
                RectTransform point = View.Panel(root, "Actual point", Palette.Mint,
                    forecastX - 0.012f, y + 0.018f, forecastX + 0.012f, y + 0.031f, 13).rectTransform;
                StartCoroutine(MovePredictionPoint(point, forecastX, actualX, y, viewGeneration));
                View.Label(root, "Comparison text", Direction(expected[i]) + "  /  " + Direction(actual[i]),
                    22, Palette.Muted, TextAnchor.MiddleLeft, 0.31f, y - 0.015f, 0.89f, y + 0.016f);
            }
            if (close)
                View.Label(root, "Understanding", ForecastKnowledge.UnlockAt(archive.calibrations + 1),
                    29, Palette.Mint,
                    TextAnchor.MiddleCenter, 0.08f, 0.237f, 0.92f, prediction.sixAxes ? 0.272f : 0.29f);
            View.Button(root, "Why", "为什么？  看这段时间的实际变化", ShowPredictionWhy,
                0.13f, 0.16f, 0.87f, 0.225f, Palette.Panel, Palette.Text, 26);
            View.Button(root, "Continue", "继续前行", () =>
            {
                if (generation != viewGeneration) return;
                if (!archive.ReviewPrediction(session)) return;
                Save();
                BuildBoard();
            }, 0.17f, 0.06f, 0.83f, 0.13f, Palette.Mint, Palette.Ink);
        }

        private static string Roman(int value) { return new[] { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" }[Mathf.Clamp(value - 1, 0, 7)]; }

        private void CommitAction(string id)
        {
            if (busy || session == null || session.HasChosen || archive.pendingFeedback != null) return;
            CardSpec card = Array.Find(session.Hand, c => c.Id == id);
            if (card == null || !session.CanPlay(card)) return;
            busy = true;
            CloseMasterPage();
            RunSnapshot before = session.Snapshot();
            ActionRecord action = session.Choose(card.Id);
            session.RecordChoiceDuration((int)Mathf.Clamp((Time.unscaledTime - choiceVisibleSince) * 1000, 0, 300000));
            int stars = archive.wallet.Claim("run:" + session.RunNumber + ":action:" + session.Day, 1);
            ResourceDelta change = new ResourceDelta(session.Energy - before.energy, session.Mood - before.mood,
                session.Insight - before.insight, session.Relation - before.relation,
                session.Money - before.money, session.Ability - before.ability);
            archive.pendingFeedback = new FeedbackRecord
            {
                kind = FeedbackKind.Choice, runNumber = session.RunNumber, day = session.Day,
                title = "今天做了「" + card.Name + "」",
                description = "今天实际变化\n" + PlayExperience.NowLabel(change) + "\n\n" +
                    PlayExperience.FutureLabel(card, session.Day, session.Deadline), stardust = stars,
                preparedGates = PreparedGateChanges(before),
                beats = new List<FeedbackBeat> { new FeedbackBeat {
                    title = card.Name, source = card.Name, sourceDay = session.Day,
                    destinationDay = action.echoDay, intent = card.Kind, delta = change, support = card.GivesSupport,
                    meaning = PlayExperience.FutureLabel(card, session.Day, session.Deadline), stardust = stars } }
            };
            if (session.CompletedRun == null) archive.active = session.Snapshot();
            else
            {
                archive.runs.Add(session.CompletedRun);
                archive.active = null;
                PrepareDeadlineFeedback(session.CompletedRun, stars);
            }
            Save();
            StartCoroutine(ResolveChoice(card));
        }

        private IEnumerator ResolveChoice(CardSpec card)
        {
            // The action is already saved. Neither taps during the transition nor
            // a resume can post a second action or award the same stars again.
            View.Fill(root, "Action accepted", Color.clear, 0, 0, 1, 1, true);
            world.Accept(card.Kind, card.GivesSupport, session.Day + card.Delay);
            Haptic();
            if (!archive.preferences.reducedMotion)
            {
                JourneyBeat path = JourneyScene.ForAction(session.Aim, card);
                float start = journey == null ? 0 : journey.ResumeTime(path, session.Aim);
                Clear(true);
                busy = true;
                int generation = viewGeneration;
                DrawValley(root);
                journey.Play(path, session.Aim, start);
                SkyTitle(root, "投 身 此 刻", session.Aim == FutureAim.Unset ?
                    "我选择了今天的行动" : FutureProject.Title(session.Aim));
                View.Label(root, "Action day", "第 " + session.Day + " 天  ·  我选择", 36, Amber,
                    TextAnchor.MiddleCenter, 0.06f, 0.34f, 0.94f, 0.42f);
                View.Label(root, "My action", card.Name, 68, Paper,
                    TextAnchor.MiddleCenter, 0.045f, 0.25f, 0.955f, 0.34f);
                View.Label(root, "Step", path == JourneyBeat.Turn ? "今天，我走向了别处。" : "我向想象中的自己迈出了一步。",
                    36, Mist, TextAnchor.MiddleCenter, 0.03f, 0.17f, 0.97f, 0.25f);
                View.Label(root, "Skip hint", "轻点跳过动画", 28, Mist, TextAnchor.MiddleCenter, 0, 0.033f, 1, 0.10f);
                bool skip = false;
                Hit(root, "Skip steps", () => skip = true, 0, 0, 1, 1);
                while (generation == viewGeneration && !skip && !journey.Arrived) yield return null;
                if (generation != viewGeneration) yield break;
            }
            if (session.CompletedRun != null)
            {
                yield return BossSequence(session.CompletedRun);
                yield break;
            }
            ShowFeedback();
        }

        private IEnumerator AdvanceDay()
        {
            busy = true;
            DayTransition transition = session.Advance();
            archive.active = session.Snapshot();
            if (transition.Echos.Count >= 3 && session.RunNumber >= archive.nextRareRun && archive.pendingMoment == null)
            {
                archive.pendingMoment = new RareMoment { runNumber = session.RunNumber, day = session.Day, type = 4,
                    title = "回声风暴", description = "今天，" + transition.Echos.Count + " 个过去的选择一起抵达。\n这些光，来自你留下的行动。" };
                archive.moments.Add(archive.pendingMoment);
                archive.nextRareRun = session.RunNumber + ExperienceContent.RareGap(session.RunNumber);
            }
            if (transition.Echos.Count > 0)
            {
                string description = "";
                var beats = new List<FeedbackBeat>();
                int stars = 0;
                foreach (PendingEcho echo in transition.Echos)
                {
                    int amount = echo.depth >= 2 ? CausalGraph.Ancestors(session.CausalNodes, echo.nodeId).Count : 3;
                    int collected = archive.wallet.Claim("run:" + session.RunNumber + ":echo:" + echo.nodeId, amount);
                    stars += collected;
                    beats.Add(new FeedbackBeat { title = echo.echoName, source = echo.cardName,
                        sourceDay = echo.sourceDay, destinationDay = session.Day, intent = echo.kind,
                        delta = echo.actualDelta ?? echo.delta, support = CardCatalog.FindById(echo.cardId)?.GivesSupport ?? false,
                        meaning = "D" + echo.sourceDay + " 的「" + echo.cardName + "」，在今天留下了这些变化。" +
                            (string.IsNullOrEmpty(echo.replacementId) ? "" : "\n今天的选择也改变了：" + CardCatalog.FindById(echo.replacementId)?.Name),
                        stardust = collected, chainSize = session.EchoChainSize(echo) });
                    description += (description.Length == 0 ? "" : "\n\n") +
                        "D" + echo.sourceDay + "「" + echo.cardName + "」 → 今天\n" +
                        echo.echoName + " · " + PlayExperience.NowLabel(echo.actualDelta ?? echo.delta);
                }
                archive.pendingFeedback = new FeedbackRecord
                {
                    kind = FeedbackKind.Echoes, runNumber = session.RunNumber, day = session.Day,
                    title = transition.Echos.Count > 1 ? "过去的选择，一起回来了" : "你的选择回来了",
                    description = description, stardust = stars, beats = beats
                };
            }
            Save();
            PendingEcho strongest = transition.Echos.OrderByDescending(e => CausalGraph.Ancestors(session.CausalNodes, e.nodeId).Count).FirstOrDefault();
            if (strongest != null)
            {
                if (session.EchoChainSize(strongest) >= 3) yield return CascadeSequence(strongest);
                else yield return EchoSequence(strongest);
            }
            if (archive.pendingFeedback != null) ShowFeedback();
            else if (session.HasPredictionReview) ShowPredictionReview();
            else BuildBoard();
        }

        private void ShowInRunStation(int stage)
        {
            RenderStationBeat(stage);
        }

        private void NextStationStage()
        {
            if (busy || archive.stationMemoryOpen) return;
            busy = true;
            Haptic();
            if (stationStage < 2) ShowInRunStation(stationStage + 1);
            else if (session.RunNumber == 3 || session.Deadline >= 30 && session.Day >= 14) ShowInRunStation(3);
            else FinishStation();
        }

        private void FinishStation()
        {
            if (!session.NeedsStation) return;
            busy = true;
            session.VisitStation();
            if (session.RunNumber >= 3) archive.journey.Remember(LifeLesson.Identity);
            archive.stationRun = archive.stationBeat = 0;
            archive.stationMemoryOpen = false;
            archive.active = session.Snapshot();
            Save();
            StartCoroutine(AdvanceDay());
        }

        private IEnumerator EchoSequence(PendingEcho echo)
        {
            Clear();
            busy = true;
            world.ShowBoard();
            world.SetTimeline(session.Actions, session.Deadline);
            world.BeginEcho(echo);
            float total = archive.seenFirstEcho ? 1.4f : 2.9f;
            bool difficult = PlayExperience.IsDifficult(echo.actualDelta ?? echo.delta);
            Color echoColor = difficult ? Palette.Coral : echo.kind == CardKind.Growth ? Palette.Gold : Palette.Mint;
            View.Fill(root, "Echo shade", new Color(0.014f, 0.045f, 0.068f, 0.35f), 0, 0, 1, 1);
            View.Fill(root, "Left aberration", new Color(0.95f, 0.36f, 0.38f, 0.13f),
                0, 0.16f, 0.012f, 0.84f);
            View.Fill(root, "Right aberration", new Color(0.24f, 0.89f, 0.93f, 0.17f),
                0.988f, 0.16f, 1, 0.84f);
            View.Label(root, "Echo title", "T I M E   E C H O", 50, echoColor,
                TextAnchor.MiddleCenter, 0.06f, 0.71f, 0.94f, 0.78f);
            View.Label(root, "Echo subtitle", "有些选择，现在才抵达。", 29, Palette.Muted,
                TextAnchor.MiddleCenter, 0.1f, 0.65f, 0.9f, 0.7f);
            View.Fill(root, "Causal line", new Color(0.58f, 0.93f, 0.81f, 0.44f),
                0.12f, 0.541f, 0.88f, 0.543f);
            for (int day = echo.sourceDay; day <= echo.dueDay; day++)
            {
                float x = EchoX(day, echo.sourceDay, echo.dueDay);
                View.Panel(root, "Echo track", new Color(0.49f, 0.81f, 0.76f, 0.48f),
                    x - 0.008f, 0.537f, x + 0.008f, 0.547f, 10);
            }
            RectTransform tracer = View.Panel(root, "Rewinding light", Palette.Mint,
                0.857f, 0.529f, 0.903f, 0.555f, 24).rectTransform;
            Text dayLabel = View.Label(root, "Rewinding day", "DAY " + echo.dueDay, 34, Palette.Text,
                TextAnchor.MiddleCenter, 0.16f, 0.57f, 0.84f, 0.635f);
            yield return new WaitForSeconds(total * 0.12f);
            for (int day = echo.dueDay; day >= echo.sourceDay; day--)
            {
                float x = EchoX(day, echo.sourceDay, echo.dueDay);
                tracer.anchorMin = new Vector2(x - 0.023f, 0.529f);
                tracer.anchorMax = new Vector2(x + 0.023f, 0.555f);
                dayLabel.text = "DAY " + day;
                yield return new WaitForSeconds(total * 0.29f /
                    (echo.dueDay - echo.sourceDay + 1));
            }
            View.Panel(root, "Origin halo", new Color(0.57f, 0.96f, 0.78f, 0.18f),
                0.07f, 0.507f, 0.17f, 0.569f, 35);
            View.Label(root, "Past action", "「" + echo.cardName + "」", 43, Palette.Text,
                TextAnchor.MiddleCenter, 0.08f, 0.38f, 0.92f, 0.49f);
            View.Label(root, "How long ago", (echo.dueDay - echo.sourceDay) + "天前，种下的因。", 27,
                Palette.Muted, TextAnchor.MiddleCenter, 0.1f, 0.33f, 0.9f, 0.395f);
            yield return new WaitForSeconds(total * 0.25f);
            View.Fill(root, "Consequence flash", new Color(0.39f, 0.99f, 0.83f, 0.11f), 0, 0, 1, 1).gameObject.AddComponent<ImpactFlash>();
            View.Label(root, "Consequence", echo.echoName + "   " + PlayExperience.NowLabel(echo.actualDelta ?? echo.delta), 42,
                echoColor,
                TextAnchor.MiddleCenter, 0.06f, 0.18f, 0.94f, 0.31f);
            world.ArriveEcho(echo);
            Haptic();
            world.ReactToEcho(echo);
            if (!difficult) { EchoCrown(new Vector2(0.5f, 0.542f), echoColor, 2); StarBurst(3, new Vector2(0.5f, 0.48f)); }
            yield return new WaitForSeconds(total * 0.34f);
            archive.seenFirstEcho = true;
            Save();
        }

        private IEnumerator CascadeSequence(PendingEcho echo)
        {
            int chainSize = session.EchoChainSize(echo);
            List<CausalNode> path = CausalGraph.Ancestors(CausalGraph.ObservedGraph(session.CausalNodes), echo.nodeId);
            if (path.Count < 3) yield break;
            Clear();
            busy = true;
            world.ShowBoard();
            View.Fill(root, "Chain darkness", new Color(0.009f, 0.026f, 0.045f, chainSize >= 7 ? 1 : 0.7f),
                0, 0, 1, 1);
            View.Label(root, "Chain title", "C H A I N   F O U N D", 45, Palette.Gold,
                TextAnchor.MiddleCenter, 0.05f, 0.82f, 0.95f, 0.91f);
            bool network = chainSize >= 7;
            bool vertical = path.Count >= 5;
            View.Label(root, "Chain clue", path.Count < chainSize ? "有些来路，还在雾中。D9 再回头看看。" :
                network ? "这一刻，只剩下你走出的因果网络。" :
                "一个选择，正在改变后来的选择。", 30, Palette.Muted,
                TextAnchor.MiddleCenter, 0.08f, 0.74f, 0.92f, 0.81f);
            var positions = new Dictionary<string, Vector2>();
            for (int i = 0; i < path.Count; i++)
                positions[path[i].id] = vertical ? new Vector2(0.145f + i % 3 * 0.055f,
                    0.706f - i * (0.49f / Mathf.Max(1, path.Count - 1))) :
                    new Vector2(0.15f + i * (0.7f / (path.Count - 1)), 0.522f);
            for (int i = 0; i < path.Count; i++)
            {
                CausalNode node = path[i];
                world.Tick(i);
                Color color = NodeColor(node);
                foreach (string parent in CausalGraph.Parents(node))
                {
                    if (!positions.ContainsKey(parent)) continue;
                    TimeThreadGraphic edge = View.Rect(root, "True chain connection", 0, 0, 1, 1).gameObject.AddComponent<TimeThreadGraphic>();
                    edge.From = positions[parent]; edge.To = positions[node.id];
                    edge.color = new Color(color.r, color.g, color.b, 0.62f);
                    edge.Thickness = 4; edge.raycastTarget = false;
                }
                if (vertical)
                {
                    float y = 0.69f - i * (0.49f / Mathf.Max(1, path.Count - 1));
                    float x = positions[node.id].x;
                    View.Panel(root, "Causal node", color, x - 0.014f, y, x + 0.014f, y + 0.032f, 18);
                    View.Label(root, "Causal day", "D" + node.day, 24, color,
                        TextAnchor.MiddleLeft, 0.32f, y - 0.005f, 0.41f, y + 0.038f);
                    View.Label(root, "Causal event", node.label, 26, Palette.Text,
                        TextAnchor.MiddleLeft, 0.43f, y - 0.005f, 0.91f, y + 0.038f);
                }
                else
                {
                    float x = 0.15f + i * (0.7f / (path.Count - 1));
                    View.Panel(root, "Causal node", color, x - 0.018f, 0.502f, x + 0.018f, 0.542f, 22);
                    View.Label(root, "Causal day", "DAY " + node.day, 25, color,
                        TextAnchor.MiddleCenter, x - 0.11f, 0.555f, x + 0.11f, 0.61f);
                    View.Label(root, "Causal event", node.label, 26, Palette.Text,
                        TextAnchor.MiddleCenter, x - 0.11f, 0.42f, x + 0.11f, 0.495f);
                }
                yield return new WaitForSeconds(i == 0 ? 0.25f : 0.25f / i);
            }
            View.Fill(root, "Chain flash", new Color(1f, 0.69f, 0.4f, 0.1f), 0, 0, 1, 1).gameObject.AddComponent<ImpactFlash>();
            View.Label(root, "Cascade", "C A S C A D E  × " + chainSize, 51, Palette.Gold,
                TextAnchor.MiddleCenter, 0.06f, vertical ? 0.08f : 0.28f,
                0.94f, vertical ? 0.16f : 0.37f);
            if (!vertical)
            {
                CardSpec replacement = CardCatalog.FindById(echo.replacementId);
                View.Label(root, "Changed hand", echo.echoName + (replacement == null ? "" :
                    "。今天，你可以选择「" + replacement.Name + "」。"), 27,
                    Palette.Text, TextAnchor.MiddleCenter, 0.07f, 0.2f, 0.93f, 0.28f);
            }
            Haptic();
            bool difficult = PlayExperience.IsDifficult(echo.actualDelta ?? echo.delta);
            if (difficult) world.ReactToEcho(echo);
            else { world.Reward(chainSize, true); EchoCrown(new Vector2(0.5f, 0.522f), Palette.Gold, network ? 5 : 3);
                StarBurst(path.Count, new Vector2(0.5f, 0.48f)); }
            yield return new WaitForSeconds(network ? 0.95f : 0.66f);
        }

        private static float EchoX(int day, int source, int due)
        {
            return Mathf.Lerp(0.12f, 0.88f, (day - source) / (float)Mathf.Max(1, due - source));
        }

        private void ShowFocus()
        {
            if (busy || overlay != null || session == null || !session.TryFocus()) return;
            archive.active = session.Snapshot();
            Save();
            focusPage = 0;
            RenderFocus(false);
            world.Focus(true);
        }

        private void RenderFocus(bool compare)
        {
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = View.Rect(root, "FOCUS MODE", 0, 0, 1, 1);
            View.Fill(overlay, "Veil", new Color(0.015f, 0.05f, 0.08f, 0.97f), 0, 0, 1, 1, true);
            View.Label(overlay, "Title", compare ? "T W O   F U T U R E S" : "F O C U S   M O D E",
                44, Palette.Mint,
                TextAnchor.MiddleCenter, 0.05f, 0.78f, 0.95f, 0.89f);
            View.Label(overlay, "Subtitle", compare ? "同一个今天，可以走向不同方向。" :
                string.IsNullOrEmpty(archive.preferredIntent) ? "你在未来留下的微光" :
                "你更想保护：" + archive.ConcernName,
                32, Palette.Text,
                TextAnchor.MiddleCenter, 0.1f, 0.69f, 0.9f, 0.77f);
            if (compare)
            {
                CardSpec[] hand = session.Hand;
                CardSpec first = session.CanPlay(hand[0]) ? hand[0] : hand[2];
                CardSpec second = session.CanPlay(hand[1]) ? hand[1] :
                    first.Id == hand[2].Id ? hand[0] : hand[2];
                DrawFutureBranch(first, 0.5f, "可能 A");
                DrawFutureBranch(second, 0.29f, "可能 B");
                View.Label(overlay, "Conditional", "只计算已埋下的回声；之后的行动和连锁仍会改写未来。",
                    24, Palette.Muted, TextAnchor.MiddleCenter, 0.07f, 0.205f, 0.93f, 0.26f);
                View.Button(overlay, "Return to echoes", "查看已埋下的回声", () => RenderFocus(false),
                    0.16f, 0.125f, 0.84f, 0.19f, Palette.Panel, Palette.Text, 25);
            }
            else
            {
                DrawFocusEchoes();
            }
            View.Label(overlay, "Boss distance", "距截止日还有 " + (session.Deadline - session.Day) + " 天 · 今天的观察已经保存", 24,
                Palette.Muted, TextAnchor.MiddleCenter, 0.07f, 0.90f, 0.93f, 0.954f);
            View.Button(overlay, "Close", "回到现在", () => {
                if (Vision.Probability) archive.journey.Remember(LifeLesson.Uncertainty);
                Save(); BuildBoard();
            },
                0.19f, 0.055f, 0.81f, 0.12f, Palette.Mint, Palette.Ink);
        }

        private static string IntentName(string intent)
        {
            return intent == CardKind.Temptation.ToString() ? "留给自己的快乐" :
                intent == CardKind.Growth.ToString() ? "长期成长" : "休息与关系";
        }

        private void DrawFutureBranch(CardSpec card, float y, string title)
        {
            FutureProjection future = session.ProjectFuture(card.Id, Vision.Compare);
            RectTransform panel = View.Rect(overlay, title, 0.11f, y, 0.89f, y + 0.17f);
            View.Panel(panel, "Path", Palette.Panel, 0, 0, 1, 1, 22);
            View.Label(panel, "Action", title + "  /  " + card.Name, 31,
                future.Available ? Palette.Mint : Palette.Muted,
                TextAnchor.MiddleLeft, 0.07f, 0.66f, 0.94f, 0.94f);
            View.Label(panel, "Path detail", future.Available ?
                "DAY " + future.TargetDay + "  ·  精力" + Tendency(future.Energy - session.Energy) +
                "  心情" + Tendency(future.Mood - session.Mood) +
                "  专注" + Tendency(future.Insight - session.Insight) + "\n" +
                "关系" + Tendency(future.Relation - session.Relation) +
                "  金钱" + Tendency(future.Money - session.Money) +
                "  能力" + Tendency(future.Ability - session.Ability) : "此刻资源不足，这条路暂时走不通。",
                25, Palette.Text, TextAnchor.MiddleLeft, 0.07f, 0.29f, 0.94f, 0.7f);
            View.Label(panel, "Possible echo", future.Available && future.EchoDay > session.Deadline ?
                "截止日之后 · 本局不会兑现" : future.Available && future.EchoDay > 0 ?
                "D" + future.EchoDay + " · " + card.FutureHint : "未来仍有未写下的部分",
                23, Palette.Muted, TextAnchor.MiddleLeft, 0.07f, 0.08f, 0.94f, 0.32f);
        }

        private string Tendency(int delta)
        {
            if (delta == 0) return "→";
            string direction = delta > 0 ? "↑" : "↓";
            return Vision.Strength && Mathf.Abs(delta) >= 2 ? direction + direction : direction;
        }

        private IEnumerator BossSequence(RunRecord run)
        {
            if (run.master?.chapter != null) { ShowDeadlineResult(run); yield break; }
            Clear();
            busy = true;
            world.SetTimeline(run.actions, GameSession.RunLength(run));
            world.ShowDeadline();
            View.Label(root, "Deadline", "截止日到了", 53, Palette.Text,
                TextAnchor.MiddleCenter, 0.08f, 0.86f, 0.92f, 0.94f);
            View.Label(root, "Whole timeline", "你过去的 " + GameSession.RunLength(run) + " 天，正一起回答。", 30, Palette.Muted,
                TextAnchor.MiddleCenter, 0.08f, 0.78f, 0.92f, 0.85f);
            bool[] gates = { run.boss.ability, run.boss.state, run.boss.support };
            string[] names = { "能力", "状态", "支援" };
            DrawDeadlineConstellation(run);
            List<int>[] history = { run.boss.abilityDays, run.boss.stateDays, run.boss.supportDays };
            for (int i = 0; i < 3; i++)
            {
                yield return IlluminateHistory(history[i], i, GameSession.RunLength(run));
                world.OpenGate(i, gates[i]);
                world.Tick(i);
                View.Label(root, "Gate opening", names[i] + (gates[i] ? "门 · 点亮" : "门 · 还差一点"),
                    38, gates[i] ? Palette.Mint : Palette.Coral, TextAnchor.MiddleCenter,
                    0.08f, 0.28f - i * 0.08f, 0.92f, 0.35f - i * 0.08f);
                if (gates[i]) Haptic();
                yield return new WaitForSeconds(0.5f);
            }
            ShowDeadlineResult(run);
        }

        private void ShowDeadlineResult(RunRecord run)
        {
            if (archive.pendingFeedback != null && !archive.ghostOpen && TryMasterSpectacle(() => ShowDeadlineResult(run))) return;
            bool animateReward = archive.pendingFeedback != null && !archive.pendingFeedback.presented;
            if (archive.pendingFeedback != null) { archive.pendingFeedback.presented = true; Save(); }
            if (run.master?.chapter != null) { RenderChapterFinale(run); return; }
            Clear();
            world.SetTimeline(run.actions, GameSession.RunLength(run));
            world.ShowDeadline();
            bool[] gates = { run.boss.ability, run.boss.state, run.boss.support };
            for (int i = 0; i < 3; i++) world.OpenGate(i, gates[i], false);
            View.Label(root, "Deadline verdict", "点亮 " + run.boss.passed + " / 3 道门", 48, Palette.Text,
                TextAnchor.MiddleCenter, 0.05f, 0.86f, 0.95f, 0.94f);
            View.Label(root, "Wallet", "星尘 " + archive.wallet.stardust, 28, Palette.Gold,
                TextAnchor.MiddleRight, 0.61f, 0.95f, 0.94f, 0.985f);
            string reflection = FutureProject.Reflection(run.actions);
            if (reflection.Length > 0)
                View.Label(root, "Project reflection", reflection, 30, Paper, TextAnchor.MiddleCenter,
                    0.05f, 0.766f, 0.95f, 0.855f);
            RectTransform panel = View.Panel(root, "Deadline summary", Palette.Panel,
                0.045f, 0.045f, 0.955f, 0.57f, 38).rectTransform;
            panel.gameObject.AddComponent<PanelEntrance>();
            string[] names = { "能力", "状态", "支援" };
            string[] notes = {
                "能力 " + run.finalAbility + "/6" + (run.catalogVersion >= 2 ? " · 成长回声 " + run.boss.growthEchoes + "/" + (GameSession.RunLength(run) == 30 ? 3 : 2) : ""),
                "精力 " + run.finalEnergy + "、心情 " + run.finalMood + " · 各需 4" +
                    (run.catalogVersion >= 2 ? " · 恢复 " + run.boss.recoveries + "/" + (GameSession.RunLength(run) == 30 ? 3 : 2) : ""),
                "关系 " + run.finalRelation + "/6 · 金钱 " + run.finalMoney + "/2 · 支援 " + run.boss.supports + "/" + (GameSession.RunLength(run) == 30 ? 3 : 2)
            };
            List<int>[] evidence = { run.boss.abilityDays, run.boss.stateDays, run.boss.supportDays };
            for (int i = 0; i < 3; i++)
            {
                float y = 0.72f - i * 0.155f;
                View.Label(panel, "Gate outcome", (gates[i] ? "已点亮 · " : "未点亮 · ") + names[i], 32,
                    gates[i] ? Palette.Mint : Palette.Coral, TextAnchor.MiddleLeft,
                    0.065f, y + 0.045f, 0.935f, y + 0.13f);
                View.Label(panel, "Gate evidence", notes[i] + "\n" + (GameSession.RunLength(run) == 30 ?
                    LongGateEvidence(run, i) : EvidenceSummary(evidence[i])), 24, Palette.Text,
                    TextAnchor.MiddleLeft, 0.065f, y - 0.005f, 0.935f, y + 0.068f);
            }
            int stars = archive.pendingFeedback == null ? 0 : archive.pendingFeedback.stardust;
            View.Label(panel, "Deadline reward", "+" + stars + " 星尘 · 时间线已收藏", 31, Palette.Gold,
                TextAnchor.MiddleLeft, 0.065f, 0.27f, 0.935f, 0.36f);
            View.Button(panel, "Inspect timeline", run.boss.passed < 3 ? "看看另一种可能" : "查看我的时间地图",
                () => { if (run.boss.passed < 3) ShowGhostResult(run); else ShowMap(false); },
                0.065f, 0.163f, 0.935f, 0.253f, Palette.Deep, Palette.Text, 28);
            View.Button(panel, "Try another timeline", "再试一条时间线", () =>
            {
                if (!busy) StartCoroutine(RestartSequence());
            }, 0.065f, 0.035f, 0.935f, 0.148f, Palette.Mint, Palette.Ink, 31);
            if (animateReward && stars > 0) { world.Reward(stars, run.boss.passed == 3); StarBurst(stars, new Vector2(0.5f, 0.21f)); }
            View.RefreshText(root);
            if (archive.ghostOpen && archive.ghostRun == run.number) ShowGhostResult(run);
        }

        private void ShowGhostResult(RunRecord run)
        { OpenGhostStory(run); }

        private IEnumerator RestartSequence()
        {
            busy = true;
            RunRecord finished = archive.runs.LastOrDefault(r => r.number == archive.pendingFeedback?.runNumber) ?? archive.runs.LastOrDefault();
            int length = session?.Deadline ?? GameSession.RunLength(finished);
            List<ActionRecord> oldActions = session != null ? new List<ActionRecord>(session.Actions) :
                new List<ActionRecord>(finished?.actions ?? new List<ActionRecord>());
            archive.pendingFeedback = null;
            archive.ghostOpen = false;
            Save();
            Clear();
            busy = true;
            world.ShowBoard();
            var remnants = new List<RectTransform>();
            foreach (ActionRecord action in oldActions)
            {
                float x = 0.10f + (action.day - 1) * (0.8f / Mathf.Max(1, oldActions.Count - 1));
                remnants.Add(View.Panel(root, "Collapsing day " + action.day, Palette.Mint,
                    x, 0.68f, x + 0.02f, 0.692f, 15).rectTransform);
            }
            View.Label(root, "Another horizon", "另一条时间线，正在形成", 38, Palette.Mint,
                TextAnchor.MiddleCenter, 0.07f, 0.49f, 0.93f, 0.57f);
            RectTransform seed = View.Panel(root, "New life seed", Palette.Gold, 0.47f, 0.42f, 0.53f, 0.46f, 30).rectTransform;
            for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                seed.localScale = Vector3.one * Mathf.Lerp(2.2f, 0.2f, t / 1.1f);
                seed.Rotate(0, 0, Time.unscaledDeltaTime * 130);
                for (int i = 0; i < remnants.Count; i++)
                {
                    float x = Mathf.Lerp(0.10f + (oldActions[i].day - 1) * (0.8f / Mathf.Max(1, oldActions.Count - 1)), 0.49f, Mathf.Clamp01(t / 0.9f));
                    float y = Mathf.Lerp(0.68f, 0.44f, Mathf.Clamp01(t / 0.9f));
                    remnants[i].anchorMin = new Vector2(x, y); remnants[i].anchorMax = new Vector2(x + 0.02f, y + 0.012f);
                    remnants[i].localScale = Vector3.one * (1 - Mathf.Clamp01(t / 1.1f));
                }
                yield return null;
            }
            requestedLifeLength = length;
            StartNewRun();
        }

        private static string EvidenceSummary(List<int> days)
        {
            if (days == null || days.Count == 0) return "没有对应的行动";
            string label = "";
            for (int i = 0; i < Mathf.Min(3, days.Count); i++)
                label += (i == 0 ? "" : " · ") + "D" + days[i];
            return days.Count > 3 ? label + " 等" : label;
        }


        private void ShowMap(bool duringRun)
        {
            if (busy) return;
            mapIndex = Mathf.Max(0, archive.runs.Count - 1);
            RenderMap(duringRun);
        }

        private void RenderMap(bool duringRun)
        {
            RenderDetailedMap(duringRun);
        }

        private void ShowRenameRun(RunRecord run)
        {
            RectTransform prompt = View.Rect(overlay, "Rename life", 0, 0, 1, 1);
            View.Fill(prompt, "Dim map", new Color(0.005f, 0.02f, 0.035f, 0.96f),
                0, 0, 1, 1, true);
            View.Label(prompt, "Question", "这段人生，你想怎样命名？", 37, Palette.Text,
                TextAnchor.MiddleCenter, 0.08f, 0.59f, 0.92f, 0.68f);
            RectTransform field = View.Rect(prompt, "Title field", 0.12f, 0.45f, 0.88f, 0.54f);
            Image background = field.gameObject.AddComponent<Image>();
            background.color = Palette.Panel;
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = background;
            input.textComponent = View.Label(field, "Edited title", "", 32, Palette.Text,
                TextAnchor.MiddleLeft, 0.05f, 0.06f, 0.95f, 0.94f);
            input.characterLimit = 28;
            input.lineType = InputField.LineType.SingleLine;
            input.text = run.title;
            View.Label(prompt, "Hint", "只改变档案里的名字，不改写已经发生的事。", 25,
                Palette.Muted, TextAnchor.MiddleCenter, 0.11f, 0.37f, 0.89f, 0.43f);
            View.Button(prompt, "Cancel", "取消", () => Destroy(prompt.gameObject),
                0.12f, 0.25f, 0.47f, 0.32f, Palette.Panel, Palette.Text);
            View.Button(prompt, "Save title", "保存", () =>
            {
                string title = input.text.Trim();
                if (title.Length == 0) return;
                run.title = title;
                Save();
                RenderMap(false);
            }, 0.53f, 0.25f, 0.88f, 0.32f, Palette.Mint, Palette.Ink);
            input.ActivateInputField();
        }

        private void ShowEchoArchive()
        {
            ShowCrossLifeEchoes();
        }

        private void ShowStation()
        {
            if (archive.runs.LastOrDefault()?.catalogVersion >= 10) { ShowFutureGallery(); return; }
            Clear(true);
            world.ShowStation(2, archive.runs.Count >= 3);
            View.Label(root, "Station title", "F U T U R E   S T A T I O N", 35, Palette.Mint,
                TextAnchor.MiddleCenter, 0.06f, 0.83f, 0.94f, 0.91f);
            string voice = archive.runs.Count > 0 && archive.runs[archive.runs.Count - 1].boss.passed == 3 ?
                "「你最近留下了很多光。」" : "「你终于来了。」";
            View.Label(root, "Voice", voice, 42, Palette.Text, TextAnchor.MiddleCenter,
                0.1f, 0.22f, 0.9f, 0.32f);
            if (!string.IsNullOrEmpty(archive.preferredIntent))
                View.Label(root, "Concern", "你说过，更想保护：" + archive.ConcernName,
                    29, Palette.Mint, TextAnchor.MiddleCenter, 0.12f, 0.15f, 0.88f, 0.21f);
            View.Button(root, "Home", "回到地平线", ShowHome, 0.19f, 0.065f, 0.81f, 0.13f,
                Palette.Mint, Palette.Ink);
        }
    }
}
