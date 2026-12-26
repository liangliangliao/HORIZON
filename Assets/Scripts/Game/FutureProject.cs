using System;
using System.Collections.Generic;
using System.Linq;

namespace Horizon.Game
{
    // Zero is also the value of an unrecorded intention in a pre-project life.
    public enum FutureAim { Unset, Create, Connect, Breathe }

    public static class FutureProject
    {
        // A follow-up occupies tomorrow's one action. It is never a free reward.
        private static readonly CardSpec Draft = new CardSpec("swapdraft", "互读初稿", CardKind.Growth,
            new ResourceDelta(-1, insight: -1, relation: 1), new ResourceDelta(insight: 1, ability: 1),
            1, "明天 · 批注", "朋友的批注让你看见了另一种写法", true);
        private static readonly CardSpec Shift = new CardSpec("coverwork", "替朋友值班", CardKind.Growth,
            new ResourceDelta(-2, money: 1), new ResourceDelta(mood: 1, relation: 2),
            2, "两天后 · 回信", "朋友写信说，那晚终于有空陪家人了", true);
        private static readonly CardSpec Morning = new CardSpec("quietmorning", "留一个空白早晨", CardKind.Recovery,
            new ResourceDelta(1, 2, money: -1), new ResourceDelta(insight: 2),
            1, "明天 · 思路", "没有排满的早晨给思考留了空位");

        public static CardSpec Find(string id)
        {
            if (id == Draft.Id) return Draft;
            if (id == Shift.Id) return Shift;
            if (id == Morning.Id) return Morning;
            return null;
        }

        public static string Title(FutureAim aim)
        {
            switch (aim)
            {
                case FutureAim.Create: return "我想把想法做成作品";
                case FutureAim.Connect: return "我想和人并肩前行";
                case FutureAim.Breathe: return "我想给生活留些余地";
                default: return "";
            }
        }

        public static string Invitation(FutureAim aim)
        {
            switch (aim)
            {
                case FutureAim.Create: return "从一次练习开始，让别人读到初稿。";
                case FutureAim.Connect: return "主动联系，也为对方腾出时间。";
                case FutureAim.Breathe: return "先停下来，给明早留一段空白。";
                default: return "";
            }
        }

        // The hand for D+1 depends on the intention enacted on D, never on
        // cycling through intentions on D+1. A follow-up cannot renew itself.
        public static CardSpec Opens(FutureAim aim, CardSpec action)
        {
            if (action == null || Find(action.Id) != null) return null;
            if (aim == FutureAim.Create && action.Kind == CardKind.Growth) return Draft;
            if (aim == FutureAim.Connect && action.GivesSupport) return Shift;
            if (aim == FutureAim.Breathe && action.Kind == CardKind.Recovery) return Morning;
            return null;
        }

        public static string Trace(FutureAim aim, CardSpec action, bool lastDay)
        {
            if (action == null || aim == FutureAim.Unset) return "";
            if (action == Draft) return "你读了对方的文字，也让对方看见了未完成的你。";
            if (action == Shift) return "你接下这班工作，朋友可以自己安排今晚。";
            if (action == Morning) return "你推掉一份零工，给自己留出了一个早晨。";
            if (lastDay) return "最后这一天，你把时间给了「" + action.Name + "」。";
            CardSpec opening = Opens(aim, action);
            if (opening == Draft) return "你把初稿拿了出来。明天也许能和人「互读初稿」。";
            if (opening == Shift) return "你问了对方需要什么。明天也许能「替朋友值班」。";
            if (opening == Morning) return "你给明天腾出了时间，可以「留一个空白早晨」。";
            if (aim == FutureAim.Connect) return "今天的时间另有去处，和对方的约定还没开始。";
            if (aim == FutureAim.Breathe) return "今天没有停下来。明天，你还可以重新安排节奏。";
            return action.Kind == CardKind.Recovery ? "今天留给了恢复，作品等下一次动手。" :
                "今天没给作品留时间。明天还可以接着做。";
        }

        public static string Reflection(IList<ActionRecord> actions)
        {
            var recorded = actions.Where(a => a.aim != FutureAim.Unset).ToList();
            if (recorded.Count == 0) return "";
            var last = recorded.Last();
            string start = "最初，" + Title(recorded.First().aim) + "。";
            if (last.aim != recorded.First().aim) start += "后来，" + Title(last.aim) + "。";
            var followed = recorded.Where(a => Find(a.cardId) != null).Select(a => a.cardName).Distinct();
            return start + "\n" + (followed.Any() ? "我真的去做了这些事 · " + string.Join("、", followed) :
                "我从「" + recorded.First().cardName + "」走到「" + last.cardName + "」。");
        }
    }

    public sealed partial class GameSession
    {
        public FutureAim Aim { get; private set; }

        public bool TrySetAim(FutureAim aim)
        {
            if (aim == FutureAim.Unset || !Enum.IsDefined(typeof(FutureAim), aim) || HasChosen ||
                CompletedRun != null || CanPredict || HasPredictionReview || ChapterNeedsChoice || InExecutionMode) return false;
            Aim = aim;
            return true;
        }

        public CardSpec FollowUp
        {
            get
            {
                ActionRecord source = Actions.FindLast(a => a.day == Day - 1);
                if (source == null || source.aim == FutureAim.Unset) return null;
                CardSpec next = FutureProject.Opens(source.aim, CardCatalog.FindById(source.cardId));
                return SocialUnavailableToday && next != null && next.GivesSupport ? null : next;
            }
        }
    }
}
