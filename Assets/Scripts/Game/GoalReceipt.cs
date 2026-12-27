using System;
using System.Linq;

namespace Horizon.Game
{
    // Reconstructed from the recorded prefix, so a replay is independent of later steps.
    public sealed class GoalReceipt
    {
        public readonly GoalReveal Phase;
        public readonly string Title, Trace, Kind;
        public readonly string[] Labels;
        public readonly string[] Relics;
        public readonly int[] Amounts;
        public readonly int Index;
        public bool Echo => Phase != GoalReveal.Immediate;
        public int Items => Amounts.Length;
        public float Duration => Echo ? RecordedEchoStory.DurationFor(Items) : PracticeRewardCinematic.Duration;
        public float Seed => (Index + 1) * .381966f % 1;

        public GoalReceipt(GoalPlan plan, int index, GoalReveal phase)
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
