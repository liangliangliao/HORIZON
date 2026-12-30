using System;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        // Manual rehearsal stays local. Online generation needs a separate explicit action.
        private void RehearseStep(GoalPlan plan,GoalStep step,Action back,GoalStep previous=null)
        {
            if(plan!=Goals.Selected || step!=plan.Next) { ShowGoals(); return; }
            var source=previous??step;
            GoalPage("预演这一步",back);
            Caption("Rehearsal action",step.task.title,40,Paper,.802f,.878f);
            GoalButton("AI rehearsal","AI 预演  ·  多选困难、办法与视频",()=>OpenWorkshop(plan,step,back),.715f,.793f,
                .062f,.938f,false,33).GetComponentInChildren<Text>().color=Amber;
            Caption("Rehearsal prompt",previous==null?"也可以自己写，或从下面选一种情况。":"把上次的经验改成这一步能做的事。",32,Mist,.642f,.72f);
            string risk=source.obstacle??"", action=source.response??"";
            Caption("If","如果遇到",30,Amber,.509f,.561f);
            var first=GoalInput("Obstacle",risk,"例如，只有十分钟",v=>risk=v,GoalStep.MaxObstacles,.415f,.51f);
            Caption("Then","我能先做的事",30,Palette.Mint,.358f,.414f);
            var second=GoalInput("Fallback",action,"写下具体动作，结果仍由你亲自验证。",v=>action=v,GoalStep.MaxResponses,.205f,.358f);
            void Example(int i,string label,string obstacle,string response)
            {
                float x=.062f+i*.297f;
                GoalButton("Example "+i,label,()=>{ first.text=obstacle; second.text=response; },
                    .565f,.634f,x,x+.28f,false,29);
            }
            Example(0,"没时间","只剩十分钟","先做「"+Brief(step.task.title,20)+"」的第一小项，写下停在哪里。");
            Example(1,"没把握","担心第一次做得不好","先试一次「"+Brief(step.task.title,20)+"」，留下草稿。对照完成标准，找出一个能改的地方。");
            Example(2,"等别人","对方还没有回复","发出一个具体问题，再把「"+Brief(step.task.title,20)+"」里我能独立做的部分做完。");
            var note=Caption("Rehearsal note","预演保存在这一步，只有实际做完并记录才会前进。",27,Mist,.123f,.20f);
            GoalButton("Save rehearsal","把预案带到行动中",()=>{
                if(!step.Rehearse(risk,action))
                { note.text="请写下一个困难和一个自己能做的动作。";note.color=Peach;return; }
                Save();
                back();
            },.033f,.121f,primary:true,size:36);
        }

        private void GoalReview(GoalPlan plan,int index,Action back,bool afterAction)
        {
            GoalStep step=plan.steps[index];
            GoalPage(step.Rehearsed?"预演与实际":"我做过的事",back);
            Caption("Review action",step.task.title,43,Paper,.766f,.877f);
            if(step.Rehearsed)
            {
                Caption("Review plan","我预想的困难",30,Amber,.707f,.767f);
                GoalParagraph("Review obstacle",step.obstacle,32,.603f,.705f);
                Caption("Review response label","我定下的办法",30,Amber,.547f,.603f);
                GoalParagraph("Review response",step.response,32,.424f,.546f);
            }
            else
            {
                Caption("Review intention","当时想做到",30,Amber,.692f,.766f);
                GoalParagraph("Review proof",step.task.proof,34,.44f,.69f);
            }
            Caption("Review result",step.finished+"    ·    "+(step.review==RehearsalReview.Unset?"我的记录":step.ReviewText),
                29,Palette.Mint,.355f,.419f);
            GoalParagraph("Actual result",step.evidence,35,.219f,.354f);
            bool latest=step==plan.steps[plan.Count-1];
            if(latest && step.Rehearsed && !plan.Complete)
            {
                GoalButton("Reuse response","为下一步改写预案",()=>RehearseStep(plan,plan.Next,back,step),.133f,.204f);
            }
            else if(latest && plan.Complete)
                GoalButton("Continue creating","从这里定一个新目标",()=>NewGoal("",""),.133f,.204f);
            else GoalButton("Review plan map","查看行动计划",()=>PlanMap(plan,index/5,false),.133f,.204f);
            GoalButton("Review done",afterAction?"已记录，回到目标":"返回",back,.029f,.116f,primary:true,size:35);
        }
    }
}
