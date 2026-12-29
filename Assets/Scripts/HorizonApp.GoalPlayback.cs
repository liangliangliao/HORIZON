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
            if(Goals.SkipMuted(archive.preferences)) Save();
            void Arrive()
            {
                var last=plan.steps[plan.Count-1];
                if(last.Rehearsed) { GoalReview(plan,plan.Count-1,Home,true); return; }
                Home();
            }
            void Home()
            {
                ShowGoals();
                if (journey!=null && Goals.Selected==plan) PlaceGoalTraveller(plan,true);
            }
            if(Goals.pending==GoalReveal.None) Arrive();
            else PlayGoalReveal(plan,plan.Count-1,Goals.pending,false,Arrive);
        }

        private void PlayGoalReveal(GoalPlan plan,int index,GoalReveal phase,bool replay,Action after)
        {
            var draw=new GoalReceipt(plan,index,phase);
            var film=Films.Find(draw.Kind);
            bool final=phase==GoalReveal.Finale;
            string line=final?film.finale:draw.Echo?film.echo:film.reveal;
            string button=replay?"返回":!draw.Echo && !archive.preferences.skipEcho && (plan.Count>1 || plan.Complete)?
                (plan.Complete?"开启最终回声":"查看上一步的回声"):plan.steps[index].Rehearsed?"对照预演与实践":"收下这段记录";
            PlayDraw(draw,replay,line,button,()=>{
                if(replay) {after();return;}
                if(!Goals.Acknowledge(plan,phase))return;
                Save();
                if(Goals.pending!=GoalReveal.None) ResumeGoalReveal();
                else after();
            });
        }

        // The simulation has already applied its real deltas and claimed its
        // stars. Save only which film was seen, even with multiple due echoes.
        private bool PlayLifeDraws(Action resume)
        {
            var record=archive.pendingFeedback;
            if(record==null || !record.showDraw || record.presented || record.drawsSeen>=record.DrawCount) return false;
            if(record.SkipMuted(archive.preferences)) Save();
            if(record.drawsSeen>=record.DrawCount) return false;
            int index=Mathf.Max(0,record.drawsSeen);
            var run=record.kind==FeedbackKind.Deadline?archive.runs[archive.runs.Count-1]:null;
            var draw=new RevealReceipt(record,index,run);
            PlayDraw(draw,false,"","",()=>{
                if(archive.pendingFeedback!=record || record.drawsSeen>index) return;
                record.drawsSeen=index+1;
                Save();
                if(PlayLifeDraws(resume)) return;
                Clear(true);
                resume();
            });
            return true;
        }

        private void PlayDraw(RevealReceipt draw,bool replay,string line,string button,Action after)
        {
            Clear(true);
            busy=draw.Life;
            bool still=archive.preferences.reducedMotion;
            bool final=draw.Phase==GoalReveal.Finale;
            var theme=world.BeginRewardDraw(draw,Films);
            var energy=CinematicRevealGraphic.Attach(root,0);
            var score=PrizeFlightGraphic.Attach(root,1);
            var curtain=View.Rect(root,"Cinema edges",0,0,1,1);
            curtain.gameObject.AddComponent<CinematicCurtainGraphic>().raycastTarget=false;
            EdgeToEdge(energy.rectTransform);
            EdgeToEdge(curtain);
            var fade=View.Fill(root,"Fade into reveal",Night,-1,-1,2,2);
            string header=final?"最 终 回 声":draw.Echo?"时 间 回 声":"即 时 开 奖";
            var type=Caption("Film type",(replay?"重 温   /   ":"")+header,38,draw.Echo?Palette.Mint:Amber,
                .887f,.959f,.06f,.94f,TextAnchor.MiddleCenter);
            // The simulation's deadline title already contains the number of gates.
            var title=Caption("Film title",Brief(final && draw.Life?draw.Trace:draw.Title,46),
                40,Paper,.786f,.892f,.05f,.95f,TextAnchor.MiddleCenter);
            bool tall=draw.Echo && draw.Items>2;
            float center=draw.Echo?(tall?.3275f:.358f):.406f;
            float half=tall?.082f:draw.Echo?.058f:.065f;
            int size=draw.Items<=1?115:draw.Items==2?84:draw.Items==3?66:53;
            var amount=Caption("Receipt","",size,new Color(1,.74f,.14f),center-half,center+half,.123f,.877f,TextAnchor.MiddleCenter);
            amount.lineSpacing=.87f;
            var face=PrizeLettering.Attach(amount);
            var stage=Caption("Release line","",37,Amber,.173f,.227f,.05f,.95f,TextAnchor.MiddleCenter);
            var trace=Caption("Recorded evidence","",32,Paper,.108f,.172f,.055f,.945f,TextAnchor.MiddleCenter);
            Text controlText=null;
            float elapsed=0,lastFocus=-10;
            bool settled=false, closed=false;
            var focus=Hit(root,"Focus reward charge",()=>{
                var now=new RevealMoment(elapsed,draw.Echo);
                if(closed || still || VisualPreferences.Paused || !now.CanFocus(lastFocus)) return;
                lastFocus=elapsed;
                world.FocusRewardCharge();
            },0,.106f,1,.824f);
            string question=final?"走到这里，你留下了什么？":draw.Echo?"那天的行动，今天有怎样的回响？":
                draw.Life?"今天的选择，带来了什么？":"这次实践，留下了什么？";
            var control=GoalButton(draw.Life?"Skip life draw":"Settle goal",
                draw.Life?"查看回执":"跳过动画",Continue,.024f,.099f,.21f,.79f,false,32);
            controlText=control.GetComponentInChildren<Text>();
            void Sample(float delta)
            {
                if(settled || closed) return;
                elapsed=still?draw.FilmDuration:Mathf.Min(draw.FilmDuration,elapsed+delta);
                var moment=new RevealMoment(elapsed,draw.Echo,lastFocus);
                float t=moment.Age;
                var flash=draw.Items==0 || still?default:draw.Echo?
                    EnergyRelease.SampleRecordedEcho(t):EnergyRelease.SampleScenic(t,1);
                var origin=world.SampleRewardDraw(draw,moment,flash,still,replay);
                energy.Sample(t,moment.Charge,flash,draw.Seed,origin,draw.Echo,still);
                var frame=new PrizeFlight(moment,draw.Items,still);
                var bounds=new Rect(root.anchorMin,root.anchorMax-root.anchorMin);
                score.Sample(frame,theme.Accent,Rect.PointToNormalized(bounds,origin),draw.Seed);

                // Leave the final close-up and pause free of captions and input hints.
                float hush=moment.Close;
                fade.color=new Color(Night.r,Night.g,Night.b,1-ImmersiveMotion.Smooth(elapsed/.48f));
                type.canvasRenderer.SetAlpha(1-.73f*hush);
                title.canvasRenderer.SetAlpha(1-.87f*hush);
                focus.gameObject.SetActive(moment.Gathering && !moment.Held);
                if(moment.Gathering)
                {
                    stage.text=question;
                    trace.text=elapsed<.7f?"":moment.Focus>.05f?"聚焦中":"轻触画面聚焦蓄力";
                    float visibility=ImmersiveMotion.Smooth((elapsed-.18f)/.48f)*(1-hush);
                    stage.canvasRenderer.SetAlpha(visibility);
                    trace.canvasRenderer.SetAlpha(visibility);
                    return;
                }
                stage.canvasRenderer.SetAlpha(1);
                trace.canvasRenderer.SetAlpha(1);
                trace.text="";
                float age=t-(draw.Echo?RecordedEchoStory.RevealAt:PracticeRewardCinematic.GainTime);
                float hit=ImmersiveMotion.Punch(age,.34f);
                for(int i=0;i<draw.Items;i++)
                    hit=Mathf.Max(hit,.71f*ImmersiveMotion.Punch(t-draw.Contact(i),.21f));
                amount.text=draw.Readout(t);
                amount.rectTransform.localScale=Vector3.one*(still?1:1+(.15f*hit+.054f*frame.ScorePulse)*VisualPreferences.Draw.Kick);
                face.Sweep(still?-1:age);
                float settle=draw.Echo?RecordedEchoStory.SettleFor(draw.Items):PracticeRewardCinematic.CostTime;
                bool landed=t>=settle;
                if(landed && final && draw.Life) title.text=draw.Title;
                stage.text=draw.Life?(landed?(final?"本次人生已记录":"已入账"):
                    age<0?draw.Trace:draw.Echo?"成果逐项揭晓":"成果特写"):line;
                if(landed)
                    trace.text=draw.Life?(draw.Cost.Length>0?"本次付出　"+draw.Cost:draw.Trace):
                        (final?"最后一步":draw.Echo?"上一步":"这一步")+"  ·  "+Brief(draw.Trace,32);
                if(elapsed<draw.FilmDuration) return;
                goalTick=null;
                settled=true;
                if(draw.Life) { Continue();return; }
                controlText.text=button;
            }
            void Continue()
            {
                if(closed) return;
                if(!settled && !draw.Life) {still=true; Sample(0);return;}
                closed=true;
                goalTick=null;
                goalBack=null;
                after();
            }
            goalBack=Continue;
            goalTick=Sample;
            Sample(0);
        }
    }
}
