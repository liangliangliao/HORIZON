using System;
using System.Numerics;
using Horizon.Game;
using Horizon.UI;
using NUnit.Framework;

namespace Horizon.Tests
{
    public sealed class JourneySceneTests
    {
        private sealed class Frame : IJourneySurface
        {
            public int body = -1, symbol = -1, stamps;
            public Vector2 feet, projection;
            public bool hasProjection;

            public void Stamp(int cell, Vector2 centre, float width, float height, float radians, uint rgb, float alpha)
            {
                if (cell < 0 || cell >= 64 || height <= 0 || width == 0 || alpha <= 0 || alpha > 1 ||
                    !(Math.Abs(centre.X) < 2000 && Math.Abs(centre.Y) < 2000 && Math.Abs(radians) < 4))
                    Assert.Fail("Invalid journey quad");
                stamps++;
                Vector2 anchor = centre + new Vector2(20 * width, 106 * height) / 256;
                if (cell < 56 && alpha == 1) { body = cell; feet = anchor; }
                if (cell >= 56 && cell <= 58) symbol = cell;
                if (cell == 59) { hasProjection = true; projection = anchor; }
            }
        }

        private static Frame Sample(FutureAim aim, JourneyBeat beat, float time)
        {
            var frame = new Frame();
            JourneyScene.Draw(frame, aim, beat, time);
            Assert.That(frame.body, Is.InRange(0, 55));
            Assert.Less(frame.stamps, 512);
            return frame;
        }

        [Test]
        public void ContinuousWalkingLoopsAtTheSameLedgerPosition()
        {
            Frame At(float t,bool motion=true,int done=5)
            {
                var f=new Frame(); JourneyScene.DrawPlan(f,FutureAim.Connect,done,14,t,false,motion); return f;
            }
            var start=At(0);
            var half=At(JourneyScene.StrideDuration*.24f);
            Assert.That(half.body,Is.InRange(36,55));
            Assert.AreNotEqual(start.body,half.body);
            Assert.Less(Vector2.Distance(start.feet,half.feet),6f);
            Assert.Less(Vector2.Distance(start.feet,At(JourneyScene.LoopDuration).feet),.001f);
            Assert.Less(At(0,false).body,16);
            Assert.Less(At(.33f,true,14).body,16);
            Assert.That(Sample(FutureAim.Unset,JourneyBeat.Idle,.35f).body,Is.InRange(36,55));
        }

        [TestCase(FutureAim.Create, 56)]
        [TestCase(FutureAim.Connect, 57)]
        [TestCase(FutureAim.Breathe, 58)]
        public void ProjectionKeepsFeetPlantedUntilAnActionIsTaken(FutureAim aim, int symbol)
        {
            var rest = Sample(FutureAim.Unset, JourneyBeat.Idle, 0);
            Assert.AreEqual(-1, rest.symbol);
            Assert.AreEqual(27, Sample(aim, JourneyBeat.Cast, JourneyScene.Lift).body);
            for (int i = 0; i <= 60; i++)
                Assert.AreEqual(rest.feet, Sample(aim, JourneyBeat.Cast, i * JourneyScene.CastDuration / 60).feet);
            var target = Sample(aim, JourneyBeat.Idle, 0);
            Assert.AreEqual(symbol, target.symbol);
            Assert.IsTrue(target.hasProjection);
            Assert.AreEqual(rest.feet, Sample(aim, JourneyBeat.Cross, JourneyScene.Brace).feet);
            for (int i = 1; i <= 100; i++)
                Sample(aim, JourneyBeat.Cross, i * JourneyScene.CrossDuration / 100);
            var arrival = Sample(aim, JourneyBeat.Cross, JourneyScene.CrossDuration);
            Assert.Less(Vector2.Distance(target.projection, arrival.feet), 1);
            Assert.IsFalse(arrival.hasProjection);
            var elsewhere = Sample(aim, JourneyBeat.Turn, JourneyScene.CrossDuration);
            Assert.AreEqual(symbol, elsewhere.symbol);
            Assert.IsTrue(elsewhere.hasProjection);
            Assert.Greater(Vector2.Distance(elsewhere.feet, target.projection), 200);
        }

        [TestCase(FutureAim.Create, 14)]
        [TestCase(FutureAim.Connect, 24)]
        [TestCase(FutureAim.Breathe, 7)]
        [TestCase(FutureAim.Create, 1)]
        public void OnlyCompletedStepsMoveTheTravellerAndTheLastStepMeetsTheProjection(FutureAim aim,int total)
        {
            Frame Goal(int done,float t,bool moving)
            {
                var frame=new Frame();
                JourneyScene.DrawPlan(frame,aim,done,total,t,moving);
                Assert.That(frame.body,Is.InRange(0,55));
                return frame;
            }
            var start=Sample(aim,JourneyBeat.Idle,0);
            var previous=Goal(0,0,false);
            Assert.AreEqual(start.feet,previous.feet);
            for(int i=1;i<=total;i++)
            {
                Assert.Less(Vector2.Distance(previous.feet,Goal(i,0,true).feet),.01);
                var halfway=Goal(i,.34f,true);
                Assert.That(halfway.body,Is.InRange(36,55));
                var saved=Goal(i,0,false);
                Assert.Less(Vector2.Distance(saved.feet,start.projection),Vector2.Distance(previous.feet,start.projection));
                Assert.Less(Vector2.Distance(saved.feet,Goal(i,JourneyScene.StepDuration,true).feet),.01);
                previous=saved;
            }
            Assert.Less(Vector2.Distance(start.projection,previous.feet),1);
            Assert.IsFalse(previous.hasProjection);
        }

        [TestCase(FutureAim.Create, "mentor", JourneyBeat.Cross)]
        [TestCase(FutureAim.Connect, "mentor", JourneyBeat.Cross)]
        [TestCase(FutureAim.Breathe, "mentor", JourneyBeat.Turn)]
        [TestCase(FutureAim.Create, "swapdraft", JourneyBeat.Cross)]
        [TestCase(FutureAim.Connect, "swapdraft", JourneyBeat.Cross)]
        [TestCase(FutureAim.Connect, "risk", JourneyBeat.Turn)]
        [TestCase(FutureAim.Connect, "coverwork", JourneyBeat.Cross)]
        [TestCase(FutureAim.Breathe, "quietmorning", JourneyBeat.Cross)]
        [TestCase(FutureAim.Breathe, "rest", JourneyBeat.Cross)]
        [TestCase(FutureAim.Create, "rest", JourneyBeat.Turn)]
        public void AnimationReflectsTheCurrentAimAndTheActualAction(FutureAim aim, string id, JourneyBeat expected)
        {
            Assert.AreEqual(expected, JourneyScene.ForAction(aim, CardCatalog.FindById(id)));
        }
    }
}
