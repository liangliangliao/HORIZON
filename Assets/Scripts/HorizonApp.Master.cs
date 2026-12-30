using System;
using System.Linq;
using System.Collections;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private RunMode requestedMasterMode;
        private string imagineGoal = "参加一次面试";
        private int imagineDifficulty = 1;
        private int imagineFailures;
        private string imagineTargetCardId;
        private string imaginePersonalSituation = "";
        private bool executionFromBoard;
        private static readonly string[] ModeNames = { "12 DAYS", "30 DAYS", "LONG RUN", "PARALLEL LIVES", "IMAGINATION RUN", "EXPERIMENT RUN", "MIRROR RUN", "CHAOS RUN" };
        private static readonly string[] ModeDescriptions = { "十二天，看看今天的行为怎样回来。", "三十天，给更长的因果链留出空间。", "六十天，持续投资与阶段回望。", "从相同起点重演并比较两条人生。", "先预演失败与恢复，再进入行动。", "尝试 Trigger、知识与不同路线。", "主动重现最近停下来的个人节点。", "扩展行为家族，面对更多不确定性。" };

        private void BuildMasterHome()
        {
            View.Button(root, "Master hub", "行动预演与回顾", ShowMasterHub,
                0.12f, 0.532f, 0.88f, 0.58f, Palette.Panel, Palette.Mint, 28);
            View.Label(root, "Master version", "v" + MasterSpecification.Version + "  ·  SEE FARTHER. IMAGINE DEEPER.", 20,
                Palette.Muted, TextAnchor.MiddleCenter, 0.05f, 0.018f, 0.95f, 0.06f);
        }
        private void CloseMasterPage()
        {
            CancelAIRequest();
            if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); overlay = null; }
            if (reviseAimButton != null) reviseAimButton.SetActive(true);
        }
        private RectTransform MasterPage(string name, string title, Action back = null)
        {
            CloseMasterPage(); overlay = View.Rect(root, name, 0, 0, 1, 1);
            View.Fill(overlay, "Master shade", new Color(0.009f, 0.023f, 0.04f, 0.985f), -1, -1, 2, 2, true);
            View.Label(overlay, "Master title", title, 43, Palette.Mint, TextAnchor.MiddleLeft, 0.07f, 0.87f, 0.73f, 0.95f);
            View.Button(overlay, "Back master", "返回", back ?? CloseMasterPage, 0.765f, 0.882f, 0.93f, 0.939f, Palette.Panel, Palette.Text, 26);
            View.Button(overlay, "Master back", back==null?"回到推演":"返回上一步", back ?? CloseMasterPage, 0.18f, 0.035f, 0.82f, 0.095f, Palette.Panel, Palette.Text, 28);
            return overlay;
        }
        private void PersistMasterAction()
        { if (session != null && session.CompletedRun == null && archive.active?.runNumber == session.RunNumber) archive.active = session.Snapshot(); Save(); }
        private bool CanPrepareMaster { get { return session != null && session.UsesMasterRules && !session.HasChosen && !session.CanPredict && !session.HasPredictionReview && session.CompletedRun == null && archive.active?.runNumber == session.RunNumber; } }
        private void ShowMasterHub()
        {
            if (busy) return;
            executionFromBoard=false;
            MasterPage("Horizon me hub","行动预演");
            var last=archive.imaginationComparisons.LastOrDefault();
            bool active=CanPrepareMaster;
            string label=archive.imagination!=null?"继续上次预演":active?
                (session.InExecutionMode?"预演「"+CardCatalog.FindById(session.Master.decision.cardId).Name+"」":"选一件今天想做的事"):
                "预演一个困难";
            View.Label(overlay,"Purpose",active?"先试想一次受挫，选好应对办法。回到今天亲自决定，看看实际发生了什么。":
                "在这里练习遇到困难后怎么继续。回到人生推演，选定当天的行动就能对照结果。",
                32,Paper,TextAnchor.MiddleLeft,.073f,.735f,.927f,.85f);
            View.Button(overlay,"Master feature 0",label,ChooseRehearsal,.07f,.636f,.93f,.722f,Amber,Night,37);
            View.Label(overlay,"Last rehearsal",last==null?"预演不消耗天数，也不会替你做决定。":Brief(last.goal+"  ·  "+last.difference,52),
                28,Mist,TextAnchor.MiddleLeft,.074f,.534f,.926f,.628f).supportRichText=false;
            if(last!=null) View.Button(overlay,"Imagination comparisons","对照预演和实际选择",ShowImaginationComparison,.07f,.461f,.93f,.53f,Slate,Palette.Mint,30);
            else if(active) View.Button(overlay,"Master feature 1","准备今天的行动",ShowExecution,.07f,.461f,.93f,.53f,Slate,Palette.Mint,30);
            View.Label(overlay,"Review choices","从推演回到生活",28,Amber,TextAnchor.MiddleLeft,.072f,.384f,.926f,.448f);
            View.Button(overlay,"Master feature 4","查看选择的影响",ShowOrbit,.07f,.302f,.488f,.38f,Slate,Paper,29);
            View.Button(overlay,"Master feature 5","接一个现实任务",ShowReality,.512f,.302f,.93f,.38f,Slate,Paper,29);
            if(active && session.UsesExpedition)
                View.Button(overlay,"Choose life route","改变这次推演的方向",ShowLifeRoutes,.07f,.214f,.93f,.285f,Slate,Paper,29);
            View.Button(overlay,"Life AI film","AI 行动与视频预演",()=>LifeWorkshop(false),.07f,.123f,.574f,.194f,Slate,Amber,30);
            View.Button(overlay,"More tools","更多推演工具",ShowLifeTools,.593f,.123f,.93f,.194f,Palette.Deep,Mist,28);
        }

        private void ShowLifeTools()
        {
            MasterPage("Life tools","推演工具",ShowMasterHub);
            float y=.823f;
            void Row(string id,string label,Action open)
            {
                View.Button(overlay,id,label,open,.072f,y-.08f,.928f,y,Slate,Paper,30);
                y-=.101f;
            }
            if(CanPrepareMaster) Row("Master feature 1","给行动设置提示",ShowExecution);
            if(CanPrepareMaster) Row("Master feature 2","看看自己为什么犹豫",ShowCouncil);
            Row("Master feature 3","练习应对困难的方法",ShowForge);
            Row("Behavior trends","回顾最近的选择",ShowMe);
            Row("Master feature 7","切换玩法与平行比较",ShowModes);
            Row("AI future self dialogue","和未来的自己对话",ShowFutureSelfDialogue);
        }

        private void ChooseRehearsal()
        {
            if(archive.imagination!=null) { ShowImagineSetup();return; }
            archive.playGuide.imagineFromBoard=false;
            imagineTargetCardId=null;
            imaginePersonalSituation="";
            imagineDifficulty=1;
            imagineFailures=0;
            if(!CanPrepareMaster)
            {
                imagineGoal=Goals.Selected?.Next?.task.title??"参加一次面试";
                ShowImagineSetup();
                return;
            }
            if(session.InExecutionMode)
            {
                imagineTargetCardId=session.Master.decision.cardId;
                imagineGoal=CardCatalog.FindById(imagineTargetCardId).Name;
                ShowImagineSetup();
                return;
            }
            MasterPage("Pick rehearsal","想先试哪一步？",ShowMasterHub);
            View.Label(overlay,"Guidance","选定后可以预演一次挫折。今天真正做什么，仍由你决定。",31,Mist,TextAnchor.MiddleLeft,.073f,.703f,.92f,.84f);
            float y=.67f;
            foreach(var choice in session.Hand)
            {
                var card=choice;
                View.Button(overlay,"Rehearse "+card.Id,card.Name,()=>PrepareCardImagination(card),
                    .07f,y-.087f,.93f,y,Slate,Paper,34);
                y-=.105f;
            }
        }
        private void ShowExecution()
        {
            if (!CanPrepareMaster) { ShowMasterUnavailable("行动发动机", "回到正在进行的人生，先读完结果与预测，再准备下一步。"); return; }
            MasterPage("Action engine", session.InExecutionMode ? "决定已完成 · 开始执行" : "让下一步更容易开始", ReturnFromExecution);
            var e = session.Master.engine;
            if (session.InExecutionMode)
            {
                DecisionRecord decision = session.Master.decision;
                View.Label(overlay, "Chosen execution", "今天已选择「" + CardCatalog.FindById(decision.cardId).Name + "」", 34, Palette.Gold,
                    TextAnchor.MiddleLeft, 0.075f, 0.78f, 0.925f, 0.85f);
                for (int i = 0; i < decision.steps.Count; i++)
                {
                    float y = 0.685f - i * 0.055f;
                    string status = i < decision.step ? "完成" : i == decision.step ? "现在" : "稍后";
                    View.Label(overlay, "Execution step " + i, status + " · " + (i + 1) + ". " + decision.steps[i], 32,
                        i == decision.step ? Palette.Mint : i < decision.step ? Palette.Muted : Palette.Text,
                        TextAnchor.MiddleLeft, 0.09f, y, 0.91f, y + 0.052f);
                }
            }
            else View.Label(overlay, "Engine invitation", "已经想做，仍然没有开始？\n先想好要做什么，再锁定行动。\n之后只处理执行步骤。", 33, Palette.Text,
                TextAnchor.MiddleLeft, 0.075f, 0.58f, 0.925f, 0.84f);
            CardSpec locked = session.InExecutionMode ? CardCatalog.FindById(session.Master.decision.cardId) : null;
            string cost = locked == null ? "查看行动条件与来源" : "执行成本 · " + PlayExperience.NowLabel(session.ImmediateEffect(locked)) +
                (session.PreparationSaving(locked) > 0 ? " · 准备已省1精力" : session.PreparationWillSave(locked) ? " · 准备可省1精力" : " · 查看准备条件");
            View.Button(overlay, "Action factors", cost, ShowActionFactors,
                0.075f, 0.455f, 0.925f, 0.515f, Palette.Deep, Palette.Muted, 24);
            string preparationLabel = e.friction <= 1 ? "准备已经最小" : session.CatalogVersion >= 9 && session.Insight < 1 ? "专注不足 · 需要1" : session.CatalogVersion >= 9 ? "缩小准备 · 专注-1" : "删掉一步准备";
            Button preparation = View.Button(overlay, "Lower friction", preparationLabel, () => { session.LowerFriction(); PersistMasterAction(); ShowExecution(); }, 0.07f, 0.37f, 0.49f, 0.435f, Palette.Panel, Palette.Text, 25);
            preparation.interactable = e.friction > 1 && (session.CatalogVersion < 9 || session.Insight >= 1);
            View.Button(overlay, "Equip triggers", "设置行动提示  " + session.Master.triggers.Count + "/3", ShowTriggers, 0.51f, 0.37f, 0.93f, 0.435f, Palette.Panel, Palette.Mint, 25);
            ThoughtMonster monster = ThoughtMonsters.Current(e, session.Master.decision?.reopens ?? 0);
            View.Label(overlay, "Thought monster", "念头 · " + monster.name + "\n" + monster.reasonablePart + "\n" + monster.tradeoff, 23, Palette.Muted, TextAnchor.UpperLeft, 0.075f, session.UsesExpedition ? 0.268f : 0.21f, 0.925f, 0.355f);
            if (session.InExecutionMode)
            {
                DecisionRecord d = session.Master.decision;
                string step = d.status == DecisionStatus.Ready ? "今天就做「" + CardCatalog.FindById(d.cardId).Name + "」" :
                    "按这个计划准备 · 不再重新比较";
                View.Button(overlay, "Execute next step", step, () => {
                    if (!CanPrepareMaster) return;
                    if (session.Master.decision.status == DecisionStatus.Ready)
                    { CommitAction(session.Master.decision.cardId); }
                    else { session.ExecuteDecisionStep();
                        while (session.Master.decision.status != DecisionStatus.Ready) session.ExecuteDecisionStep();
                        PersistMasterAction(); ShowExecution(); }
                }, 0.07f, 0.132f, 0.72f, 0.205f, Palette.Mint, Palette.Ink, 27);
                View.Button(overlay, "Unlock decision", "解锁", () => { session.UnlockDecision(); PersistMasterAction(); CloseMasterPage(); BuildBoard(); }, 0.745f, 0.132f, 0.93f, 0.205f, Palette.Deep, Palette.Coral, 24);
            }
            else View.Button(overlay, "Choose to lock", "回到今天 · 锁定你的行动", () => { CloseMasterPage(); BuildBoard(); }, 0.07f, 0.132f, 0.93f, 0.205f, Palette.Mint, Palette.Ink, 28);
            View.RefreshText(overlay);
            if (session.UsesExpedition)
                View.Button(overlay, "Adjust action environment", "调整环境与念头", ShowEnvironmentChoices, 0.075f, 0.215f, 0.925f, 0.258f, Palette.Deep, Palette.Mint, 24);
        }
        private void ReturnFromExecution()
        {
            if (executionFromBoard) { CloseMasterPage(); BuildBoard(); }
            else ShowMasterHub();
        }
        private void ShowActionFactors()
        {
            if (!CanPrepareMaster) return;
            MasterPage("Action factors", "行动的条件", ShowExecution);
            var e = session.Master.engine;
            string[] names = { "动机", "能力", "行动提示", "准备摩擦", "情绪", "其他即时奖励", "疲劳", "外部承诺" };
            int[] values = { e.motivation, e.ability, e.trigger, e.friction, e.emotion, e.alternativeReward, e.fatigue, e.socialPressure };
            for (int i = 0; i < names.Length; i++)
            { float x = i % 2 == 0 ? 0.075f : 0.525f, y = 0.71f - (i / 2) * 0.105f;
                View.Label(overlay, "Engine variable " + i, names[i] + "  " + values[i] + "/10", 29, Palette.Text, TextAnchor.MiddleLeft, x, y, x + 0.4f, y + 0.08f); }
            View.Label(overlay, "Factors meaning", session.CatalogVersion >= 9 ? "备妥条件 = 动机+能力+提示+情绪+承诺-摩擦-其他奖励-疲劳。完成准备后至少6，且有匹配提示时，执行省1精力。" :
                "这条人生保持原来的准备方式：记录提示与执行，行动仍按原成本结算。可进入自由练习体验新的准备策略。", 29, Palette.Muted,
                TextAnchor.MiddleLeft, 0.075f, 0.215f, 0.925f, 0.375f);
            View.Button(overlay, "Explain motives", "看看不同动机的来源", ShowCouncil, 0.075f, 0.125f, 0.925f, 0.2f, Palette.Panel, Palette.Mint, 28);
        }
        private void ShowTriggers()
        {
            if (!CanPrepareMaster) return;
            MasterPage("Trigger equipment", "T R I G G E R", ShowExecution);
            View.Label(overlay, "Equipment limit", session.CatalogVersion >= 9 ? "最多三个提示。匹配行动并备妥条件，执行最多省1精力。" : "最多三个提示。当前人生记录准备，行动保持原成本。", 27, Palette.Muted, TextAnchor.MiddleLeft, 0.075f, 0.79f, 0.925f, 0.855f);
            for (int i = 0; i < TriggerEquipment.Ids.Length; i++)
            {
                int index = i; string id = TriggerEquipment.Ids[i]; bool equipped = session.Master.triggers.Contains(id);
                float x = i % 2 == 0 ? 0.075f : 0.525f, y = 0.675f - (i / 2) * 0.106f;
                Button equipment = View.Button(overlay, "Trigger " + id, TriggerEquipment.Names[index] + (equipped ? " · 已装备" : TriggerEquipment.Cost(id) > 0 && session.CatalogVersion >= 9 ? " · 金钱-1" : " · 免费") + "\n" + (session.CatalogVersion >= 9 ? TriggerEquipment.Effect(id) : "记录环境提示"), () => {
                    if (equipped && session.UsesExpedition) session.RemoveTrigger(id); else session.EquipTrigger(id); PersistMasterAction(); ShowTriggers();
                }, x, y, x + 0.4f, y + 0.08f, Palette.Panel, equipped ? Palette.Mint : Palette.Text, 27);
                equipment.interactable = equipped && session.UsesExpedition || !equipped && session.Master.triggers.Count < 3 && (session.CatalogVersion < 9 || session.Money >= TriggerEquipment.Cost(id));
            }
            View.Label(overlay, "Trigger observation", session.CatalogVersion >= 9 ? "选择与行动相符的提示。其作用会进入实际成本与因果图。" : "保留这条人生的原有成本，准备与提示会留下记录。", 24, Palette.Muted, TextAnchor.MiddleCenter, 0.075f, 0.15f, 0.925f, 0.22f);
        }
        private void ShowCouncil()
        {
            if (!CanPrepareMaster) { ShowMasterUnavailable("内在议会", "在正在进行的人生里，观察重大决定背后的动机来源。"); return; }
            MasterPage("Inner council", "I N N E R  C O U N C I L", ShowMasterHub);
            View.Label(overlay, "Council explanation", "动机可以同时存在。点开一个席位，看看它从哪里来。", 27, Palette.Muted, TextAnchor.MiddleLeft, 0.075f, 0.77f, 0.925f, 0.855f);
            var voices = session.UsesExpedition ? InnerCouncil.Explain(session) : InnerCouncil.Explain(session.Master.engine);
            for (int i = 0; i < voices.Count; i++)
            {
                CouncilVoice voice = voices[i]; float y = 0.66f - i * (voices.Count > 4 ? 0.085f : 0.12f);
                View.Button(overlay, "Council voice " + voice.name, voice.name + "  " + voice.weight + "%", () => {
                    MasterPage("Council sources", voice.name + " · " + voice.weight + "%", ShowCouncil);
                    View.Label(overlay, "Voice sources", string.Join("\n\n", voice.sources), 32, Palette.Text, TextAnchor.UpperLeft, 0.09f, 0.35f, 0.91f, 0.78f);
                }, 0.075f, y, 0.925f, y + (voices.Count > 4 ? 0.075f : 0.095f), Palette.Panel, Palette.Text, 31);
            }
        }
        private void ShowMasterUnavailable(string title, string message)
        { MasterPage("Master availability", title, ShowMasterHub); View.Label(overlay, "Availability", message, 32, Palette.Text, TextAnchor.MiddleCenter, 0.1f, 0.35f, 0.9f, 0.73f); }
        private InputField MasterInput(string name, string initial, Action<string> changed, float y, int limit = 100)
        {
            RectTransform field = View.Rect(overlay, name, 0.075f, y, 0.925f, y + 0.105f);
            Image image = field.gameObject.AddComponent<Image>(); image.color = Palette.Panel;
            Text label = View.Label(field, name + " text", initial, 30, Palette.Text, TextAnchor.MiddleLeft, 0.04f, 0.06f, 0.96f, 0.94f);
            InputField input = field.gameObject.AddComponent<InputField>(); input.targetGraphic = image; input.textComponent = label;
            input.characterLimit = limit; input.text = initial; input.lineType = InputField.LineType.MultiLineNewline;
            input.onValueChanged.AddListener(value => changed(value)); return input;
        }
        private void ShowImagineSetup()
        {
            MasterPage("Imagine setup", "困难出现时，我能做什么？", ReturnFromImagination);
            if (archive.imagination != null)
            {
                View.Label(overlay, "Saved imagination", archive.imagination.goal + "\n\n"+Brief(archive.imagination.timeline.LastOrDefault()?.text,75), 33, Palette.Text, TextAnchor.MiddleCenter, 0.1f, 0.4f, 0.9f, 0.76f).supportRichText=false;
                View.Button(overlay, "Resume imagination", "接着预演", ShowImagineRun, 0.075f, 0.22f, 0.925f, 0.3f, Palette.Mint, Palette.Ink, 29); return;
            }
            View.Label(overlay, "Imagine prompt", "想做什么？可以改写下面的行动。", 33, Paper, TextAnchor.MiddleLeft, .075f,.78f,.925f,.855f);
            MasterInput("Imagine goal",imagineGoal,value=>{
                if(imagineGoal!=value) imaginePersonalSituation="";
                imagineGoal=value;
            },.663f).textComponent.supportRichText=false;
            View.Label(overlay,"Difficulty prompt","想试着应对几次困难？",31,Paper,TextAnchor.MiddleLeft,.075f,.447f,.925f,.513f);
            // Preserve the legacy action ids and the two-setback save format.
            for(int i=0;i<4;i++)
            {
                int count=i+1;
                int level=count<=2?count:count-1;
                int failures=count==2?2:0;
                bool selected=imagineDifficulty==level && imagineFailures==failures;
                float x=.075f+i%2*.436f, y=.358f-i/2*.09f;
                string id=count==2?"Imagine two failures":"Imagine difficulty "+level;
                View.Button(overlay,id,count+" 次"+(selected?"  ·  已选":""),()=>{
                    imagineDifficulty=level;
                    imagineFailures=failures;
                    ShowImagineSetup();
                },x,y,x+.414f,y+.08f,selected?Palette.Mint:Slate,selected?Night:Paper,31);
            }
            string cardId=archive.playGuide.imagineFromBoard?archive.playGuide.preparedCardId:imagineTargetCardId;
            CardSpec target=CanPrepareMaster && cardId!=null?session.Hand.FirstOrDefault(c=>c.Id==cardId):null;
            var targetLabel=View.Label(overlay,"Imagination actual target",target!=null?"将与今天的「"+target.Name+"」对照":"独立预演  ·  不替你选择今天的行动",29,Amber,TextAnchor.MiddleLeft,.075f,.59f,.925f,.655f);
            View.Button(overlay, "Start imagination", "开始预演", () => {
                if (string.IsNullOrWhiteSpace(imagineGoal)) { targetLabel.text="先写下一件想尝试的事。";return; }
                string goalId=target?.Id??("rehearsal:"+Guid.NewGuid().ToString("N"));
                var previous = archive.imaginationComparisons.LastOrDefault(c => c.goal == imagineGoal && (c.actionObserved && !c.actionMatched || c.recoveryObserved && !c.recoveryMatched));
                archive.imagination = ImaginationEngine.Begin(Guid.NewGuid().ToString("N"), goalId, imagineGoal, imagineDifficulty, session?.UsesExpedition == true ? 2 : 1, imagineFailures, AIText.Bound((previous?.difference ?? "") + imaginePersonalSituation, 300));
                Save(); ShowImagineRun();
            }, .075f,.131f,.925f,.224f,Amber,Night,36);
            View.Button(overlay, "Personalize imagination situation", "生成困难情境", () => ShowContentStudio(NarrativePurpose.Imagination, imagineGoal, ShowImagineSetup),
                .075f,.516f,.48f,.585f,Slate,Mist,28);
            View.Button(overlay,"Action AI film","AI 多选与视频预演",()=>LifeWorkshop(true),
                .495f,.516f,.925f,.585f,Slate,Amber,28);
        }
        private void ContinueRehearsal(ImagineRun run)
        {
            if(archive.imagination!=run) return;
            // Keep every beat in the timeline, but put the setback and the
            // actions that address it together on the same screen.
            do
            {
                ImaginationEngine.Continue(run);
            } while(run.phase==ImaginePhase.Failure || run.phase==ImaginePhase.Adjust ||
                run.phase==ImaginePhase.Victory);
            if(run.phase==ImaginePhase.Complete) archive.KeepImagination(run);
            Save();
            ShowImagineRun();
        }

        private void ShowImagineRun()
        {
            ImagineRun run = archive.imagination; if (run == null) { ShowImagineSetup(); return; }
            string title=run.phase switch
            {
                ImaginePhase.VictoryAnchor => "先想象抵达的那一刻",
                ImaginePhase.Preparation => "今天，怎么开始？",
                ImaginePhase.Failure => "遇到了困难",
                ImaginePhase.Recover => "接下来，你想怎么做？",
                ImaginePhase.Retry => "再试一次",
                ImaginePhase.Complete => "把办法带回今天",
                _ => "预演这一步"
            };
            MasterPage("Imagination run",title,ReturnFromImagination);
            View.Label(overlay,"Imagine goal title",Brief(run.goal,46),37,Amber,TextAnchor.MiddleCenter,
                .075f,.776f,.925f,.86f).supportRichText=false;
            var art=View.Rect(overlay,"Imagine spectacle",.075f,.617f,.925f,.768f).gameObject.AddComponent<MasterSpectacleGraphic>();
            art.Kind=run.phase==ImaginePhase.VictoryAnchor?DomainEventKind.VictoryAnchor:DomainEventKind.Comeback;
            art.color=Palette.Mint;
            art.raycastTarget=false;
            string beat=run.timeline.Last().text;
            if(run.phase==ImaginePhase.Recover)
                beat=run.timeline.LastOrDefault(b=>b.phase==ImaginePhase.Failure)?.text??beat;
            if(run.phase==ImaginePhase.Retry && run.memories.Count>0)
                beat=run.memories.Last().text;
            if(run.phase==ImaginePhase.Complete && run.memories.Count>0)
                beat="刚才遇到困难时，你选了「"+ImaginationCalibration.RecoveryName(run.memories.Last().actionKey)
                    +"」。回到今天，看看这个办法能不能用上。";
            // Adapted setbacks can include a full paragraph of earlier observations.
            if(beat.Length>68 || beat.Contains("\n"))
            {
                GoalParagraph("Imagine beat",beat,34,.486f,.605f,overlay);
                View.Label(overlay,"Read more","上下滑动阅读",24,Mist,TextAnchor.MiddleRight,.075f,.448f,.925f,.483f);
            }
            else View.Label(overlay,"Imagine beat",beat,37,Paper,TextAnchor.MiddleCenter,
                .085f,.448f,.915f,.605f).supportRichText=false;
            View.Label(overlay,"Imagine resilience","遇到困难 "+run.failures+" / "+run.RequiredFailures+"  ·  已应对 "+run.recovered+" 次",
                28,Mist,TextAnchor.MiddleCenter,.075f,.351f,.925f,.397f);
            if(run.pathVersion>=2)
                View.Label(overlay,"Imagine resources","预演中的状态  ·  精力 "+run.energy+" / 专注 "+run.focus+" / 支援 "+run.support,
                    27,Palette.Mint,TextAnchor.MiddleCenter,.075f,.4f,.925f,.443f);
            if (run.phase == ImaginePhase.Recover)
            {
                string[] names = { "休息后再安排", "请求帮助", "把这一步改小", "换个方法" };
                for (int i = 0; i < 4; i++) { RecoveryAction action = (RecoveryAction)i; float x = i % 2 == 0 ? 0.075f : 0.525f, y = 0.235f - (i / 2) * 0.1f;
                    View.Button(overlay, "Recovery action " + i, names[i], () => { ImaginationEngine.Recover(run, action); Save(); ShowImagineRun(); }, x, y, x + 0.4f, y + 0.08f, Slate, Palette.Mint, 31); }
            }
            else if (run.phase == ImaginePhase.Preparation && run.pathVersion >= 1)
            {
                string[] plans = { "缩成两分钟的一步", "固定时间并设置提醒", "约一个人一起准备" };
                for (int i = 0; i < plans.Length; i++) { PreparationAction action = (PreparationAction)i; float y = .273f - i * .079f;
                    View.Button(overlay, "Preparation action " + i, plans[i], () => { ImaginationEngine.Prepare(run, action); Save(); ShowImagineRun(); },
                        0.075f, y, 0.925f, y + .069f, Slate, Palette.Mint, 31); }
            }
            else if (run.phase == ImaginePhase.Complete)
                View.Button(overlay, "Keep future memory", "带着这个办法回去", () => {
                    if (CanPrepareMaster)
                    {
                        session.AttachImagination(run);
                        bool sameDay=!archive.playGuide.imagineFromBoard ||
                            (archive.playGuide.preparedRun==session.RunNumber && archive.playGuide.preparedDay==session.Day);
                        if(sameDay && session.Hand.Any(c=>c.Id==run.goalId)) archive.TrackImagination(run,session,run.goalId);
                    }
                    archive.KeepImagination(run); archive.imagination = null; PersistMasterAction(); ReturnFromImagination();
                }, 0.075f, 0.15f, 0.925f, 0.235f, Amber,Night,34);
            else
            {
                string next=run.phase switch
                {
                    ImaginePhase.VictoryAnchor => "回到今天，准备第一步",
                    ImaginePhase.Effort => "看看可能遇到的困难",
                    ImaginePhase.Failure => "选择应对办法",
                    ImaginePhase.Retry when run.recovered<run.RequiredFailures => "带着这个办法再试一次",
                    _ => "回顾我的选择"
                };
                View.Button(overlay, "Continue imagination",next,()=>ContinueRehearsal(run),
                    .075f,.15f,.925f,.235f,Amber,Night,34);
            }
        }
    }
}
