using Horizon.Game;
using NUnit.Framework;
using System.Linq;

namespace Horizon.Tests
{
    public sealed class PrizeDrawTests
    {
        [TestCase("dinner",RevealMotif.Toast)]
        [TestCase("smalljob",RevealMotif.Dispatch)]
        [TestCase("jog",RevealMotif.Finish)]
        [TestCase("study",RevealMotif.Pages)]
        [TestCase("tidy",RevealMotif.Room)]
        [TestCase("shortstudy",RevealMotif.Pages)]
        [TestCase("walk",RevealMotif.Route)]
        public void DatedReceiptKeepsTheOriginalActionAndHidesUnknownSources(string id,RevealMotif expected)
        {
            var action=new ActionRecord {cardId=id,nodeId="source",actualNow=new ResourceDelta(energy:1)};
            var film=new PracticeRewardCinematic(action);
            Assert.AreEqual(expected,film.Theme.Motif);
            var receipt=new RewardReceipt {sourceDay=1,sourceCardId=id,action="old title"};
            Assert.AreEqual(expected,RevealTheme.FromReceipt(receipt.Copy()).Motif);
            receipt.sourceCardId=null;
            receipt.action=CardCatalog.FindById(id).Name;
            Assert.AreEqual(expected,RevealTheme.FromReceipt(receipt).Motif);
            receipt.sourceDay=0;
            Assert.AreEqual(RevealMotif.Trace,RevealTheme.FromReceipt(receipt).Motif);
        }

