using System;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private void StageTitle(string section,string heading,float foot)
        {
            View.Fill(root,"Letterbox",Night,-1,.823f,2,2);
            View.Fill(root,"Subtitle background",Night,-1,-1,2,foot);
            Caption("Film type",section,30,Amber,.919f,.972f,.06f,.94f,TextAnchor.MiddleCenter);
            Caption("Film title",Brief(heading,46),44,Paper,.829f,.921f,.05f,.95f,TextAnchor.MiddleCenter);
        }

        private void PlayGoalFilm(GoalFilm film,string actionTitle,Action next)
        {
            Clear(true);
            world.BeginGoalFilm(film);
            StageTitle("投身此刻   /   "+film.name,actionTitle,.31f);
            var line=Caption("Shot","",39,Paper,.212f,.30f,.06f,.94f,TextAnchor.MiddleCenter);
            Caption("Idea",film.idea,30,Mist,.123f,.211f,.068f,.932f,TextAnchor.MiddleCenter);
            var track=View.Fill(root,"Shot progress",Amber,.067f,.306f,.068f,.31f);
            float elapsed=0;
            void Sample(float delta)
            {
                elapsed=Mathf.Min(film.duration,elapsed+delta);
                float p=elapsed/film.duration;
                world.SampleGoalFilm(p);
                track.rectTransform.anchorMax=new Vector2(.067f+.866f*p,.31f);
                line.text=film.Beat(p);
                if (p>=1) {goalTick=null; next();}
            }
            goalBack=next;
            GoalButton("Skip film","跳过动画",next,.029f,.107f,size:31);
            if(archive.preferences.reducedMotion) {next();return;}
            goalTick=Sample;
            Sample(0);
        }

        private void ResumeGoalReveal()
        {
            var plan=Goals.Selected;
            PlayGoalReveal(plan,plan.Count-1,Goals.pending,false,ShowGoals);
        }

        private void PlayGoalReveal(GoalPlan plan,int index,GoalReveal phase,bool replay,Action after)
        {
            Clear(true);
            var draw=new GoalReceipt(plan,index,phase);
            var film=Films.Find(draw.Kind);
            bool final=phase==GoalReveal.Finale;
            bool still=archive.preferences.reducedMotion;
            string header=final?"最 终 回 声":draw.Echo?"行 动 回 声":"即 时 开 奖";
            world.BeginGoalDraw(draw,Films);
            var energy=CinematicRevealGraphic.Attach(root,0);
            var score=PrizeFlightGraphic.Attach(root,1);
            StageTitle((replay?"重 温   /   ":"")+header,draw.Title,.241f);
            string line=final?film.finale:draw.Echo?film.echo:film.reveal;
            Caption("Release line",line,34,Paper,.181f,.237f,.07f,.93f,TextAnchor.MiddleCenter);
            float center=draw.Echo?(draw.Items>2?.3275f:.358f):.406f;
            var amount=Caption("Receipt","",39,Amber,center-.053f,center+.053f,.112f,.888f,TextAnchor.MiddleCenter);
            Text controlText=null;
            float elapsed=0;
            bool settled=false;
            var control=GoalButton("Settle goal","跳过动画",Continue,.038f,.122f,primary:false,size:33);
            controlText=control.GetComponentInChildren<Text>();
            if(!replay && !still) Haptic();
            void Sample(float delta)
            {
                elapsed=Mathf.Min(draw.Duration,elapsed+delta);
                EnergyRelease flash=draw.Echo?EnergyRelease.SampleRecordedEcho(elapsed):EnergyRelease.SampleScenic(elapsed,1);
                var origin=world.SampleGoalDraw(draw,elapsed,flash,still);
                energy.Sample(elapsed,flash,draw.Seed,origin,draw.Echo,still);
                score.Sample(new PrizeFlight(elapsed,draw.Echo,draw.Items,still),draw.Echo?Lilac:Peach,origin,draw.Seed);
                string result="";
                for(int i=0;i<draw.Items;i++)
                {
                    int value=draw.Visible(i,elapsed);
                    if(value>0) result+=(i==0?"":i==2?"\n":"    ")+draw.Labels[i]+"  "+value;
                }
                amount.text=result;
                if(elapsed<draw.Duration) return;
                goalTick=null;
                settled=true;
                controlText.text=replay?"返回":!draw.Echo && (plan.Count>1 || plan.Complete)?
                    (plan.Complete?"开启最终回声":"查看上一步的回声"):"收下这段记录";
                Caption("Recorded evidence",(final?"最后一步":draw.Echo?"上一步":"这一步")+"  ·  "+Brief(draw.Trace,32),
                    28,Mist,.124f,.181f,.074f,.926f,TextAnchor.MiddleCenter);
            }
            void Continue()
            {
                if(!settled) { still=true; Sample(draw.Duration); return; }
                if(replay) {after();return;}
                if(!Goals.Acknowledge(plan,phase))return;
                Save();
                if(Goals.pending!=GoalReveal.None) ResumeGoalReveal();
                else after();
            }
            goalBack=Continue;
            goalTick=Sample;
            Sample(still?draw.Duration:0);
        }
    }
}
