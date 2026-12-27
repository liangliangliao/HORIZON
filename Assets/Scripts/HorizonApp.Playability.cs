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
        private ArchiveData practiceParent;
        private GameSession practiceParentSession;
        private bool IsPractice { get { return practiceParent != null; } }

        private void StartPractice()
        {
            if (busy || IsPractice) return;
            PersistLiveLife();
            practiceParent = archive; practiceParentSession = session;
            archive = new ArchiveData { nextRareRun = 99,
                me = JsonUtility.FromJson<PlayerBehavioralModel>(JsonUtility.ToJson(practiceParent.me)),
                preferences = JsonUtility.FromJson<PlayerPreferences>(JsonUtility.ToJson(practiceParent.preferences)),
                ai = JsonUtility.FromJson<AISettings>(JsonUtility.ToJson(practiceParent.ai)) };
            archive.Repair(); archive.playGuide.completed = true;
            requestedMasterMode = RunMode.Quick; requestedLifeLength = 12; StartNewRun();
        }
        private void ExitPractice()
        {
            if (!IsPractice) return;
            if (parallelPlaying) { SaveParallelSession(); parallelPlaying = false; }
            StopAllCoroutines(); CancelAIRequest();
            archive = practiceParent; session = practiceParentSession; practiceParent = null; practiceParentSession = null;
            Clear(); ApplyPreferences(); world.SetTheme(archive.wallet.theme);
            if (archive.active != null || archive.pendingFeedback != null) ContinueRun(); else ShowHome();
        }
        private void AddPracticeEntry(Transform parent)
        {
            if (IsPractice)
                View.Button(parent, "Exit practice", "练习中 · 返回原人生", ExitPractice,
                    0.075f, 0.328f, 0.925f, 0.395f, Palette.Panel, Palette.Gold, 30);
            else
                View.Button(parent, "Practice life", "自由练习 · 保留当前人生", StartPractice, 0.12f, 0.328f, 0.88f, 0.395f, Palette.Panel, Palette.Text, 31);
        }

        private void ShowPlayOptions()
        {
            MasterPage("Play help", "从设想到行动");
            View.Label(overlay, "Playable rules", "按住方向抬手，松开把光投向远方。\n点开行动看代价。按住金色按钮蓄势，松手迈步，移开取消。也可以直接轻点。\n你可以走向未来的自己，也能改走另一条路。\n长按远方凝视，点时间地图回看走过的路。", 38,
                Palette.Text, TextAnchor.MiddleLeft, 0.075f, 0.45f, 0.925f, 0.84f);
            View.Button(overlay, "Read guide", "看看操作与目标说明", ShowPlayGuide, 0.075f, 0.32f, 0.925f, 0.405f, Palette.Panel, Palette.Text, 32);
            View.Button(overlay, "Practice life", IsPractice ? "返回原人生" : "自由练习 · 原人生会保留", IsPractice ? (Action)ExitPractice : StartPractice,
                0.075f, 0.2f, 0.925f, 0.285f, Palette.Panel, Palette.Gold, 32);
            View.RefreshText(overlay);
        }

        private void ShowImaginationComparison()
        {
            var comparison = archive.imaginationComparisons.LastOrDefault();
            MasterPage("Imagination comparison", "预演与实际 · 从哪里分开", ShowMasterHub);
            if (comparison == null)
            {
                View.Label(overlay, "No comparison", "点开一项成长行动，完成一次预演。\n选择之后，这里会出现对应的实际路径。", 36, Palette.Text,
                    TextAnchor.MiddleCenter, 0.08f, 0.4f, 0.92f, 0.75f); return;
            }
            View.Label(overlay, "Comparison goal", comparison.goal + " · 第 " + comparison.run + " 条人生", 34, Palette.Gold,
                TextAnchor.MiddleLeft, 0.075f, 0.775f, 0.925f, 0.85f);
            string recovery = ImaginationCalibration.RecoveryName(comparison.expectedRecovery);
            string[] imagined = { "D" + comparison.plannedDay + " · " + CardCatalog.FindById(comparison.expectedCardId)?.Name, "遇到一次困难", recovery };
            string[] actual = { comparison.actionObserved ? "D" + comparison.actualDay + " · " + CardCatalog.FindById(comparison.actualCardId)?.Name : "行动尚未发生",
                comparison.failureDay > 0 ? "D" + comparison.failureDay + " · 确实受挫" : "尚未遇到对应困难",
                comparison.recoveryObserved ? "D" + comparison.recoveryDay + " · " + comparison.actualRecovery : "恢复路径仍待观察" };
            View.Label(overlay, "Imagined timeline heading", "想象中的路径", 28, Palette.Muted,
                TextAnchor.MiddleLeft, 0.105f, 0.71f, 0.48f, 0.775f);
            View.Label(overlay, "Actual timeline heading", "实际游戏行动", 28, Palette.Muted,
                TextAnchor.MiddleLeft, 0.535f, 0.71f, 0.895f, 0.775f);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.57f - i * 0.115f;
                View.Panel(overlay, "Comparison row " + i, Palette.Panel, 0.075f, y, 0.925f, y + 0.102f, 21);
                View.Label(overlay, "Imagined step " + i, imagined[i], 29, Palette.Gold, TextAnchor.MiddleLeft, 0.105f, y, 0.48f, y + 0.102f);
                View.Label(overlay, "Actual step " + i, actual[i], 29, Palette.Mint, TextAnchor.MiddleLeft, 0.535f, y, 0.895f, y + 0.102f);
            }
            Text divergence = View.Label(overlay, "Divergence evidence", comparison.difference, 34, Palette.Text, TextAnchor.UpperLeft, 0.075f, 0.195f, 0.925f, 0.34f);
            divergence.resizeTextForBestFit = false;
            View.Label(overlay, "Calibration scope", comparison.realityObserved ? "现实路径 · " + comparison.realityAction + "\n" + comparison.realityAt : "对照保留为近期经验；现实行动需在现实桥梁亲自确认。", 25, Palette.Muted,
                TextAnchor.MiddleLeft, 0.075f, 0.115f, 0.925f, 0.185f);
            View.RefreshText(overlay);
        }
    }
}
