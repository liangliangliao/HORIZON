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
        private void PlanMap(GoalPlan plan,int page,bool draft)
        {
            Action back=draft?(Action)ComposeGoal:ShowGoals;
            GoalPage(draft?"计划草案":"行动计划",back);
            Caption("Plan",Brief(plan.title,38),42,Paper,.794f,.882f);
            Caption("Source",Brief(plan.source,25)+"   ·   "+plan.steps.Count+" 步",27,Mist,.741f,.79f,.067f,.66f);
            void Return() => PlanMap(plan,page,draft);
            GoalButton("Plan details","目标与提示词",()=>PlanInputs(plan,Return),.739f,.791f,.67f,.937f,false,26);
            for (int i=page*5;i<Math.Min(plan.steps.Count,page*5+5);i++)
            {
                int index=i;
                var step=plan.steps[i];
                bool next=!draft && plan.Next==step;
                float y=.726f-i%5*.105f;
                var row=Hit(root,"Step "+index,()=>GoalDetail(plan,index,Return),.05f,y-.102f,.95f,y).transform;
                Color tint=step.Done?Palette.Mint:next?Amber:Mist;
                if (step.Done) Icon(row,Mark.Star,tint,.069f,.52f,.073f,.37f);
                else Caption("Number",(i+1).ToString("00"),35,tint,y-.097f,y,.061f,.159f,TextAnchor.MiddleCenter);
                Caption("Subgoal",Brief(step.task.title,22),35,next?Amber:Paper,y-.055f,y,.177f,.872f);
                Caption("Timing",Brief((next?"下一步  ·  ":"")+step.task.stage+"  ·  "+step.task.when,28),26,Mist,y-.097f,y-.052f,.177f,.882f);
                Icon(row,Mark.Arrow,tint,.947f,.49f,.045f,.32f);
                View.Fill(row,"Divider",Rule,.12f,0,.98f,.009f);
            }
            Pages(page,plan.steps.Count,p=>PlanMap(plan,p,draft));
            if(draft)
            {
                GoalButton("Redraft","重新拟定",ComposeGoal,.024f,.106f,.06f,.376f);
                GoalButton("Adopt plan","采纳此计划",()=>{
                    if(!Goals.Adopt(plan))return;
                    Save(); ShowGoals();
                },.024f,.106f,.391f,.94f,true);
            }
            else if(plan.Complete)
                GoalButton("Final return","回看最终回声",()=>PlayGoalReveal(plan,plan.Count-1,GoalReveal.Finale,true,Return),.024f,.106f,primary:true);
            else GoalButton("To next","继续第 "+(plan.Count+1)+" 步",()=>GoalDetail(plan,plan.Count,Return),.024f,.106f,primary:true);
        }

        private void PlanInputs(GoalPlan plan,Action back)
        {
            GoalPage("目标与提示词",back);
            Caption("Title",plan.title,38,Paper,.71f,.878f);
            Caption("Context label","实际条件",30,Amber,.653f,.708f);
            Caption("Context",string.IsNullOrEmpty(plan.situation)?"尚未填写":plan.situation,32,Paper,.475f,.647f);
            Caption("Instructions",plan.source+"  ·  "+((plan.source ?? "").StartsWith("本地")?"固定模板未使用提示词":"生成时的提示词"),29,Amber,.401f,.47f);
            var text=GoalInput("Original prompt",plan.prompt,"",_=>{},1200,.185f,.397f);
            text.readOnly=true;
            GoalButton("New from brief","以这些条件另拟计划",()=>{
                goalTitle=plan.title;goalSituation=plan.situation;goalPrompt=plan.prompt;ComposeGoal();
            },.055f,.149f,primary:true);
        }

        private void GoalDetail(GoalPlan plan,int index,Action back)
        {
            var step=plan.steps[index]; var design=step.task;
            bool current=plan==Goals.Selected && step==plan.Next;
            void Return() => GoalDetail(plan,index,back);
            GoalPage("第 "+(index+1)+" / "+plan.steps.Count+" 步",back);
            Caption("Stage",design.stage+"   ·   "+design.when,30,Amber,.807f,.875f);
            Caption("Title",design.title,49,Paper,.696f,.806f);
            Caption("Task",design.action,36,Paper,.462f,.69f);
            View.Fill(root,"Rule",Rule,.065f,.452f,.935f,.453f);
            if(step.Done)
            {
                Caption("Date","实践记录   ·   "+step.finished,29,Palette.Mint,.395f,.445f);
                Caption("Evidence",step.evidence,32,Paper,.169f,.389f);
                bool finale=index==plan.steps.Count-1;
                GoalButton("Replay action","即时开奖",()=>PlayGoalReveal(plan,index,GoalReveal.Immediate,true,Return),.056f,.14f,.063f,index==0&&!finale?.937f:.488f);
                if(index>0 || finale) GoalButton("Replay return",finale?"最终回声":"回声开奖",()=>
                    PlayGoalReveal(plan,index,finale?GoalReveal.Finale:GoalReveal.Echo,true,Return),.056f,.14f,.51f,.937f,true);
                return;
            }
            Caption("Proof title","怎样确认做到了",30,Palette.Mint,.395f,.445f);
            Caption("Proof",design.proof,34,Paper,.273f,.39f);
            var film=Films.Find(design.kind);
            GoalButton("Preview film","预演   ·   "+film.name,()=>PlayGoalFilm(film,Return),.177f,.247f,.064f,.64f,false,31);
            GoalButton("Edit step","修改步骤",()=>EditGoalStep(plan,index,design.Copy(),Return),.177f,.247f,.658f,.936f,false,31);
            if(!current)
            {
                GoalButton("Back to plan","返回计划",back,.044f,.139f,primary:true);
                return;
            }
            GoalButton("Begin practice",step.started?"继续记录实践":"开始这一步",()=>{
                bool resume=step.started;
                if(!Goals.Start(step))return;
                Save();
                void Record() => EvidencePage(plan,step,Return);
                if(resume) Record(); else PlayGoalFilm(film,Record);
            },.044f,.139f,primary:true,size:39);
        }

        private void EvidencePage(GoalPlan plan,GoalStep step,Action back)
        {
            GoalPage("实践记录",back);
            Caption("Action",step.task.title,45,Paper,.763f,.872f);
            Caption("Task",step.task.action,34,Paper,.563f,.75f);
            Caption("Check","完成标准",29,Amber,.508f,.562f);
            Caption("Proof",step.task.proof,32,Paper,.376f,.503f);
            string pendingEvidence=step.note ?? "";
            GoalInput("Evidence",pendingEvidence,"实际做了什么？写下结果或遇到的问题，不填敏感信息。",v=>{step.note=v; pendingEvidence=v;},240,.202f,.365f);
            var hint=Caption("Evidence note","这份记录保存在本机。提交后将揭晓本次实践。",27,Mist,.134f,.199f);
            GoalButton("Defer","稍后再做",()=>{ Save();ShowGoals(); },.036f,.122f,.061f,.382f);
            GoalButton("Record practice","我已实践，查看结果",()=>{
                if(!Goals.Record(step,pendingEvidence,DateTime.Now))
                { hint.text="先写下自己实际做过的事，再提交。";hint.color=Peach;return; }
                if(!saveStore.Save(archive))
                {
                    step.note=pendingEvidence; step.started=true;step.evidence=step.finished=null;Goals.pending=GoalReveal.None;
                    hint.text="记录未能保存，请检查本机空间和存档状态。";hint.color=Peach;return;
                }
                ResumeGoalReveal();
            },.036f,.122f,.40f,.939f,true,32);
        }

        private void EditGoalStep(GoalPlan plan,int index,StepDesign copy,Action back)
        {
            GoalPage("亲自改写",back);
            Caption("Fields","阶段与安排",29,Amber,.826f,.881f);
            GoalInput("Stage",copy.stage,"阶段",s=>copy.stage=s,24,.754f,.824f,false,.064f,.41f);
            GoalInput("When",copy.when,"时段、用时",s=>copy.when=s,32,.754f,.824f,false,.426f,.936f);
            Caption("Step name","这一步要做什么",29,Amber,.695f,.751f);
            GoalInput("Title",copy.title,"动作短标题",s=>copy.title=s,36,.616f,.691f,false);
            GoalInput("Action",copy.action,"具体操作",s=>copy.action=s,220,.429f,.601f);
            Caption("Proof label","完成标准",29,Amber,.372f,.424f);
            GoalInput("Proof",copy.proof,"可以核实的成果",s=>copy.proof=s,100,.251f,.37f);
            GoalButton("Select film","3D 剧本   ·   "+Films.Find(copy.kind).name+"    /    更换",()=>{
                PickFilm(copy,()=>EditGoalStep(plan,index,copy,back));
            },.159f,.233f,size:31);
            var note=Caption("Edit status","改写只影响这一步。已经做过的事会保留。",26,Mist,.105f,.156f);
            GoalButton("Save step","保存改写",()=>{
                if(!plan.Rewrite(index,copy)) { note.text="请填写完整的步骤、时间与完成标准。";note.color=Peach;return; }
                if(plan==Goals.Selected) Save();
                back();
            },.016f,.101f,primary:true);
        }

        private void PickFilm(StepDesign copy,Action back)
        {
            GoalPage("选择行动剧本",back);
            var library=Films.scenes;
            for(int i=0;i<library.Length;i++)
            {
                var film=library[i];
                float x=i%2==0?.065f:.513f,y=.846f-.105f*(i/2);
                GoalButton("Film "+film.id,film.name,()=>{copy.kind=film.id;back();},y-.088f,y,x,x+.421f,film.id==copy.kind,30);
            }
            GoalButton("Auto film","按行动重新匹配",()=>{copy.kind=GoalFilms.Match(copy.title+" "+copy.action);back();},.045f,.12f);
        }
    }
}
