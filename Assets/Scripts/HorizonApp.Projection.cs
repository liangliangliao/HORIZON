using System;
using System.Linq;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private static readonly Color Night = new Color32(9, 18, 36, 255);
        private static readonly Color Paper = new Color32(255, 246, 226, 255);
        private static readonly Color Amber = new Color32(255, 211, 143, 255);
        private static readonly Color Mist = new Color32(175, 192, 218, 255);
        private static readonly Color Rule = new Color32(171, 195, 228, 42);
        private static readonly Color Lilac = new Color32(194, 179, 255, 255);
        private static readonly Color Peach = new Color32(255, 166, 135, 255);
        private static readonly Color Slate = new Color32(22, 36, 58, 255);

        private static void Icon(Transform parent, Mark shape, Color tint, float x, float y, float w, float h)
        {
            var icon = View.Rect(parent, shape.ToString(), x - w / 2, y - h / 2, x + w / 2, y + h / 2)
                .gameObject.AddComponent<HorizonMark>();
            icon.Shape = shape;
            icon.color = tint;
            icon.raycastTarget = false;
        }

        private static Button Hit(Transform parent, string name, Action click, float x0, float y0, float x1, float y1)
        {
            Image hit = View.Fill(parent, name, Color.clear, x0, y0, x1, y1, true);
            Button button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.onClick.AddListener(() => { if (button != null && button.isActiveAndEnabled && button.interactable) click(); });
            return button;
        }

        private JourneyGraphic journey;
        private GameObject reviseAimButton;

        private void FitValley()
        {
            // Extend the decorative sky under top and side insets. The
            // character and the labels remain inside the safe content area.
            var a=root.anchorMin;
            var span=root.anchorMax-a;
            valley.anchorMin=new Vector2(-a.x/span.x,.45f);
            valley.anchorMax=new Vector2((1-a.x)/span.x,(1-a.y)/span.y);
            valley.GetComponent<ValleyGraphic>().SafeFraction=.55f/(valley.anchorMax.y-.45f);
            valley.GetComponent<ValleyGraphic>().SetVerticesDirty();
        }

        private void DrawValley(Transform parent)
        {
            View.Fill(parent, "Night", Night, -1, -1, 2, 2);
            var sky = View.Rect(parent, "Beyond the valley", 0, 0.45f, 1, 1).gameObject.AddComponent<ValleyGraphic>();
            valley=sky.rectTransform; FitValley();
            sky.Landscape = Resources.Load<Texture2D>("FutureValley");
            sky.color = archive.wallet.theme == 1 ? new Color(1, 0.87f, 0.72f) :
                archive.wallet.theme == 2 ? new Color(0.86f, 0.83f, 1) : Color.white;
            sky.raycastTarget = false;
            sky.SetAllDirty();
            journey = View.Rect(parent, "Traveller", 0, 0.45f, 1, 1).gameObject.AddComponent<JourneyGraphic>();
            journey.Place(session?.Aim ?? FutureAim.Unset);
        }

        private static void SkyTitle(Transform parent, string caption, string title)
        {
            View.Label(parent, "Projection stage", caption, 32, Amber, TextAnchor.MiddleCenter, 0.29f, 0.873f, 0.71f, 0.913f);
            View.Fill(parent, "Starlight", new Color(1, 0.83f, 0.56f, 0.6f), 0.24f, 0.893f, 0.336f, 0.894f);
            View.Fill(parent, "Starlight", new Color(1, 0.83f, 0.56f, 0.6f), 0.664f, 0.893f, 0.76f, 0.894f);
            Icon(parent, Mark.Star, Amber, 0.34f, 0.8935f, 0.024f, 0.02f);
            Icon(parent, Mark.Star, Amber, 0.66f, 0.8935f, 0.024f, 0.02f);
            View.Label(parent, "Projection title", title, 65, Paper, TextAnchor.MiddleCenter, 0.042f, 0.813f, 0.958f, 0.875f);
        }

        private void BuildProjectBoard()
        {
            choiceVisibleSince = Time.unscaledTime;
            bool locked = session.InExecutionMode;
            bool choosing = !locked && session.Aim == FutureAim.Unset;
            DrawValley(root);
            DrawDayHeader();
            SkyTitle(root, choosing ? "投 射 未 来" : "我 的 投 射", choosing ? "你想走向怎样的未来？" :
                locked && session.Aim == FutureAim.Unset ? "接着做完这项决定" : FutureProject.Title(session.Aim));
            if (!choosing && !locked)
            {
                var edit = Hit(root, "Revise aim", ReviseAim, 0.31f, 0.757f, 0.69f, 0.815f).transform;
                reviseAimButton = edit.gameObject;
                Icon(edit, Mark.Pen, Amber, 0.28f, 0.5f, 0.115f, 0.45f);
                View.Label(edit, "Revise label", "改写方向", 32, Amber, TextAnchor.MiddleCenter, 0.36f, 0, 0.82f, 1);
            }
            else View.Label(root, "Projection hint", locked ? "想换一条路，仍可解锁决定" : archive.preferences.reducedMotion ? "先想象一个方向，随时可以改写" : "轻点选方向，或按住抬手、松开投射", 33, Mist,
                TextAnchor.MiddleCenter, 0.05f, 0.769f, 0.95f, 0.814f);

            var hold = View.Fill(root, "Hold future", Color.clear, 0, 0.53f, 1, 0.754f, true);
            hold.gameObject.AddComponent<FutureHold>().Activated = ShowFocus;
            DrawDayLine();
            bool four = !choosing && !locked && session.FollowUp != null;
            float divider = four ? 0.433f : 0.408f;
            DrawResourceOrbits(divider);
            View.Fill(root, "Horizon divider", Rule, 0.06f, divider, 0.94f, divider + 0.001f);
            if (choosing) DrawAimRows(root);
            else if (locked) DrawDecision();
            else DrawActionRows(four);
            DrawBoardMenu(four);
            if (session.UsesMasterRules)
            {
                bool active = session.Day <= session.Master.overdriveUntilDay;
                world.SetInsightState(session.Master.overdriveEnergy, active);
                if (session.RunNumber > 1 && session.Master.overdriveEnergy > 0)
                    View.Fill(root, "Overdrive energy", active ? Amber : Palette.Mint, 0.06f, divider,
                        0.06f + 0.88f * session.Master.overdriveEnergy / 100f, divider + 0.002f);
            }
        }

        private void DrawDayHeader()
        {
            Icon(root, Mark.Dawn, Amber, 0.09f, 0.953f, 0.07f, 0.052f);
            View.Label(root, "Day", "第 " + session.Day + " 天  <color=#AABAD4>/ " + session.Deadline + "</color>",
                40, Paper, TextAnchor.MiddleLeft, 0.145f, 0.921f, 0.52f, 0.985f);
            if (IsPractice)
                View.Button(root, "Exit practice", "退出练习", ExitPractice, 0.47f, 0.925f, 0.69f, 0.98f, Slate, Amber, 28);
            var wallet = Hit(root, "Stardust wallet", ShowThemes, IsPractice ? 0.69f : 0.56f, 0.918f, 0.853f, 0.989f);
            Icon(wallet.transform, Mark.Star, Amber, 0.19f, 0.5f, IsPractice ? 0.25f : 0.18f, 0.45f);
            View.Label(wallet.transform, "Balance", archive.wallet.stardust.ToString(), 37, Amber,
                TextAnchor.MiddleLeft, 0.34f, 0, 0.97f, 1);
            var settings = Hit(root, "Settings", ShowSettings, 0.854f, 0.918f, 0.99f, 0.989f);
            Icon(settings.transform, Mark.Sliders, Paper, 0.5f, 0.5f, 0.5f, 0.61f);
        }

        private void DrawDayLine()
        {
            var line = Hit(root, "Goal", ShowGoal, 0.06f, 0.486f, 0.94f, 0.548f).transform;
            int start = Mathf.Clamp(session.Day - 5, 1, session.Deadline - 11);
            var scheduled = PlayGuide.Scheduled(session);
            View.Fill(line, "Remaining days", new Color(0.78f, 0.82f, 0.94f, 0.48f), 0.02f, 0.765f, 0.98f, 0.781f);
            float today = 0.02f + 0.96f * (session.Day - start) / 11;
            if (today > 0.02f) View.Fill(line, "Lived days", Amber, 0.02f, 0.765f, today, 0.781f);
            for (int i = 0; i < 12; i++)
            {
                float x = 0.02f + 0.96f * i / 11;
                int day = start + i;
                bool current = day == session.Day;
                bool due = scheduled.Any(e => e.dueDay == day);
                Color shade = current || day < session.Day ? Amber : due ? Palette.Mint : Mist;
                float width = current ? 0.053f : due ? 0.035f : 0.019f;
                Icon(line, Mark.Star, shade, x, 0.773f, width, 0.46f);
            }
            string goal = session.Master?.chapter?.Goal ?? "第 " + session.Deadline + " 天展示  ·  准备 " + ProductExperience.ReadyGates(session) + "/3";
            View.Label(line, "Goal progress", goal, 31, Paper, TextAnchor.MiddleLeft, 0, 0.015f, 0.63f, 0.54f);
            string gaze = session.Day <= (session.Master?.overdriveUntilDay ?? 0) ? "洞察增强中" :
                session.FocusUses > 0 ? "今天已凝视" : "长按远方凝视";
            View.Label(line, "Vision", gaze, 28, Mist, TextAnchor.MiddleRight, 0.65f, 0.015f, 1, 0.54f);
        }

        private void ReviseAim()
        {
            if (busy || overlay != null || session.InExecutionMode) return;
            overlay = View.Rect(root, "Revise direction", 0, 0, 1, 1);
            View.Fill(overlay, "Shield", Color.clear, 0, 0, 1, 1, true);
            View.Fill(overlay, "Choices", Night, 0, 0, 1, session.FollowUp == null ? 0.41f : 0.433f);
            DrawAimRows(overlay);
            View.Button(overlay, "Cancel", "保留原来的方向", CloseMasterPage, 0.06f, 0.022f, 0.94f, 0.087f, Slate, Paper, 33);
        }

        private void DrawAimRows(RectTransform parent)
        {
            View.Label(parent, "Direction prompt", session.Aim == FutureAim.Unset ? "我想…" : "现在，我想…",
                46, Paper, TextAnchor.MiddleLeft, 0.065f, 0.346f, 0.65f, 0.407f);
            Text hint = View.Label(parent, "Projection cost", "设想不消耗时间", 30, Mist, TextAnchor.MiddleRight, 0.52f, 0.346f, 0.935f, 0.407f);
            for (int i = 0; i < 3; i++)
            {
                FutureAim aim = (FutureAim)(i + 1);
                Mark icon = aim == FutureAim.Create ? Mark.Feather : aim == FutureAim.Connect ? Mark.Together : Mark.Moon;
                Color accent = aim == FutureAim.Create ? Amber : aim == FutureAim.Connect ? Palette.Mint : Lilac;
                Button row = DrawRow(parent, "Aim " + aim, i, 3, icon, accent, FutureProject.Title(aim).Substring(2),
                    FutureProject.Invitation(aim), session.Aim == aim ? "当前" : "", () =>
                    {
                        if (busy || (overlay != null && overlay != parent) || !session.TrySetAim(aim)) return;
                        float start = journey.ResumeTime(JourneyBeat.Cast, aim);
                        PersistMasterAction();
                        BuildBoard();
                        if (journey != null) journey.Play(JourneyBeat.Cast, aim, start);
                    });
                BindPress(row, JourneyBeat.Cast, aim, hint);
            }
        }

        private void DrawActionRows(bool four)
        {
            float lower = four ? 0.383f : 0.347f, upper = four ? 0.432f : 0.407f;
            View.Label(root, "Today's direction", "今天的行动", 43, Paper, TextAnchor.MiddleLeft, 0.065f, lower, 0.45f, upper);
            string context = session.ChapterNextStep ?? (session.SocialUnavailableToday ? "今天的邀约取消了" :
                session.Master?.awaitingComeback == true ? "受挫后，还可以重新开始" : session.Situation);
            var actions = session.Hand.OrderByDescending(c => FutureProject.Find(c.Id) != null)
                .ThenByDescending(c => FutureProject.Opens(session.Aim, c) != null).ThenBy(c => c.Kind == CardKind.Temptation).ToArray();
            if (string.IsNullOrEmpty(context))
                context = session.Day == session.Deadline ? "最后一天" :
                    !four && session.Aim == FutureAim.Connect && !actions.Any(c => c.GivesSupport) ? "今天没有合适的邀约" :
                    "今天只能做一件事";
            View.Label(root, "Daily direction", context, 30, Mist, TextAnchor.MiddleRight, 0.445f, lower, 0.935f, upper);
            for (int i = 0; i < actions.Length; i++)
            {
                CardSpec card = actions[i];
                bool available = session.CanPlay(card), rehearse = session.CanPrepareImagination(card);
                bool special = FutureProject.Find(card.Id) != null;
                bool opens = session.Day < session.Deadline && FutureProject.Opens(session.Aim, card) != null;
                Mark icon = card.GivesSupport ? Mark.Together : card.Kind == CardKind.Growth ? Mark.Feather :
                    card.Kind == CardKind.Recovery ? Mark.Moon : Mark.Fire;
                Color tint = icon == Mark.Together ? Palette.Mint : icon == Mark.Moon ? Lilac : icon == Mark.Feather ? Amber : Peach;
                string status = special ? "仅限今天" : opens ? "延续方向" :
                    card.Delay == 0 ? "当下" : session.Day + card.Delay > session.Deadline ? "局后" : "第 " + (session.Day + card.Delay) + " 天";
                string note = rehearse ? "先预演失败与恢复" : available ? PlayExperience.NowLabel(session.ImmediateEffect(card)) :
                    PlayExperience.BlockReason(session, card);
                DrawRow(root, "Action " + card.Id, i, actions.Length, icon, tint, card.Name,
                    note, status, () => InspectAction(card));
            }
        }

        private void BindPress(Button button, JourneyBeat beat, FutureAim aim, Text hint)
        {
            var press = button.gameObject.AddComponent<JourneyPress>();
            press.Scene = journey;
            press.Beat = beat;
            press.Aim = aim;
            press.Hint = hint;
        }

        private static Button DrawRow(RectTransform parent, string name, int index, int count, Mark icon, Color tint,
            string title, string description, string tag, Action click)
        {
            float height = count == 4 ? 0.076f : 0.085f;
            float top = (count == 4 ? 0.383f : 0.347f) - index * height;
            Button button = Hit(parent, name, click, 0.05f, top - height, 0.95f, top);
            var row = button.transform;
            if (index > 0) View.Fill(row, "Divider", Rule, 0.158f, 0.992f, 0.98f, 1);
            var glow = View.Rect(row, "Glow", -0.016f, 0.035f, 0.158f, 0.965f).gameObject.AddComponent<SoftGlowGraphic>();
            glow.raycastTarget = false;
            glow.color = new Color(tint.r, tint.g, tint.b, 0.15f);
            Icon(row, icon, tint, 0.069f, 0.50f, 0.104f, 0.68f);
            View.Label(row, "Name", title, 43, Paper, TextAnchor.MiddleLeft, 0.165f, 0.452f, 0.715f, 0.927f);
            View.Label(row, "Detail", description, 30, Mist, TextAnchor.MiddleLeft, 0.165f, 0.065f, 0.929f, 0.46f);
            if (!string.IsNullOrEmpty(tag))
                View.Label(row, "When", tag, 28, tint, TextAnchor.MiddleRight, 0.71f, 0.46f, 0.918f, 0.905f);
            Icon(row, Mark.Arrow, Mist, 0.966f, 0.50f, 0.046f, 0.43f);
            return button;
        }

        private string ActionVerb(CardSpec card)
        {
            switch (card.Id)
            {
                case "mentor":
                    if (session.Aim == FutureAim.Create) return "给前辈看初稿";
                    if (session.Aim == FutureAim.Connect) return "问问能帮什么忙";
                    break;
                case "swapdraft": return "交换初稿";
                case "coverwork": return "答应替班";
                case "quietmorning": return "推掉这份零工";
            }
            return "现在就做";
        }

        private void InspectAction(CardSpec card)
        {
            if (busy || overlay != null || session.HasChosen || session.InExecutionMode ||
                session.Aim == FutureAim.Unset || !session.Hand.Any(c => c.Id == card.Id)) return;
            bool available = session.CanPlay(card), rehearsal = session.CanPrepareImagination(card);
            bool prepare = CanPrepareMaster && available && (session.RunNumber > 1 || session.Day >= 3);
            bool imagine = prepare;
            var page = overlay = View.Rect(root, "Consider action", 0, 0, 1, 1);
            View.Fill(page, "Shield", Color.clear, 0, 0, 1, 1, true);
            bool Open() => !busy && page != null && page.gameObject.activeInHierarchy && overlay == page;
            View.Fill(page, "Choice sheet", Night, 0, 0, 1, 0.488f);
            View.Label(page, "Name", card.Name, 55, Paper, TextAnchor.MiddleLeft, 0.068f, 0.397f, 0.64f, 0.48f);
            View.Label(page, "Action type", PlayGuide.Family(card), 28, Amber, TextAnchor.MiddleRight, 0.655f, 0.397f, 0.93f, 0.48f);
            View.Fill(page, "Divider", Rule, 0.065f, 0.397f, 0.935f, 0.398f);
            string now = PlayExperience.NowLabel(session.ImmediateEffect(card));
            View.Label(page, "Today", "此刻", 32, Mist, TextAnchor.MiddleLeft, 0.07f, 0.334f, 0.27f, 0.39f);
            View.Label(page, "Cost", now, 34, Paper, TextAnchor.MiddleLeft, 0.28f, 0.334f, 0.93f, 0.39f);
            int due = session.Day + card.Delay;
            string later = card.Delay == 0 ? "当下生效，没有延迟回声" : due > session.Deadline ?
                "已过截止日，本局无法兑现" : card.EchoName;
            View.Label(page, "When", card.Delay == 0 ? "之后" : "第 " + due + " 天", 32, Mist,
                TextAnchor.MiddleLeft, 0.07f, 0.275f, 0.27f, 0.334f);
            View.Label(page, "Later", later, 33, Palette.Mint, TextAnchor.MiddleLeft, 0.28f, 0.275f, 0.93f, 0.334f);
            string meaning = available ? FutureProject.Trace(session.Aim, card, session.Day == session.Deadline) :
                PlayExperience.BlockReason(session, card);
            CardSpec opening = session.FollowUp;
            if (available && opening != null)
            {
                ActionRecord origin = session.Actions.FindLast(a => a.day == session.Day - 1);
                meaning += opening == card ? "\n这次机会来自昨天的「" + origin.cardName + "」。" :
                    "\n这样一来，「" + opening.Name + "」的机会就过去了。";
            }
            View.Label(page, "What this means", meaning, 33, available ? Amber : Peach,
                TextAnchor.MiddleLeft, 0.07f, prepare ? 0.185f : 0.132f, 0.93f, 0.269f);

            if (prepare)
            {
                View.Button(page, "Lock decision", "锁定并准备", () =>
                {
                    if (!Open() || !session.CanPlay(card)) return;
                    session.LockDecision(card.Id);
                    executionFromBoard = true;
                    PersistMasterAction();
                    BuildBoard();
                    ShowExecution();
                }, 0.065f, 0.112f, imagine ? 0.488f : 0.935f, 0.175f, Slate, Paper, 32);
                if (imagine)
                    View.Button(page, "Imagine this choice", "预演失败与恢复", () => { if (Open()) PrepareCardImagination(card); },
                        0.51f, 0.112f, 0.935f, 0.175f, Slate, Palette.Mint, 31);
            }
            View.Button(page, "Cancel", "再想想", CloseMasterPage,
                0.065f, 0.024f, 0.37f, 0.099f, Slate, Paper, 35);
            Button act = View.Button(page, "Act now", rehearsal ? "先完成预演" : available ? ActionVerb(card) : "暂时做不到", () =>
            {
                if (!Open()) return;
                if (rehearsal) PrepareCardImagination(card);
                else CommitAction(card.Id);
            }, 0.393f, 0.024f, 0.935f, 0.099f, Amber, Night, 37);
            act.interactable = available || rehearsal;
            if (available && !rehearsal)
            {
                BindPress(act, JourneyScene.ForAction(session.Aim, card), session.Aim, act.GetComponentInChildren<Text>());
                if (reviseAimButton != null && !archive.preferences.reducedMotion)
                {
                    reviseAimButton.SetActive(false);
                    View.Label(page, "Step hint", "轻点金色按钮，或按住蓄势、松开迈步", 31, Amber,
                        TextAnchor.MiddleCenter, 0.05f, 0.769f, 0.95f, 0.814f);
                }
            }
        }

        private void DrawDecision()
        {
            CardSpec card = CardCatalog.FindById(session.Master.decision.cardId);
            View.Label(root, "Locked", "我决定今天就做", 36, Mist, TextAnchor.MiddleCenter, 0.08f, 0.318f, 0.92f, 0.39f);
            View.Label(root, "Decision name", card.Name, 55, Paper, TextAnchor.MiddleCenter, 0.07f, 0.236f, 0.93f, 0.32f);
            View.Button(root, "Resume execution", "继续执行", () => { executionFromBoard = true; ShowExecution(); },
                0.09f, 0.131f, 0.91f, 0.21f, Amber, Night, 38);
        }

        private void DrawBoardMenu(bool four)
        {
            float h = four ? 0.079f : 0.091f;
            View.Fill(root, "Menu line", Rule, 0.05f, h - 0.001f, 0.95f, h);
            bool hub = session.UsesMasterRules;
            int count = (hub ? 4 : 3) + (IsPractice ? 0 : 1);
            void Menu(int i, string id, string title, Mark shape, Action go)
            {
                var entry = Hit(root, id, go, (float)i / count, 0, (i + 1f) / count, h).transform;
                Icon(entry, shape, Mist, 0.5f, 0.68f, 0.26f, 0.378f);
                View.Label(entry, "Title", title, 30, Mist, TextAnchor.MiddleCenter, 0, 0.09f, 1, 0.455f);
            }
            Menu(0, "Future plans", "回声 " + PlayGuide.Scheduled(session).Count, Mark.Echo, () => { schedulePage = 0; ShowFutureSchedule(); });
            Menu(1, "Map", "时间地图", Mark.Map, () => ShowMap(true));
            if (hub) Menu(2, "Master hub", "行动预演", Mark.Compass, ShowMasterHub);
            if (!IsPractice) Menu(count - 2, "Goals", "目标行动", Mark.Feather, ShowGoals);
            Menu(count - 1, "How to play", "帮助", Mark.Help, ShowPlayOptions);
        }
    }
}
