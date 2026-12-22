using Horizon.Game;
using NUnit.Framework;
using UnityEngine;

namespace Horizon.Tests
{
    public sealed class PrizeDrawTests
    {
        private static FeedbackRecord Example() => new FeedbackRecord {
            runNumber=2,day=12,kind=FeedbackKind.Deadline,stardust=3
        };

        [Test]
        public void StopPreservesTheBankAndAnInterruptedChoiceHasOneFreeContinuation()
        {
            var receipt=Example();
            var draw=new PrizeDraw(receipt);
            Assert.IsTrue(draw.Pick(0));
            Assert.AreEqual(1350,draw.Score);
            Assert.IsFalse(draw.Pick(0));
            Assert.IsFalse(draw.Pick(7));
            Assert.IsFalse(draw.Pick(-1));
            draw.Pick(1); draw.Pick(2);
            Assert.AreEqual(2900,draw.Score);
            draw.Pick(3);
            Assert.AreEqual(DrawPhase.Decide,draw.Phase);
            Assert.IsFalse(draw.Pick(4));
            Assert.AreEqual(2900,draw.Score);
            var saved=JsonUtility.FromJson<FeedbackRecord>(JsonUtility.ToJson(receipt));
            var resumed=new PrizeDraw(saved);
            Assert.AreEqual(DrawPhase.Decide,resumed.Phase);
            Assert.IsTrue(resumed.Continue());
            Assert.IsFalse(resumed.Continue());
            Assert.AreEqual(DrawPhase.Select,new PrizeDraw(saved).Phase);
            Assert.IsTrue(resumed.Pick(4));
            Assert.AreEqual(8700,resumed.Score);
            Assert.AreEqual(DrawPhase.Complete,resumed.Phase);
            Assert.IsFalse(resumed.Pick(5));
            draw.Bank();
            Assert.AreEqual(2900,new PrizeDraw(receipt).Score);
            Assert.IsFalse(draw.Continue());
        }

        [Test]
        public void SkipAndReloadCannotDoubleCreditOrChangeBaseEconomy()
        {
            var receipt=Example();
            var wallet=new RewardWallet { stardust=23 };
            var draw=new PrizeDraw(receipt);
            Assert.IsFalse(draw.Credit(receipt,wallet));
            draw.Pick(0); draw.FastFinish();
            Assert.IsTrue(draw.Credit(receipt,wallet));
            Assert.IsFalse(draw.Credit(receipt,wallet));
            var copy=JsonUtility.FromJson<FeedbackRecord>(JsonUtility.ToJson(receipt));
            var replay=new PrizeDraw(copy);
            replay.FastFinish();
            Assert.IsFalse(replay.Credit(copy,wallet));
            Assert.AreEqual(8700,wallet.shine);
            Assert.AreEqual(8700,wallet.bestShine);
            Assert.AreEqual(23,wallet.stardust);
            Assert.AreEqual(3,receipt.stardust);
        }

        [Test]
        public void TwoReadersOfTheSameStopFinishAndOnlyOneCreditsTheWallet()
        {
            var receipt=Example();
            var wallet=new RewardWallet();
            var first=new PrizeDraw(receipt);
            first.Pick(3);
            var restored=new PrizeDraw(receipt);
            Assert.AreEqual(DrawPhase.Decide,restored.Phase);
            first.FastFinish();
            restored.FastFinish();
            Assert.AreEqual(first.Limit,first.Count);
            Assert.AreEqual(first.Score,restored.Score);
            Assert.AreEqual(DrawPhase.Complete,restored.Phase);
            Assert.IsTrue(first.Credit(receipt,wallet));
            Assert.IsFalse(restored.Credit(receipt,wallet));
            Assert.AreEqual(first.Score,wallet.shine);
        }

        [Test]
        public void AHiddenFaceCannotChangeAcrossRestoresAndPickOrderIsMeaningful()
        {
            for(int day=1;day<=30;day++)
            for(int type=0;type<3;type++)
            {
                var seen=new bool[7];
                for(int slot=0;slot<7;slot++)
                {
                    var receipt=new FeedbackRecord {day=day,runNumber=8,kind=(FeedbackKind)type,stardust=6};
                    var d=new PrizeDraw(receipt);
                    d.Pick(slot);
                    Assert.IsFalse(seen[(int)d.Last.Face]);
                    seen[(int)d.Last.Face]=true;
                    var other=new PrizeDraw(JsonUtility.FromJson<FeedbackRecord>(JsonUtility.ToJson(receipt)));
                    Assert.AreEqual(d.Last.Face,other.Last.Face);
                    d.FastFinish(); other.FastFinish();
                    Assert.AreEqual(d.Score,other.Score);
                    Assert.AreEqual(3+type,d.Count);
                    Assert.AreEqual(DrawPhase.Complete,d.Phase);
                }
            }
            var first=new PrizeDraw(Example());
            var second=new PrizeDraw(Example());
            first.Pick(0); first.Pick(2);
            second.Pick(2); second.Pick(0);
            Assert.AreEqual(2700,first.Score);
            Assert.AreEqual(1650,second.Score);
        }

        [Test]
        public void ThreeDepositsLandInOrderAndOnlyTheLastOneCompletesTheCounter()
        {
            var t=new DrawTiming(new PrizeStep(0,PrizeFace.Cascade,300));
            Assert.AreEqual(300,t.Counter(t.Impact+.25f));
            Assert.AreEqual(300,t.Counter(t.Landing));
            Assert.AreEqual(450,t.Counter(t.Contact(1)));
            Assert.AreEqual(750,t.Counter(t.Contact(2)));
            Assert.AreEqual(1350,t.Counter(t.End));
            for(int face=0;face<7;face++)
            {
                var step=new PrizeStep(0,(PrizeFace)face,1270);
                var cue=new DrawTiming(step);
                int previous=step.Before;
                for(float time=0;time<cue.End;time+=1f/30)
                {
                    int current=cue.Counter(time);
                    Assert.That(current,Is.InRange(previous,step.After));
                    previous=current;
                }
                Assert.AreEqual(step.After,cue.Counter(cue.End));
            }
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
