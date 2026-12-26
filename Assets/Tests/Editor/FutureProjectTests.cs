using System;
using System.Collections.Generic;
using System.Linq;
using Horizon.Game;
using NUnit.Framework;
using UnityEngine;

namespace Horizon.Tests
{
    public sealed class FutureProjectTests
    {
        private static GameSession Resume(GameSession life)
        {
            return GameSession.Restore(JsonUtility.FromJson<RunSnapshot>(JsonUtility.ToJson(life.Snapshot())));
        }

        [Test]
        public void ProjectingAndRevisingDoesNotPlaySpendOrDeal()
        {
            var life = new GameSession(1, 15);
            string before = JsonUtility.ToJson(life.Snapshot());
            Assert.IsFalse(life.TrySetAim((FutureAim)99));
            Assert.IsTrue(life.TrySetAim(FutureAim.Connect));
            Assert.IsTrue(life.TrySetAim(FutureAim.Create));
            var projected = Resume(life);
            Assert.AreEqual(FutureAim.Create, projected.Aim);
            RunSnapshot snapshot = life.Snapshot();
            snapshot.aim = FutureAim.Unset;
            Assert.AreEqual(before, JsonUtility.ToJson(snapshot));
            projected.Choose("rest");
            Assert.IsFalse(projected.TrySetAim(FutureAim.Breathe));
            Assert.AreEqual(FutureAim.Create, projected.Actions.Single().aim);
            projected.Advance();
            Assert.IsNull(projected.FollowUp, "An intention alone does not create a draft.");
            Assert.AreEqual(3, projected.Hand.Length);
            Assert.IsFalse(projected.CanPlay(CardCatalog.FindById("swapdraft")));
        }

        [Test]
        public void AskingForAdviceInTheSameSituationCanLeadToDifferentTomorrows()
        {
            var life = GameSession.StartMasterLife(2, 6, RunMode.Quick);
            while (life.Day < 8)
            {
                if (life.CanPredict) life.SkipPrediction();
                var action = life.Hand[life.Day % 2 == 1 ? 2 : 1];
                life.Choose(life.CanPlay(action) ? action.Id : life.Hand[2].Id);
                if (life.NeedsStation) life.VisitStation();
                life.Advance();
            }
            if (life.CanPredict) life.SkipPrediction();
            var other = Resume(life);
            Assert.IsTrue(life.TrySetAim(FutureAim.Create));
            Assert.IsTrue(other.TrySetAim(FutureAim.Connect));
            life.Choose("mentor");
            other.Choose("mentor");
            Assert.AreEqual(life.Energy, other.Energy);
            Assert.AreEqual(life.Money, other.Money);
            life.Advance();
            other.Advance();
            Assert.AreEqual("swapdraft", life.FollowUp.Id);
            Assert.AreEqual("coverwork", other.FollowUp.Id);
            CollectionAssert.AreEqual(life.Hand.Take(3).Select(c => c.Id), other.Hand.Take(3).Select(c => c.Id));
        }

        [TestCase(FutureAim.Create, "practice", "swapdraft")]
        [TestCase(FutureAim.Breathe, "rest", "quietmorning")]
        [TestCase(FutureAim.Connect, "friend", "coverwork")]
        public void YesterdayOpensExactlyOneDayAndTheContinuationHasARealCostAndCause(FutureAim aim, string id, string next)
        {
            var life = new GameSession(1, 15);
            if (id == "friend") { life.Choose("rest"); life.Advance(); }
            Assert.IsTrue(life.TrySetAim(aim));
            var origin = life.Choose(id);
            life = Resume(life);
            life.Advance();
            life = Resume(life);
            Assert.AreEqual(next, life.FollowUp.Id);
            Assert.AreEqual(4, life.Hand.Length);
            Assert.IsTrue(life.TrySetAim(aim == FutureAim.Create ? FutureAim.Connect : FutureAim.Create));
            Assert.AreEqual(next, life.FollowUp.Id, "Revising a project cannot reroll yesterday.");
            var declined = Resume(life);
            declined.Choose(declined.Hand[0].Id);
            declined.Advance();
            Assert.IsNull(declined.FollowUp);
            Assert.IsFalse(declined.CanPlay(CardCatalog.FindById(next)));
            life.LockDecision(next);
            Assert.IsFalse(life.TrySetAim(FutureAim.Breathe));
            life = Resume(life);
            for (int i = 0; i < 4; i++) life.ExecuteDecisionStep();
            var action = life.Choose(next);
            CollectionAssert.Contains(action.parentNodeIds, origin.nodeId);
            Assert.IsTrue(life.CausalPath(action.nodeId).Any(x => x.id == origin.nodeId));
            Assert.IsTrue(action.actualNow.energy < 0 || action.actualNow.money < 0);
            Assert.Throws<InvalidOperationException>(() => life.Choose(next));
            life.Advance();
            Assert.IsNull(life.FollowUp, "A follow-up cannot generate itself.");
        }

        [Test]
        public void OldLivesAndUnavailableInvitationsDoNotGrowPhantomOpportunities()
        {
            var old = new GameSession(1, 15, 4);
            old.Choose("practice"); old.Advance();
            Assert.AreEqual(3, Resume(old).Hand.Length);
            var life = new GameSession(1, 15);
            life.TrySetAim(FutureAim.Create); life.Choose("practice"); life.Advance();
            var saved = life.Snapshot(); saved.socialUnavailableToday = true;
            var unavailable = GameSession.Restore(saved);
            Assert.IsNull(unavailable.FollowUp);
            Assert.IsTrue(unavailable.CanPlay(unavailable.Hand[2]));
        }

        [TestCase(RunMode.Quick)]
        [TestCase(RunMode.ThirtyDays)]
        [TestCase(RunMode.LongRun)]
        public void ReplayRestoresIntentAndChangingYesterdayRemovesItsOpportunity(RunMode mode)
        {
            var life = GameSession.StartMasterLife(1, 15, mode);
            while (life.CompletedRun == null)
            {
                while (life.HasPredictionReview) life.MarkPredictionReviewed();
                if (life.CanPredict) life.SkipPrediction();
                life.TrySetAim(life.Day == 1 ? FutureAim.Create : FutureAim.Breathe);
                var next = life.FollowUp;
                life.Choose(life.Day == 1 ? "practice" : next != null && life.CanPlay(next) ? next.Id : life.Hand[2].Id);
                if (life.NeedsStation) life.VisitStation();
                if (life.CompletedRun == null) life.Advance();
            }
            RunRecord original = life.CompletedRun;
            Assert.AreEqual("swapdraft", original.actions[1].cardId);
            RunRecord replay = GameSession.ReplayChoices(original, new Dictionary<int, string>());
            Assert.IsNotNull(replay);
            CollectionAssert.AreEqual(original.actions.Select(a => a.aim), replay.actions.Select(a => a.aim));
            CollectionAssert.AreEqual(original.actions.Select(a => a.cardId), replay.actions.Select(a => a.cardId));
            Assert.AreEqual(original.finalAbility, replay.finalAbility);
            Assert.AreEqual(original.finalMoney, replay.finalMoney);
            RunRecord alternate = GameSession.ReplayChoices(original, new Dictionary<int, string> { { 1, "rest" } });
            Assert.IsNotNull(alternate);
            Assert.AreNotEqual("swapdraft", alternate.actions[1].cardId);
            Assert.AreEqual("swapdraft", original.actions[1].cardId);
        }
    }
}
