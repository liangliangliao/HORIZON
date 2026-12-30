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
                Caption("Timing",Brief(step.Done?step.finished+"  ·  "+step.evidence:(next?"下一步  ·  ":"")+step.task.stage+"  ·  "+step.task.when,28),26,Mist,y-.097f,y-.052f,.177f,.882f);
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
            else
            {
                GoalButton("Rehearse plan","预演整个目标",()=>OpenWorkshop(plan,plan.Next,Return,true),.024f,.106f,.06f,.455f,false,31);
                if(plan.Complete)
                    GoalButton("Final return","回看最终回声",()=>PlayGoalReveal(plan,plan.Count-1,GoalReveal.Finale,true,Return),.024f,.106f,.473f,.94f,true);
                else GoalButton("To next","继续第 "+(plan.Count+1)+" 步",()=>GoalDetail(plan,plan.Count,Return),.024f,.106f,.473f,.94f,true);
            }
        }

        private void PlanInputs(GoalPlan plan,Action back)
        {
            GoalPage("目标与提示词",back);
            GoalParagraph("Title",plan.title,38,.71f,.866f);
            Caption("Context label","实际条件",30,Amber,.653f,.708f);
            GoalParagraph("Context",string.IsNullOrEmpty(plan.situation)?"尚未填写":plan.situation,32,.475f,.647f);
            Caption("Instructions",plan.source+"  ·  "+((plan.source ?? "").StartsWith("本地")?"固定模板未使用提示词":"生成时的提示词"),29,Amber,.401f,.47f);
            GoalParagraph("Original prompt",plan.prompt,32,.185f,.397f);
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
            GoalParagraph("Task",design.action,36,.462f,.678f);
            View.Fill(root,"Rule",Rule,.065f,.452f,.935f,.453f);
            if(step.Done)
            {
                Caption("Date","实践记录   ·   "+step.finished,29,Palette.Mint,.395f,.445f,.066f,.631f);
                if(step.Rehearsed) GoalButton("Review rehearsal","预演与实际",()=>GoalReview(plan,index,Return,false),.391f,.45f,.65f,.936f,false,27);
                bool history=Goals.rehearsals.Exists(d=>d.scope=="task:"+plan.id+":"+index);
                GoalParagraph("Evidence",step.evidence,34,history?.227f:.169f,.381f);
                if(history) GoalButton("Past rehearsal","查看这一步的 AI 预演",()=>OpenWorkshop(plan,step,Return),.153f,.218f,size:30);
                bool finale=index==plan.steps.Count-1;
                GoalButton("Replay action","即时开奖",()=>PlayGoalReveal(plan,index,GoalReveal.Immediate,true,Return),.056f,.14f,.063f,index==0&&!finale?.937f:.488f);
                if(index>0 || finale) GoalButton("Replay return",finale?"最终回声":"回声开奖",()=>
                    PlayGoalReveal(plan,index,finale?GoalReveal.Finale:GoalReveal.Echo,true,Return),.056f,.14f,.51f,.937f,true);
                return;
            }
            Caption("Proof title","怎样确认做到了",30,Palette.Mint,.395f,.445f);
            GoalParagraph("Proof",design.proof,34,.273f,.381f);
            var film=Films.Find(design.kind);
            bool planned=Goals.plans.Contains(plan);
            if(planned && !current) GoalButton("Future rehearsal","AI 预演",()=>OpenWorkshop(plan,step,Return),.177f,.247f,.064f,.346f,false,30);
            if(current) GoalButton("Rehearse step",step.Rehearsed?"改预案":"预演困难",()=>RehearseStep(plan,step,Return),.177f,.247f,.064f,.346f,false,30);
            GoalButton("Preview film","看动画",()=>PlayGoalFilm(film,design.title,Return),.177f,.247f,planned?.361f:.064f,.64f,false,30);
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
                if(resume) Record(); else PlayGoalFilm(film,design.title,Record);
            },.044f,.139f,primary:true,size:39);
        }

        private void EvidencePage(GoalPlan plan,GoalStep step,Action back)
        {
            GoalPage("实践记录",back);
            Caption("Action",step.task.title,45,Paper,.763f,.872f);
            if(step.Rehearsed)
            {
                Caption("Check","事先想好的办法",29,Amber,.697f,.755f);
                GoalParagraph("Fallback plan",step.obstacle+"\n"+step.response,33,.556f,.695f);
                Caption("Review choice","这次实际怎样？  ·  可选",28,Palette.Mint,.49f,.552f);
                var options=new Button[3];
                void Choose(RehearsalReview choice)
                {
                    step.review=choice;
                    for(int j=0;j<options.Length;j++)
                    {
                        bool picked=(int)choice==j+1;
                        options[j].targetGraphic.color=picked?Palette.Mint:Slate;
                        options[j].GetComponentInChildren<Text>().color=picked?Night:Paper;
                    }
                }
                string[] labels={"顺利完成","用上预案","换了做法"};
                for(int i=0;i<3;i++)
                {
                    float x=.062f+i*.297f;
                    var option=(RehearsalReview)(i+1);
                    options[i]=GoalButton("Review "+option,labels[i],()=>Choose(step.review==option?RehearsalReview.Unset:option),
                        .416f,.486f,x,x+.28f,false,29);
                }
                Choose(step.review);
                GoalParagraph("Proof","完成标准  ·  "+step.task.proof,29,.31f,.406f);
            }
            else
            {
                GoalParagraph("Task",step.task.action,34,.563f,.75f);
                Caption("Check","完成标准",29,Amber,.508f,.562f);
                GoalParagraph("Proof",step.task.proof,32,.376f,.503f);
            }
            string pendingEvidence=step.note ?? "";
            GoalInput("Evidence",pendingEvidence,"写下实际做过的事和结果。",v=>{step.note=v; pendingEvidence=v;},240,.172f,step.Rehearsed?.30f:.365f);
            var hint=Caption("Evidence note","记录仅保存在本机。没做完可以先存草稿。",26,Mist,.116f,.17f);
            GoalButton("Defer","存草稿",()=>{ Save();ShowGoals(); },.027f,.111f,.061f,.382f);
            GoalButton("Record practice","已做完，留下记录",()=>{
                if(!Goals.Record(step,pendingEvidence,DateTime.Now))
                { hint.text="先写下自己实际做过的事，再提交。";hint.color=Peach;return; }
                if(!saveStore.Save(archive))
                {
                    step.note=pendingEvidence; step.started=true;step.evidence=step.finished=null;Goals.pending=GoalReveal.None;
                    hint.text="记录未能保存，请检查本机空间和存档状态。";hint.color=Peach;return;
                }
                ResumeGoalReveal();
            },.027f,.111f,.40f,.939f,true,32);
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

        private void PickFilm(StepDesign copy,Action back,int page=0)
        {
            var library=Films.scenes;
            const int size=8;
            int pages=(library.Length+size-1)/size;
            GoalPage("选择行动动画",back);
            Caption("Film page","第 "+(page+1)+" / "+pages+" 页    ·    点名称选用，也可以先试看",28,Mist,.82f,.879f);
            for(int i=page*size;i<Math.Min(library.Length,(page+1)*size);i++)
            {
                float top=.815f-(i%size)*.077f;
                var film=library[i];
                var entry=Hit(root,"Film "+film.id,()=>{copy.kind=film.id;back();},.052f,top-.074f,.744f,top);
                bool selected=film.id==copy.kind;
                View.Label(entry.transform,"Scene",film.name+(selected?"   ·   已选":""),34,selected?Amber:Paper,
                    TextAnchor.MiddleLeft,.025f,.38f,.99f,1);
                View.Label(entry.transform,"Idea",Brief(film.idea,25),25,Mist,TextAnchor.MiddleLeft,.025f,0,.99f,.44f);
                View.Fill(root,"Divider",Rule,.063f,top-.076f,.935f,top-.075f);
                GoalButton("Watch "+film.id,"试看",()=>PlayGoalFilm(film,copy.title,()=>PickFilm(copy,back,page)),
                    top-.066f,top-.009f,.764f,.937f,false,26);
            }
            if(page>0) GoalButton("Earlier films","上一页",()=>PickFilm(copy,back,page-1),.117f,.18f,.062f,.485f);
            if(page+1<pages) GoalButton("More films","下一页",()=>PickFilm(copy,back,page+1),.117f,.18f,.515f,.938f);
            GoalButton("Auto film","按行动重新匹配",()=>{copy.kind=GoalFilms.Match(copy.title+" "+copy.action);back();},.024f,.101f,primary:true);
        }
    }
}
