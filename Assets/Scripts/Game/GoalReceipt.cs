using System;
using System.Linq;

namespace Horizon.Game
{
    // Reconstructed from the recorded prefix, so a replay is independent of later steps.
    public sealed class GoalReceipt : RevealReceipt
    {
        public GoalReceipt(GoalPlan plan, int index, GoalReveal phase) : base(plan,index,phase) {}
    }

    // The draw is a read-only projection. It never rolls, pays out or edits
    // either archive. Resource values use this branch's actual integer units.
    public class RevealReceipt
    {
        public readonly GoalReveal Phase;
        public readonly string Title, Trace, Kind;
        public readonly string[] Labels;
        public readonly string[] Relics;
        public readonly int[] Amounts;
        public readonly int Index;
        public readonly bool Life;
        public readonly string Cost = "";
        public readonly int[] Axes;
        public bool Echo => Phase != GoalReveal.Immediate;
        public int Items => Amounts.Length;
        public float Impact => RevealRhythm.Impact(Echo);
        public float FilmDuration => Impact+Duration;
        // Duration, Shown, Contact and Readout all use seconds since impact.
        public float Duration => Echo ? RecordedEchoStory.DurationFor(Items) : PracticeRewardCinematic.Duration;
        public float Seed => (Index + 1) * .381966f % 1;

        protected RevealReceipt(GoalPlan plan, int index, GoalReveal phase)
        {
            if (index < 0 || index >= plan.Count || phase == GoalReveal.None ||
                (phase == GoalReveal.Echo && index == 0) ||
                (phase == GoalReveal.Finale && index != plan.steps.Count - 1))
                throw new ArgumentException("No recorded action for this reveal.");
            Phase = phase;
            Index = index;
            var step = plan.steps[phase == GoalReveal.Echo ? index - 1 : index];
            Kind = step.task.kind;
            Title = step.task.title;
            Trace = step.evidence;
            // Anchor the three finale gates to the beginning, middle and end of
            // the player's own route. The counters remain independent of art.
            Relics = phase == GoalReveal.Finale ?
                new[] { plan.steps[0].task.kind, plan.steps[index / 2].task.kind, Kind } : new[] { Kind };
            if (phase == GoalReveal.Finale)
            {
                Title = plan.title;
                Labels = new[] { "亲手完成", "走过阶段", "实践天数" };
                Amounts = new[] { plan.Count, plan.steps.Select(s => s.task.stage).Distinct().Count(),
                    plan.steps.Select(s => s.finished).Distinct().Count() };
            }
            else if (phase == GoalReveal.Echo)
            {
                Labels = new[] { "相连的行动" };
                Amounts = new[] { 2 };
                Title += "  →  " + plan.steps[index].task.title;
            }
            else
            {
                Labels = new[] { "本次实践" };
                Amounts = new[] { 1 };
            }
            Axes=Relics.Select(GoalAxis).ToArray();
        }

        private static int GoalAxis(string kind)
        {
            switch(kind)
            {
                case "boundary": case "persist": case "recover": return 0;
                case "care": case "courage": case "serve": return 1;
                case "author": case "control": case "project": case "learn": case "verify": return 2;
                case "teach": case "release": case "consult": case "cooperate": return 3;
                case "choose": return 4;
                default: return 5;
            }
        }

        private static readonly string[] Names={"精力","心情","专注","关系","金钱","能力"};
        public RevealReceipt(FeedbackRecord record,int index,RunRecord run=null)
        {
            if(record==null || index<0 || index>=record.DrawCount)
                throw new ArgumentOutOfRangeException(nameof(index));
            Life=true;
            Index=index;
            if(index==record.beats.Count)
            {
                if(run==null || record.kind!=FeedbackKind.Deadline || run.number!=record.runNumber)
                    throw new ArgumentException("Missing the completed run");
                Phase=GoalReveal.Finale;
                Title=record.title;
                Trace="第 "+record.runNumber+" 次人生  ·  第 "+record.day+" 天";
                Kind="portfolio";
                Labels=new[]{"行动","星尘"};
                Amounts=new[]{run.actions.Count,record.stardust};
                Axes=new[]{2,4};
                if(run.boss.passed>0)
                {
                    Labels=new[]{"行动","点亮门数","星尘"};
                    Amounts=new[]{run.actions.Count,run.boss.passed,record.stardust};
                    Axes=new[]{2,5,4};
                }
                return;
            }
            var beat=record.beats[index];
            Phase=record.kind==FeedbackKind.Echoes?GoalReveal.Echo:GoalReveal.Immediate;
            Title=Echo?"第 "+beat.sourceDay+" 天  ·  "+beat.source+"  →  第 "+record.day+" 天":beat.title;
            Trace=Echo?beat.title:"第 "+record.day+" 天  ·  今日行动";
            Kind=beat.cardId ?? "";
            var d=beat.delta ?? new ResourceDelta();
            int[] values={d.energy,d.mood,d.insight,d.relation,d.money,d.ability};
            var all=Enumerable.Range(0,values.Length);
            Axes=all.Where(i=>values[i]>0).ToArray();
            Labels=Axes.Select(i=>Names[i]).ToArray();
            Amounts=Axes.Select(i=>values[i]).ToArray();
            Cost=string.Join("　",all.Where(i=>values[i]<0).Select(i=>Names[i]+" "+values[i]));
            // A cost-only action can still have a real, separately booked star.
            if(Items==0 && beat.stardust>0)
            {
                Axes=new[]{4}; Labels=new[]{"星尘"}; Amounts=new[]{beat.stardust};
            }
        }

        public string Readout(float time)
        {
            if(Items==0) return time>=2.65f?"暂无新增":"";
            string text="";
            int columns=Items>3 || (!Life && Phase==GoalReveal.Finale) ? 2 : (Echo ? 1 : Items);
            for(int i=0;i<Items;i++)
            {
                int amount=Visible(i,time);
                if(amount==0) continue;
                string sign=Life && Phase!=GoalReveal.Finale?" +":" ";
                text+=(i==0?"":i%columns==0?"\n":"　")+Labels[i]+sign+amount;
            }
            return text;
        }

        public float Contact(int i) => Echo ? RecordedEchoStory.ResultContactAt(i, Items) :
            PracticeRewardCinematic.LandingTime + i * PracticeRewardCinematic.ObjectSpacing;
        public float Shown(int i) => Echo ? RecordedEchoStory.ResultShownAt(i, Items) :
            PracticeRewardCinematic.GainTime + i * PracticeRewardCinematic.ObjectSpacing;

        public int Visible(int i, float t)
        {
            float start = Shown(i), end = Contact(i);
            if (t < start) return 0;
            if (t >= end) return Amounts[i];
            float p = Echo ? RecordedEchoStory.CreditProgress(t,start,end) :
                .74f * ImmersiveMotion.Smooth((t-start-.045f)/.275f) +
                .18f * ImmersiveMotion.Smooth((t-start-.31f)/(end-start-.31f));
            return Math.Min(Amounts[i], 1 + (int)Math.Floor((Amounts[i]-1d)*p));
        }
    }
}
