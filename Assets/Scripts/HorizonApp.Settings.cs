using System;
using System.IO;
using System.Linq;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private ArchiveStore saveStore;
        private bool backRequested, settingsVisible, userPaused;
        private ArchiveData importCandidate;
        private string importCode;
        private bool storageNoticeShown;

        private void ShowStorageNotice()
        {
            storageNoticeShown = true;
            overlay = View.Rect(root, "Storage recovery", 0, 0, 1, 1);
            View.Fill(overlay, "Storage recovery shade", new Color(0.01f, 0.026f, 0.045f, 0.98f), 0, 0, 1, 1, true);
            View.Label(overlay, "Recovery title", "你的人生记录", 43, Palette.Text, TextAnchor.MiddleCenter,
                0.075f, 0.63f, 0.925f, 0.72f);
            View.Label(overlay, "Recovery explanation", saveStore.Notice, 30, Palette.Muted, TextAnchor.MiddleCenter,
                0.09f, 0.40f, 0.91f, 0.60f);
            View.Button(overlay, "Close storage notice", "我知道了", () =>
                { Destroy(overlay.gameObject); overlay = null; }, 0.15f, 0.27f, 0.85f, 0.35f, Palette.Mint, Palette.Ink, 32);
        }

        private void ApplyPreferences()
        {
            VisualPreferences.ReducedMotion = archive.preferences.reducedMotion;
            Application.targetFrameRate = archive.preferences.batterySaver ? 30 : 60;
            if (world != null) world.ApplyPreferences(archive.preferences);
        }

        private void SetPaused(bool paused)
        {
            userPaused = paused;
            VisualPreferences.Paused = paused;
            if (world != null) world.SetPaused(paused);
        }

        private void Haptic()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (archive.preferences.haptics) Handheld.Vibrate();
