using System;
using System.Linq;
using System.Threading;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private GoalFilms goalFilms;
        private GoalFilms Films => goalFilms ?? (goalFilms=GoalFilms.Read(Resources.Load<TextAsset>("GoalFilms").text));
        private Action goalBack, goalSettingsReturn;
        private Action<float> goalTick;
        private GoalPortfolio Goals => archive.goals;
        private string goalTitle="", goalSituation="", goalPrompt;
        private const string AccountingGoal="参加高等教育自学考试，取得会计专业毕业证书";
        private const string TestingGoal="从零基础到独立胜任软件测试工程师";

        private static string Brief(string value,int length)
        {
            string text=(value ?? "").Trim().Replace('\n',' ').Replace('\r',' ');
            if(text.Length<=length) return text;
            return text.Substring(0,char.IsHighSurrogate(text[length-1])?length-1:length)+"…";
        }

        private Text Caption(string id,string value,int size,Color color,float y0,float y1,
            float x0=.068f,float x1=.932f,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var text=View.Label(root,id,value,size,color,anchor,x0,y0,x1,y1);
            text.supportRichText=false;
            return text;
        }

        // Best-fit can shrink a full Chinese paragraph to a single line. Keep
        // instructions legible even for the longest editable plan and record.
        private void GoalParagraph(string id,string value,int size,float bottom,float top,Transform parent=null)
        {
            var viewport=View.Rect(parent??root,id+" viewport",.068f,bottom,.932f,top);
            viewport.gameObject.AddComponent<Image>().color=Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport;
            scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            var body=View.Label(viewport,id,value,size,Paper,TextAnchor.UpperLeft,0,1,1,1);
            body.resizeTextForBestFit=false;
            body.supportRichText=false;
            body.lineSpacing=1.12f;
            body.rectTransform.pivot=new Vector2(.5f,1);
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.content=body.rectTransform;
        }

        private Button GoalButton(string id,string title,Action command,float y0,float y1,
            float x0=.062f,float x1=.938f,bool primary=false,int size=34)
        {
            int generation=viewGeneration;
            Button button=null;
            button=View.Button(root,id,title,()=>{
                if(generation==viewGeneration && overlay==null && button!=null && button.interactable)
                    command();
            },x0,y0,x1,y1,primary?Amber:Slate,primary?Night:Paper,size);
            button.GetComponentInChildren<Text>().supportRichText=false;
            return button;
        }

        private void GoalPage(string label,Action back)
        {
            Clear(true);
            goalBack=back;
            View.Fill(root,"Ink",Night,-1,-1,2,2);
            GoalButton("Back goals","返回",back,.909f,.978f,.051f,.235f,false,30);
            Caption("Section",label,34,Amber,.909f,.978f,.26f,.74f,TextAnchor.MiddleCenter);
            Icon(Hit(root,"Goal settings",ShowSettings,.795f,.905f,.953f,.984f).transform,
                Mark.Sliders,Mist,.5f,.5f,.42f,.52f);
            View.Fill(root,"Hairline",Rule,.065f,.89f,.935f,.891f);
        }

        private InputField GoalInput(string id,string initial,string hint,Action<string> changed,int max,
            float y0,float y1,bool multiline=true,float x0=.063f,float x1=.937f)
        {
            var box=View.Rect(root,id,x0,y0,x1,y1);
            var surface=box.gameObject.AddComponent<RoundedGraphic>();
            surface.color=Slate; surface.radius=18;
            Text FieldText(string name,Color tint)
            {
                var text=View.Label(box,name,"",32,tint,multiline?TextAnchor.UpperLeft:TextAnchor.MiddleLeft,
                    .04f,.10f,.96f,.90f);
                text.resizeTextForBestFit=false;
                text.supportRichText=false;
                return text;
            }
            var field=box.gameObject.AddComponent<InputField>();
            field.targetGraphic=surface;
            field.textComponent=FieldText("Value",Paper);
            var placeholder=FieldText("Example",Mist); placeholder.text=hint;
            field.placeholder=placeholder;
            field.characterLimit=max;
            field.lineType=multiline?InputField.LineType.MultiLineNewline:InputField.LineType.SingleLine;
            field.text=initial ?? "";
            field.onValueChanged.AddListener(v=>changed(v));
            return field;
        }

        private void GoalProgress(float y,int done,int total)
        {
            View.Panel(root,"Track",Slate,.067f,y,.933f,y+.009f,8);
            if(done>0) View.Panel(root,"Progress",Amber,.067f,y,.067f+.866f*done/total,y+.009f,8);
        }

        private void ShowGoals()
        {
            if (IsPractice) return;
            if (Goals.pending!=GoalReveal.None) { ResumeGoalReveal(); return; }
            Clear(true);
            world.ShowBoard();
            DrawValley(root);
            var plan=Goals.Selected;
            if(plan==null) journey.Place(FutureAim.Unset);
            else PlaceGoalTraveller(plan,false);
            void Stories()
            {
                if(archive.active!=null) ContinueRun();
                else if(archive.runs.Count>0) ShowHome();
                else ShowIntro();
            }
            goalBack=ShowSettings;
            Icon(root,Mark.Dawn,Amber,.097f,.949f,.076f,.054f);
            Caption("Wordmark","H O R I Z O N",32,Paper,.916f,.983f,.156f,.56f);
            var settings=Hit(root,"Goal settings",ShowSettings,.797f,.906f,.947f,.988f);
            Icon(settings.transform,Mark.Sliders,Paper,.5f,.5f,.44f,.54f);
            var add=plan==null?Hit(root,"Quick rehearsal",()=>RehearsalLibrary(ShowGoals,newIfEmpty:true),.546f,.911f,.792f,.988f):
                Hit(root,"New goal",()=>NewGoal("",""),.546f,.911f,.792f,.988f);
            View.Label(add.transform,"New",plan==null?"AI 预演":"新建目标",30,Amber,TextAnchor.MiddleRight,0,0,1,1);
            Caption("Target count",plan==null?"我 的 方 向":plan.Complete?"已 经 抵 达":"我 正 走 向",
                30,Amber,.866f,.908f,.055f,.945f,TextAnchor.MiddleCenter);
            Caption("My goal",plan==null?"你想让什么发生改变？":Brief(plan.title,36),52,Paper,.76f,.864f,.064f,.936f,TextAnchor.MiddleCenter);
            if(plan==null)
            {
                Caption("Plan title","从今天能做的事开始",46,Paper,.406f,.478f);
                Caption("Plan invitation","选一个目标，定下今天的一步。\n去试一试，再回来写下实际发生的事。",34,Mist,.312f,.408f);
                GoalButton("New goal","定下我的目标",()=>NewGoal("",""),.218f,.302f,primary:true,size:40);
                Caption("Try","也可以从示例开始",28,Amber,.166f,.211f);
                GoalButton("Accounting example","会计自考",()=>NewGoal(AccountingGoal,"每周 6 小时，先核实本地政策"),.10f,.164f,.062f,.49f);
                GoalButton("Testing example","软件测试",()=>NewGoal(TestingGoal,"零基础，每周 6 小时"),.10f,.164f,.51f,.938f);
                var enter=Hit(root,"Explore lives",Stories,.055f,.009f,.945f,.092f);
                string label=archive.active!=null?"继续人生推演":"想先试一试？进入人生推演";
                View.Label(enter.transform,"Explore label",label,30,Mist,TextAnchor.MiddleCenter,0,0,1,1);
                return;
            }

            var step=plan.Next;
            bool done=plan.Complete;
            int index=done?plan.Count-1:plan.Count;
            Caption("Step count",done?"实践记录":"第 "+(index+1)+" 步   /   "+Brief(step.task.stage,16),32,Amber,.428f,.48f,.065f,.704f);
            Caption("Steps done",plan.Count+" / "+plan.steps.Count+" 步",31,Paper,.428f,.48f,.71f,.933f,TextAnchor.MiddleRight);
            GoalProgress(.409f,plan.Count,plan.steps.Count);
            Caption("Current step",done?"这些行动，已经成为我的一部分":Brief(step.task.title,32),46,Paper,.305f,.401f);
            string line=done?"最后一次  ·  "+Brief(plan.steps[index].evidence,36):
                step.Rehearsed?"遇到困难时  ·  "+Brief(step.response,36):
                step.started?"回来记录做过的事，或把这一步改小。":Brief(step.task.when,32)+"   ·   做完再记录";
            Caption("When",line,31,Mist,.233f,.309f);
            GoalButton("Current action",done?"回看我的实践":step.started?"继续记录":"查看这一步",()=>{
                if(done) GoalReview(plan,index,ShowGoals,false);
                else GoalDetail(plan,index,ShowGoals);
            },.133f,.219f,.061f,.611f,true,38);
            if(done) GoalButton("Final return","最终回声",()=>PlayGoalReveal(plan,index,GoalReveal.Finale,true,ShowGoals),.133f,.219f,.632f,.939f,false,32);
            else GoalButton("Rehearse today",step.Rehearsed?"改预案":"先预演",()=>RehearseStep(plan,step,ShowGoals),.133f,.219f,.632f,.939f,false,33);

            View.Fill(root,"Menu line",Rule,.055f,.106f,.945f,.107f);
            void Entry(int i,string id,string title,Mark mark,Action click)
            {
                float x=.038f+i*.308f;
                var entry=Hit(root,id,click,x,.007f,x+.308f,.104f).transform;
                Icon(entry,mark,Amber,.5f,.709f,.205f,.355f);
                View.Label(entry,"Title",title,30,Paper,TextAnchor.MiddleCenter,0,.07f,1,.495f);
            }
            Entry(0,"All goals","我的目标",Mark.Compass,()=>GoalList(Goals.plans.IndexOf(plan)/5));
            Entry(1,"Plan map","行动计划",Mark.Map,()=>PlanMap(plan,index/5,false));
            Entry(2,"Explore lives","人生推演",Mark.Echo,Stories);
        }

        private void PlaceGoalTraveller(GoalPlan plan,bool advance)
        {
            // The first completed step is immutable. A subsequent change of
            // activity must never flip the destination to the opposite hill.
            string first=plan.steps[0].task.kind;
            var aim=first=="recover"?FutureAim.Breathe:
                first=="consult" || first=="cooperate" || first=="care" || first=="serve" || first=="teach"?FutureAim.Connect:FutureAim.Create;
            journey.PlacePlan(aim,plan.Count,plan.steps.Count,advance);
        }

        private void GoalList(int page)
        {
            GoalPage("我的目标",ShowGoals);
            Caption("List header","每条路都有自己的进度",44,Paper,.789f,.885f);
            int first=page*5;
            for(int i=first;i<Math.Min(first+5,Goals.plans.Count);i++)
            {
                var plan=Goals.plans[i]; float y=.785f-(i-first)*.118f;
                var item=Hit(root,"Select goal "+i,()=>{
                    if(!Goals.Select(plan.id)) return;
                    Save(); ShowGoals();
                },.055f,y-.116f,.945f,y);
                Caption("Plan name",Brief(plan.title,24),36,plan==Goals.Selected?Amber:Paper,y-.068f,y-.003f,.07f,.84f);
                Caption("Plan progress",plan.Count+" / "+plan.steps.Count+" 步  ·  "+
                    (plan.Complete?"已走完":Brief(plan.Next.task.title,19)),28,Mist,y-.109f,y-.064f);
                Icon(item.transform,Mark.Arrow,Amber,.944f,.5f,.05f,.28f);
                View.Fill(item.transform,"Line",Rule,0,0,1,.009f);
            }
            Pages(page,Goals.plans.Count,p=>GoalList(p));
            GoalButton("My rehearsals","我的预演",()=>RehearsalLibrary(()=>GoalList(page)),.025f,.106f,.061f,.455f);
            GoalButton("New goal","新建另一个目标",()=>NewGoal("",""),.025f,.106f,.474f,.939f,true,32);
        }

        private void Pages(int page,int count,Action<int> change)
        {
            int pages=(count+4)/5;
            if(page>0) GoalButton("Previous","上一页",()=>change(page-1),.119f,.183f,.061f,.32f,false,29);
            Caption("Page",(page+1)+" / "+pages,29,Mist,.119f,.183f,.32f,.68f,TextAnchor.MiddleCenter);
            if(page+1<pages) GoalButton("Next","下一页",()=>change(page+1),.119f,.183f,.68f,.939f,false,29);
        }

        private void NewGoal(string title,string situation)
        {
            goalTitle=title; goalSituation=situation; goalPrompt=Goals.prompt;
            ComposeGoal();
        }

        private void ComposeGoal()
        {
            GoalPage("定义目标",ShowGoals);
            Caption("Goal label","我想做到",39,Paper,.816f,.878f);
            GoalInput("Goal title",goalTitle,"例如，从零开始学软件测试",s=>goalTitle=s,120,.71f,.81f);
            Caption("Constraints","起点、时间与条件",33,Paper,.647f,.706f);
            GoalInput("Situation",goalSituation,"例如，每周六小时，有一台电脑",s=>goalSituation=s,180,.548f,.643f);
            Caption("Prompt label","计划生成提示词",33,Paper,.478f,.545f,.064f,.654f);
            GoalButton("Reset brief","恢复默认",()=>{goalPrompt=GoalPlanner.DefaultPrompt; ComposeGoal();},.483f,.54f,.695f,.936f,false,26);
            GoalInput("Plan prompt",goalPrompt,"你希望怎样安排步骤？",s=>goalPrompt=s,1200,.308f,.474f);
            var provider=archive.ai.provider;
            string channel=provider==AIProvider.Local?"尚未配置在线 AI":provider==AIProvider.DeepSeek?"DeepSeek":"Azure OpenAI";
            var notice=Caption("Plan notice",channel+"  ·  点击 AI 生成将仅发送上面三项内容。请勿填入密钥或证件号。",27,Mist,.224f,.301f);
            bool Ready()
            {
                if(!string.IsNullOrWhiteSpace(goalTitle) && !string.IsNullOrWhiteSpace(goalPrompt)) return true;
                notice.text="请填写目标与计划生成提示词。"; notice.color=Peach; return false;
            }
            void Configure() { goalSettingsReturn=ComposeGoal;ShowAISettings(); }
            GoalButton("Configure planner","配置 AI",Configure,.151f,.217f,.063f,.28f,false,29);
            GoalButton("Save brief","保存为默认",()=>{
                if(!GoalPlanner.Text(goalPrompt,1200)) {notice.text="请先填写提示词。";return;}
                Goals.prompt=goalPrompt.Trim(); Save(); notice.text="已保存为新目标的默认提示词。"; notice.color=Palette.Mint;
            },.151f,.217f,.298f,.602f,false,29);
            void Local() {
                if(!Ready())return;
                string key=goalTitle.Contains("会计") || goalTitle.Contains("自考") && goalTitle.Contains("财务")?"Accounting":
                    goalTitle.Contains("软件测试") || goalTitle.Contains("测试工程师")?"Testing":"General";
                var context=GoalPlanner.Request(goalTitle,goalSituation,goalPrompt);
                var draft=GoalPlanner.Parse(context,Resources.Load<TextAsset>("Goal"+key).text,
                    key=="General"?"本地通用模板":key=="Accounting"?"本地会计模板":"本地测试模板");
                PlanMap(draft,0,true);
            }
            if(provider==AIProvider.Local)
            {
                notice.text="本地模板无需联网。想按个人情况定制，请先配置 AI。";
                GoalButton("Plan help","模板说明",()=>{notice.text="内置会计自考、软件测试和通用计划。模板不读取提示词，采纳前可以逐步修改。";},.151f,.217f,.62f,.937f,false,29);
                GoalButton("Local plan","先看本地计划",Local,.045f,.132f,primary:true,size:38);
                return;
            }
            GoalButton("Local plan","本地模板",Local,.151f,.217f,.62f,.937f,false,29);
            Button generate=null;
            generate=GoalButton("Generate plan","让 AI 拟定行动计划",()=>{
                if(!Ready())return;
                if(archive.ai.provider==AIProvider.Local) {goalSettingsReturn=ComposeGoal;ShowAISettings();return;}
                GenerateGoalPlan(notice,generate);
            },.045f,.132f,primary:true,size:38);
        }

        private async void GenerateGoalPlan(Text note,Button generate)
        {
            CancelAIRequest();
            var request=new CancellationTokenSource(); aiRequest=request;
            var fields=root.GetComponentsInChildren<InputField>();
            foreach(var field in fields) field.interactable=false;
            generate.interactable=false; note.text="正在拟计划，返回可取消。"; note.color=Amber;
            try
            {
                AISettings settings=archive.ai;
                var adapter=new OnlineContentAdapter(settings,aiSecrets.Get(settings.provider,settings.connection),
                    aiTransport ?? (aiTransport=new UnityAITransport()));
                var draft=await adapter.Plan(goalTitle,goalSituation,goalPrompt,request.Token);
                if(request.IsCancellationRequested || aiRequest!=request || note==null) return;
                PlanMap(draft,0,true);
            }
            catch(OperationCanceledException) { if(note!=null) note.text="生成已取消，可以重新生成。"; }
            catch(Exception e)
            {
                if(note!=null) {note.text=(e is AIException ai ? ai.Message : "计划生成失败。")+" 可修改后重试，或选择本地模板。"; note.color=Peach;}
            }
            finally
            {
                foreach(var field in fields) if(field!=null)field.interactable=true;
                if(generate!=null) generate.interactable=true;
                if(aiRequest==request) aiRequest=null;
                request.Dispose();
            }
        }
    }
}