        [Test]
        public void EveryPracticeScriptHasAnIdentifiableReturn()
        {
            foreach(string id in PracticeFilms.Ids)
            {
                var theme=RevealTheme.For(id);
                Assert.AreEqual(id,theme.CardId);
                Assert.AreNotEqual(RevealMotif.Trace,theme.Motif);
                Assert.AreNotEqual(theme.Today,theme.Later);
                Assert.IsNotEmpty(theme.Third);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EightCrestsGatherThenFreezeAndClear(bool echo)
        {
            float last=-1, previousGap=10, strength=0, previousCharge=0;
            for(int i=0;i<RevealRhythm.Count;i++)
            {
                float at=RevealRhythm.At(i,echo);
                Assert.That(at,Is.GreaterThan(last).And.LessThan(RevealRhythm.Hold(echo)));
                if(i>0) Assert.LessOrEqual(at-last,previousGap+.001f);
                if(i>0) previousGap=at-last;
                float pulse=RevealRhythm.Peak(at,echo);
                Assert.Greater(pulse,strength);
                if(i<3) Assert.Less(RevealRhythm.Peak(at+(i==2?.25f:.55f),echo),pulse);
                float charge=RevealRhythm.Charge(at,echo);
                Assert.Greater(charge,previousCharge);
                previousCharge=charge;
                last=at; strength=pulse;
            }
            float held=RevealRhythm.Hold(echo), hit=RevealRhythm.Impact(echo);
            Assert.AreEqual(0,RevealRhythm.Peak(held,echo));
            Assert.AreEqual(RevealRhythm.Charge(held,echo),RevealRhythm.Charge(hit-.01f,echo));
            Assert.AreEqual(0,RevealRhythm.Charge(hit,echo));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LongerApproachHasRecoilThenAStableSilentDetail(bool echo)
        {
            float impact=RevealRhythm.Impact(echo), hold=RevealRhythm.Hold(echo);
            Assert.That(impact,Is.EqualTo(echo?8f:7.2f).Within(.001f));
            Assert.That(impact-hold,Is.EqualTo(.4f).Within(.001f));
            Assert.AreEqual(8,RevealRhythm.Count);
            float third=RevealRhythm.At(2,echo), retreat=third+.58f;
            Assert.That(RevealRhythm.Charge(retreat,echo),Is.LessThan(.45f*RevealRhythm.Charge(third,echo)));
            Assert.That(RevealRhythm.Charge(RevealRhythm.At(3,echo),echo),Is.GreaterThan(RevealRhythm.Charge(third,echo)));
            Assert.That(RevealRhythm.Step(5,echo),Is.EqualTo(RevealRhythm.At(7,echo)));
            Assert.AreEqual(0,RevealRhythm.CloseUp(retreat,echo));
            Assert.That(RevealRhythm.CloseUp(hold-.46f,echo),Is.GreaterThan(.8f));
            for(int i=0;i<10;i++)
            {
                float t=hold+i*.039f;
                Assert.AreEqual(1,RevealRhythm.CloseUp(t,echo));
                var prize=new PrizeFlight(t,echo,5,false);
                Assert.AreEqual(0,prize.Gains);
                Assert.AreEqual(0,prize.Beat);
                Assert.AreEqual(hold,prize.Time);
            }
            Assert.AreEqual(0,RevealRhythm.CloseUp(impact+.41f,echo));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FirstAnswerAndReceiptUseDifferentCues(bool echo)
        {
            float hit=RevealRhythm.Impact(echo);
            float first=echo?RecordedEchoStory.RevealAt:PracticeRewardCinematic.GainTime;
            float second=echo?RecordedEchoStory.ResultShownAt(1,2):first+PracticeRewardCinematic.ObjectSpacing;
            var held=new PrizeFlight(hit-.04f,echo,2,false);
            Assert.AreEqual(0,held.Gains);
            Assert.AreEqual(0,held.Title);
            Assert.AreEqual(RevealRhythm.Hold(echo),held.Time);
            var count=new PrizeFlight(hit+.18f,echo,2,false);
            Assert.AreEqual(2,count.Gains);
            Assert.AreEqual(1,count.Title);
            Assert.AreEqual(0,count.ScorePulse);
            Assert.AreEqual(0,new PrizeFlight(first,echo,2,false).Title);
            Assert.Greater(new PrizeFlight(second+.075f,echo,2,false).ScorePulse,.98f);
            Assert.AreEqual(0,new PrizeFlight(second+.075f,echo,0,false).ScorePulse);
            Assert.AreEqual(0,new PrizeFlight(second+.075f,echo,2,true).ScorePulse);
        }

        [Test]
        public void DinnerCountDoesNotTreatAnExpenseAsAnotherGain()
        {
            var receipt=new PracticeRewardCinematic(new ActionRecord {
                nodeId="now",cardId="dinner",actualNow=PracticeReward.FromTicks(new[]{432,270,108,-540,540,0})});
            Assert.AreEqual(4,receipt.GainCount);
            Assert.IsEmpty(receipt.Changes(PracticeRewardCinematic.GainTime-.01f,true,false));
            Assert.That(receipt.Changes(PracticeRewardCinematic.Duration,true,false),Does.Contain("关系 +0.0540"));
        }

        [Test]
        public void OutcomeCannotLeakThroughTheBuildUpOrPreview()
        {
            var record=new ActionRecord {cardId="study",nodeId="a",actualNow=new ResourceDelta(),
                echoDay=4,later=PracticeReward.FromTicks(new[]{0,0,1492,0,0,0})};
            Assert.That(PracticeReward.EchoReceipt(record,12),Does.Contain("专注↑").And.Not.Contain("1492"));
            var empty=new PracticeRewardCinematic(record);
            record.actualNow=new ResourceDelta(energy:2);
            record.practiceBudget=4700;
            var big=new PracticeRewardCinematic(record);
            for(int i=0;i<144;i++)
            {
                float t=i/30f;
                Assert.AreEqual(empty.Sample(t,false).Charge,big.Sample(t,false).Charge);
                Assert.IsEmpty(big.Changes(t,true,false));
            }
            Assert.AreEqual(0,empty.Sample(PracticeRewardCinematic.ReleaseTime,false).Release.Flash);
            Assert.AreEqual(1,big.Sample(PracticeRewardCinematic.ReleaseTime,false).Release.Flash);
        }

        [TestCase(0)]
        [TestCase(-4)]
        public void KnownEchoWithoutGainReturnsToTheActionWithoutAJackpot(int amount)
        {
            var e=new DomainEvent {id="day4",kind=DomainEventKind.TimeEcho,tier=RewardTier.Major,day=4,
                receipt=new RewardReceipt {sourceDay=1,action="整理房间",sourceCardId="tidy",resourcesRecorded=true,
                    resources=PracticeReward.FromTicks(new[]{amount,0,0,0,0,0})}};
            var plan=RewardDirector.Direct(e);
            Assert.IsTrue(plan.RecordedEcho);
            Assert.IsFalse(plan.Cues.Any(c=>c.Phase==CinematicPhase.Jackpot));
            Assert.AreEqual(0,new CinematicEnergy(plan).Sample(RecordedEchoStory.ImpactAt).Release.Flash);
            Assert.IsFalse(plan.Outcome.SampleRecordedEcho(2,RecordedEchoStory.RevealAt,10,11,false).Visible);
            Assert.AreEqual("本次暂无新增",plan.Outcome.SampleRecordedEcho(RecordedEchoStory.RevealAt+.20f,RecordedEchoStory.RevealAt,RecordedEchoStory.SettleFor(0),plan.Duration,false).Copy);
        }

        [TestCase("tidy",1)]
        [TestCase("study",2)]
        [TestCase("jog",1)]
        public void PairedActionConservesBudgetAndExistingSaves(string id,int delay)
        {
            var original=CardCatalog.FindById(id);
            var draft=new PracticeTake {cardId=id,day=1,difficulty=2,routes="AB",settleOnDueDay=true};
            Assert.AreSame(original,PracticeReward.ForAction(original,1,12,draft));
            draft.pairedReveal=true;
            var card=PracticeReward.ForAction(original,1,12,draft);
            Assert.AreEqual(delay,card.Delay);
            int budget=PracticeReward.Draw(17,2,draft);
            PracticeReward.Allocate(draft,budget,card.Now,card.Later,out var today,out var later);
            Assert.That(today.ticks.Any(x=>x>0) && later.ticks.Any(x=>x>0));
            Assert.AreEqual(budget,today.ticks.Concat(later.ticks).Sum(x=>System.Math.Abs(x)));
            if(id=="tidy") Assert.AreEqual(0,PracticeReward.ForAction(original,12,12,draft).Delay);
        }

        [Test]
        public void LegacyDefaultsAndAccessibilityCapsOverrideHighIntensity()
        {
            var p=new PlayerPreferences();
            var t=new DrawTuning(p);
            Assert.AreEqual(1,t.Light,.0001);
            Assert.AreEqual(1,t.Volume,.0001);
            p.drawPower=60; p.drawGlow=60; p.drawSparks=60; p.drawKick=60;
            p.batterySaver=true;
            t=new DrawTuning(p);
            Assert.That(t.Sparks,Is.LessThanOrEqualTo(.4f));
            Assert.That(t.Light,Is.LessThanOrEqualTo(.75f));
            p.sound=false; p.reducedMotion=true;
            t=new DrawTuning(p);
            Assert.AreEqual(0,t.Light+t.Sparks+t.Kick+t.Volume);
            Assert.AreEqual(1,t.CueLevel,.0001,"A silent monitor must retain the editor cue track.");
            p.drawVolume=-100;
            Assert.AreEqual(0,new DrawTuning(p).CueLevel);
            p.drawVolume=0;
            p.reducedMotion=false; p.drawPower=-100; p.sound=true;
            t=new DrawTuning(p);
            Assert.AreEqual(0,t.Light+t.Sparks+t.Kick);
            Assert.AreEqual(1,t.Volume,.0001);
        }
    }
}