#endif
        }

        private void PersistLiveLife()
        {
            if (session != null && session.CompletedRun == null && archive.active?.runNumber == session.RunNumber)
                archive.active = session.Snapshot();
            Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) { CancelAIRequest(); PersistLiveLife(); }
            if (world != null) world.SetPaused(paused || userPaused);
        }

        private void OnApplicationQuit() { CancelAIRequest(); movieKeys.Clear(); aiSecrets.Clear(); PersistLiveLife(); }
        private void OnDestroy() { StopStudioVideo(); CancelAIRequest(); movieKeys.Clear(); aiSecrets.Clear(); }

        private void HandleBack()
        {
            if (overlay == null && goalBack != null) { goalBack(); return; }
            if (busy) { backRequested = true; return; }
            if (overlay != null)
            {
                Button close = overlay.GetComponentsInChildren<Button>().Reverse().FirstOrDefault(b =>
                    b.interactable && (b.name.StartsWith("Close ") || b.name.StartsWith("Back ") ||
                    b.name == "Close" || b.name == "Cancel" || b.name == "Leave story" || b.name == "Master back"));
                if (close != null) { close.onClick.Invoke(); return; }
                Destroy(overlay.gameObject); overlay = null; world.Focus(false); return;
            }
            ShowSettings();
        }

        private void ShowSettings()
        {
            if (busy || overlay != null) return;
            settingsVisible = true; SetPaused(true); PersistLiveLife(); RenderSettings();
        }

        private RectTransform SettingsPanel(string title, string subtitle)
        {
            CancelAIRequest();
            if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); }
            overlay = View.Rect(root, "Product settings", 0, 0, 1, 1);
            View.Fill(overlay, "Settings shade", new Color(0.008f, 0.022f, 0.04f, 0.985f), -1, -1, 2, 2, true);
            View.Label(overlay, "Settings heading", title, 43, Palette.Text, TextAnchor.MiddleLeft,
                0.075f, 0.866f, 0.925f, 0.934f);
            View.Label(overlay, "Settings subtitle", subtitle, 25, Palette.Muted, TextAnchor.MiddleLeft,
                0.075f, 0.808f, 0.925f, 0.86f);
            return overlay;
        }

        private void RenderSettings()
        {
            SettingsPanel("设置", "只控制自动播放。关闭后照常记录，仍可从已完成的步骤回看。");
            PlayerPreferences p = archive.preferences;
            SettingRow(5, .746f, "即时开奖", "完成当下的行动后播放", !p.skipImmediate, () => p.skipImmediate = !p.skipImmediate);
            SettingRow(6, .672f, "回声开奖", "包含后续回声和最终回声", !p.skipEcho, () => p.skipEcho = !p.skipEcho);
            SettingRow(3, .598f, "减弱动效", "人物停步，跳过动画，保留结果", p.reducedMotion, () => p.reducedMotion = !p.reducedMotion);
            SettingRow(4, .524f, "省电画质", "限制为 30 帧，减少光影", p.batterySaver, () => p.batterySaver = !p.batterySaver);
            SettingRow(0, .436f, "声音", "行动、开奖与环境声音的总开关", p.sound, () => p.sound = !p.sound);
            SettingRow(1, .362f, "环境音乐", "在声音开启时播放", p.ambience, () => p.ambience = !p.ambience);
            SettingRow(2, .288f, "振动", "轻触蓄力与回声抵达时的触感", p.haptics, () => p.haptics = !p.haptics);
            View.Button(overlay, "Life backups", "备份与导入", RenderBackupTools,
                .075f,.204f,.486f,.268f,Slate,Paper,29);
            View.Button(overlay, "Online AI settings", "配置 AI", () => { aiSettingsReturnToFuture = false; ShowAISettings(); },
                .514f,.204f,.925f,.268f,Slate,Paper,29);
            View.Label(overlay, "Storage status", saveStore.Notice ?? "已暂停。进度和设置自动保存在本机。", 24,Mist,
                TextAnchor.MiddleLeft,.075f,.15f,.925f,.202f);
            View.Button(overlay, "Close settings", "返回", CloseSettings,
                .075f,.078f,.925f,.15f,Amber,Night,34);
            if (!IsPractice) View.Button(overlay, "Home from settings", "目标首页", () =>
                { CloseSettings(); ShowGoals(); }, .075f,.012f,.49f,.072f,Palette.Deep,Mist,26);
            View.Button(overlay, "Quit saved life", "保存并离开", () =>
                { PersistLiveLife(); Application.Quit(); }, IsPractice?.075f:.51f,.012f,.925f,.072f,Palette.Deep,Mist,26);
            View.RefreshText(overlay);
        }

        private void SettingRow(int index,float y,string title,string detail,bool value,Action toggle)
        {
            // One generous touch surface. State is legible without colour.
            var row=Hit(overlay,"Toggle "+index,()=>{
                toggle(); ApplyPreferences(); Save(); RenderSettings();
            },.075f,y,.925f,y+.067f).transform;
            View.Panel(row,"Surface",Slate,0,0,1,1,18);
            View.Label(row,"Option",title,32,Paper,TextAnchor.MiddleLeft,.038f,.41f,.76f,.98f);
            View.Label(row,"Effect",detail,24,Mist,TextAnchor.MiddleLeft,.038f,.024f,.76f,.48f);
            View.Panel(row,"State",value?Palette.Mint:Night,.782f,.18f,.966f,.82f,40);
            View.Label(row,"Value",value?"已开":"已关",27,value?Night:Mist,TextAnchor.MiddleCenter,.782f,.18f,.966f,.82f);
        }

        private void CloseSettings()
        {
            CancelAIRequest();
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = null; settingsVisible = false; SetPaused(false); ApplyPreferences();
        }

        private void RenderBackupTools()
        {
            SettingsPanel("把走过的人生留好", "含预演、提示词、任务号和记录，不含视频文件和密钥。请妥善保管。");
            View.Label(overlay, "Backup summary", "已收藏 " + archive.runs.Count + " 段人生\n" +
                (archive.active == null ? "此刻没有进行中的人生" : "正在第 " + archive.active.day + " 天") +
                " · 星尘 " + archive.wallet.stardust, 34, Palette.Mint, TextAnchor.MiddleLeft,
                0.075f, 0.665f, 0.925f, 0.78f);
            Text result = View.Label(overlay, "Backup result", "将备份文本保存在你的笔记中，之后可以粘贴回来。", 25,
                Palette.Muted, TextAnchor.MiddleLeft, 0.075f, 0.475f, 0.925f, 0.585f);
            View.Button(overlay, "Copy life backup", "复制完整人生备份", () =>
            {
                try { string code = ArchiveStore.Encode(archive); GUIUtility.systemCopyBuffer = code;
                    File.WriteAllText(Path.Combine(Application.persistentDataPath, "HORIZON-export.json"), code);
                    result.text = "人生备份已复制。粘贴到笔记并妥善保存。"; }
                catch (Exception) { result.text = "备份未能完成，请检查设备空间或再试一次。"; }
            }, 0.075f, 0.592f, 0.925f, 0.656f, Palette.Panel, Palette.Gold, 29);
            View.Button(overlay, "Paste life backup", "从剪贴板读取备份", () => PrepareImport(GUIUtility.systemCopyBuffer),
                0.075f, 0.38f, 0.925f, 0.445f, Palette.Panel, Palette.Text, 29);
            if (File.Exists(saveStore.Path + ".before-import")) View.Button(overlay, "Rollback imported life", "恢复导入前的本机记录",
                () => PrepareImport(File.ReadAllText(saveStore.Path + ".before-import")),
                0.075f, 0.29f, 0.925f, 0.355f, Palette.Panel, Palette.Muted, 25);
            View.Label(overlay, "Backup guidance", "导入前会显示内容供你确认。\n更新试玩包时，也请先留一份自己的备份。", 24, Palette.Muted,
                TextAnchor.MiddleLeft, 0.075f, 0.18f, 0.925f, 0.26f);
            View.Button(overlay, "Back to settings", "返回设置", RenderSettings,
                0.075f, 0.085f, 0.925f, 0.16f, Palette.Mint, Palette.Ink, 31);
        }

        private void PrepareImport(string code)
        {
            ArchiveData candidate; string error;
            if (!ArchiveStore.TryDecode(code, out candidate, out error))
            {
                Text status = overlay.GetComponentsInChildren<Text>().FirstOrDefault(t => t.name == "Backup result");
                if (status != null) status.text = error == "newer" ? "这份备份需要更新版本才能打开。" : "没有读到完整备份。请先复制完整文本。";
                return;
            }
            importCandidate = candidate; importCode = code;
            SettingsPanel("导入这份人生备份？", "导入后，本机记录会替换为下面这份内容。");
            View.Label(overlay, "Import contents", "已收藏 " + candidate.runs.Count + " 段人生\n星尘 " + candidate.wallet.stardust +
                "\n" + (candidate.active == null ? "没有进行中的人生" : "继续 RUN " + candidate.active.runNumber + " · 第 " + candidate.active.day + " 天"),
                38, Palette.Mint, TextAnchor.MiddleLeft, 0.075f, 0.53f, 0.925f, 0.76f);
            View.Label(overlay, "Import safety", "导入前的本机记录会单独保留，之后可以恢复。", 26, Palette.Muted,
                TextAnchor.MiddleLeft, 0.075f, 0.405f, 0.925f, 0.49f);
            View.Button(overlay, "Confirm life import", "导入并继续", ConfirmImport,
                0.075f, 0.235f, 0.925f, 0.315f, Palette.Mint, Palette.Ink, 32);
            View.Button(overlay, "Back to backups", "取消，保留本机记录", RenderBackupTools,
                0.075f, 0.13f, 0.925f, 0.203f, Palette.Panel, Palette.Text, 29);
        }

        private void ConfirmImport()
        {
            if (importCandidate == null) return;
            ArchiveData imported; string error;
            if (!saveStore.Import(importCode, out imported, out error))
            { View.Label(overlay, "Import error", "这次未导入完成，本机记录仍保留。", 26, Palette.Coral,
                TextAnchor.MiddleCenter, 0.075f, 0.34f, 0.925f, 0.405f); return; }
            importCandidate = null; importCode = null;
            archive = imported; session = null; CloseSettings(); world.SetTheme(archive.wallet.theme);
            if (archive.active != null || archive.pendingFeedback != null) ContinueRun(); else ShowHome();
        }
    }
}
