using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Horizon.Game;
using NUnit.Framework;
using UnityEngine;

namespace Horizon.Tests
{
    public sealed class GoalPlanTests
    {
        public static string Asset(string name) => File.ReadAllText(Path.Combine("Assets","Resources","Goal"+name+".json"));

        public static GoalPlan Example(string name) => GoalPlanner.Parse(
            GoalPlanner.Request(name,"从零开始","先做，再复盘"),Asset(name),"本地模板");

        [TestCase("Accounting",14)]
        [TestCase("Testing",14)]
        [TestCase("General",7)]
        public void EveryActionHasConcreteEvidenceAndAShootingScript(string name,int count)
        {
            var library=GoalFilms.Read(Asset("Films"));
            var plan=Example(name);
            Assert.AreEqual(count,plan.steps.Count);
            Assert.AreEqual(24,library.scenes.Select(s=>s.name).Distinct().Count());
            foreach(var step in plan.steps)
            {
                var film=library.Find(step.task.kind);
                Assert.AreEqual(film.first,film.Beat(0));
                Assert.AreEqual(film.second,film.Beat(.5f));
                Assert.AreEqual(film.third,film.Beat(1));
                Assert.Greater(step.task.proof.Length,4);
            }
        }

        [Test]
        public void LifeFilmsUseOnlyCreditedResourcesInTheCurrentAxisOrder()
        {
            var record=new FeedbackRecord { kind=FeedbackKind.Echoes, day=4 };
            record.beats.Add(new FeedbackBeat { cardId="study", sourceDay=1, source="自习",
                delta=new ResourceDelta(-1,0,2,3,4,-2), stardust=1 });
            Assert.AreEqual(0,record.DrawCount,"A legacy receipt does not enqueue a film.");
            record.showDraw=true;
            var draw=new RevealReceipt(record,0);
            Assert.IsTrue(draw.Echo && draw.Life);
            Assert.AreEqual("study",draw.Kind);
            CollectionAssert.AreEqual(new[]{2,3,4},draw.Axes);
            CollectionAssert.AreEqual(new[]{"专注","关系","金钱"},draw.Labels);
            CollectionAssert.AreEqual(new[]{2,3,4},draw.Amounts);
            Assert.That(draw.Cost,Does.Contain("精力 -1").And.Contain("能力 -2"));
            Assert.That(draw.Readout(draw.Contact(0)),Does.Contain("专注 +2").And.Not.Contain("关系"));
            Assert.That(draw.Readout(draw.Duration),Does.Contain("金钱 +4"));
            Assert.AreEqual(0,record.drawsSeen);
            record.beats[0].delta=new ResourceDelta(-2);
            CollectionAssert.AreEqual(new[]{"星尘"},new RevealReceipt(record,0).Labels);
            record.beats[0].stardust=0;
            Assert.AreEqual("暂无新增",new RevealReceipt(record,0).Readout(draw.Duration));
        }

        [Test]
        public void DeadlineReplaysTheLastActionBeforeTheRecordedFinale()
        {
            var record=new FeedbackRecord { showDraw=true,kind=FeedbackKind.Deadline,runNumber=2,day=12,stardust=14 };
            var run=new RunRecord { number=2,boss=new BossResult { passed=1 } };
            run.actions.Add(new ActionRecord());
            record.beats.Add(new FeedbackBeat { cardId="jog",delta=new ResourceDelta(1) });
            Assert.AreEqual(2,record.DrawCount);
            Assert.AreEqual(GoalReveal.Immediate,new RevealReceipt(record,0,run).Phase);
            var end=new RevealReceipt(record,1,run);
            Assert.AreEqual(GoalReveal.Finale,end.Phase);
            CollectionAssert.AreEqual(new[]{1,1,14},end.Amounts);
            Assert.AreEqual(0,record.drawsSeen);
            Assert.Throws<ArgumentException>(()=>new RevealReceipt(record,1,new RunRecord { number=1 }));
        }

        [Test]
        public void TwoPlansResumeIndependentlyAndCannotCommitAnotherGoalsEvidence()
        {
            var archive=new ArchiveData();
            var a=Example("Testing"); var b=Example("Accounting"); var goals=archive.goals;
            Assert.True(goals.Adopt(a));
            Assert.False(goals.Adopt(a));
            var step=a.Next;
            Assert.False(goals.Record(step,"想做",DateTime.Today));
            Assert.True(goals.Start(step));
            step.note="写到一半";
            Assert.True(goals.Adopt(b));
            Assert.False(goals.Record(step,"串目标",DateTime.Today));
            Assert.True(goals.Start(b.Next));
            Assert.False(goals.Record(b.Next,"  ",DateTime.Today));
            Assert.True(goals.Record(b.Next,"已核实专业代码",DateTime.Today));
            Assert.False(goals.Select(a.id));
            Assert.False(goals.Record(b.steps[0],"重复",DateTime.Today));
            Assert.False(b.Rewrite(0,b.steps[1].task));
            Assert.True(ArchiveStore.TryDecode(ArchiveStore.Encode(archive),out var copy,out _));
            goals=copy.goals;
            Assert.AreEqual(GoalReveal.Immediate,goals.pending);
            Assert.AreEqual(1,goals.Selected.Count);
            Assert.True(goals.Acknowledge(goals.Selected,GoalReveal.Immediate));
            Assert.False(goals.Acknowledge(goals.Selected,GoalReveal.Immediate));
            Assert.True(goals.Select(a.id));
            Assert.AreEqual("写到一半",goals.Selected.Next.note);
            Assert.True(goals.Selected.Next.started);
            Assert.AreEqual(0,goals.Selected.Count);
        }

        [Test]
        public void SettlementAndReplayAreIndependentOfMovieTime()
        {
            var plan=Example("General"); var g=new GoalPortfolio();
            g.Adopt(plan);
            for(int i=0;i<plan.steps.Count;i++)
            {
                var step=plan.Next;
                Assert.True(g.Start(step));
                Assert.True(g.Record(step,"第 "+i+" 份记录",new DateTime(2026,1,1).AddDays(i)));
                var receipt=new GoalReceipt(plan,i,g.pending);
                Assert.AreEqual(0,receipt.Visible(0,0));
                Assert.AreEqual(1,receipt.Visible(0,receipt.Contact(0)));
                g.Acknowledge(plan,g.pending);
                if(i==0) Assert.AreEqual(GoalReveal.None,g.pending);
                else
                {
                    var echo=new GoalReceipt(plan,i,g.pending);
                    Assert.AreEqual(plan.Complete?GoalReveal.Finale:GoalReveal.Echo,g.pending);
                    Assert.AreEqual(echo.Items,echo.Relics.Length);
                    if(plan.Complete) CollectionAssert.AreEqual(new[]{"project","practice","commit"},echo.Relics);
                    else Assert.AreEqual(plan.steps[i-1].task.kind,echo.Relics.Single());
                    if (!plan.Complete) Assert.AreEqual(plan.steps[i-1].evidence,echo.Trace);
                    else CollectionAssert.AreEqual(new[]{7,7,7},echo.Amounts);
                    for(int j=0;j<echo.Items;j++)
                    {
                        Assert.AreEqual(0,echo.Visible(j,echo.Shown(j)-.01f));
                        Assert.AreEqual(echo.Amounts[j],echo.Visible(j,echo.Contact(j)));
                        Assert.Less(echo.Contact(j),echo.Duration);
                    }
                    g.Acknowledge(plan,g.pending);
                }
            }
            var before=JsonUtility.ToJson(g);
            var replay=new GoalReceipt(plan,1,GoalReveal.Echo);
            Assert.AreEqual(2,replay.Visible(0,99));
            Assert.IsFalse(g.Start(plan.steps[0]));
            Assert.AreEqual(before,JsonUtility.ToJson(g));
        }

        [Test]
        public void PostImpactTracksRetainTheOriginalRevealAndLandingIntervals()
        {
            Assert.That(EnergyRelease.SampleScenic(0,1).Flash,Is.EqualTo(1));
            Assert.Greater(EnergyRelease.SampleRecordedEcho(0).Flash,.8f);
            Assert.AreEqual(2.65f,PracticeRewardCinematic.GainTime,.0001f);
            Assert.AreEqual(2.69f,RecordedEchoStory.RevealAt,.0001f);
            Assert.AreEqual(6.38f,RecordedEchoStory.ResultContactAt(1,2),.0001f);
            Assert.AreEqual(1,new PrizeFlight(.3f,false,1,false).Title);
            Assert.AreEqual(0,new PrizeFlight(.3f,true,3,true).Title);
            Assert.Greater(new PrizeFlight(3.82f,true,3,false).ScorePulse,.25f);
        }

        private sealed class Fake : IAITransport
        {
            public AIRequest last;
            public AIResponse result;
            public Task<AIResponse> Send(AIRequest request,CancellationToken token)
            { last=request;return Task.FromResult(result); }
        }

        [TestCase(false,7.20f,1.25f,2.51f,3.67f)]
        [TestCase(true,8f,1.81f,2.98f,4.15f)]
        public void FirstThreeContactsRecoilThenAccelerateWithoutShowingResults(
            bool echo,float impact,float a,float b,float c)
        {
            Assert.AreEqual(impact,RevealRhythm.Impact(echo));
            int i=0;
            foreach(float at in new[]{a,b,c}) Assert.AreEqual(at,RevealRhythm.At(i++,echo),.0001);
            Assert.AreEqual(1,RevealRhythm.Breath(c+.58f,echo),.001);
            Assert.Less(RevealRhythm.Charge(c+.58f,echo),RevealRhythm.Charge(c,echo)*.5f);
            float interval=2;
            for(i=3;i<8;i++)
            {
                float at=RevealRhythm.At(i,echo);
                Assert.Less(at-RevealRhythm.At(i-1,echo),interval);
                interval=at-RevealRhythm.At(i-1,echo);
                Assert.Greater(RevealRhythm.Peak(at,echo),.5f);
            }
            for(i=0;i<impact*100;i++)
            {
                var moment=new RevealMoment(i*.01f,echo);
                var score=new PrizeFlight(moment,6,false);
                Assert.AreEqual(0,score.Gains);
                Assert.AreEqual(0,score.Title);
                Assert.AreEqual(0,score.ScorePulse);
                Assert.AreEqual(0,EnergyRelease.SampleScenic(moment.Age,1).Flash);
                Assert.AreEqual(0,EnergyRelease.SampleRecordedEcho(moment.Age).Fire);
            }
            Assert.Greater(new PrizeFlight(new RevealMoment(impact+.15f,echo),2,false).Title,.99f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FocusIsRateLimitedAndCannotMoveThePauseOrTheImpact(bool echo)
        {
            float impact=RevealRhythm.Impact(echo);
            Assert.False(new RevealMoment(.35f,echo).CanFocus(-10));
            Assert.False(new RevealMoment(1.59f,echo).CanFocus(1));
            Assert.True(new RevealMoment(1.61f,echo).CanFocus(1));
            var tap=new RevealMoment(1.15f,echo,1);
            Assert.Greater(tap.Charge,new RevealMoment(1.15f,echo).Charge);
            Assert.AreEqual(1,tap.Focus,.001f);
            var pause=new RevealMoment(impact-.39f,echo,impact-.6f);
            var last=new RevealMoment(impact-.001f,echo,impact-.6f);
            Assert.True(pause.Held && last.Held);
            Assert.False(last.CanFocus(-10));
            Assert.AreEqual(0,last.Focus);
            Assert.AreEqual(0,last.Beat);
            Assert.AreEqual(pause.Pose,last.Pose);
            Assert.AreEqual(pause.Charge,last.Charge);
            Assert.AreEqual(pause.Load,last.Load);
            Assert.AreEqual(1,last.Close);
            var strike=new RevealMoment(impact,echo);
            Assert.False(strike.Gathering || strike.Held);
            Assert.AreEqual(0,strike.Age);
            Assert.AreEqual(0,strike.Charge);
        }

        [TestCase(false,"Today")]
        [TestCase(true,"Return")]
        public void OriginalAirAndContactEffectsStopForTheWholeSilentCloseUp(bool echo,string clip)
        {
            var data=File.ReadAllBytes(Path.Combine("Assets","Resources","Reveal"+clip+".bytes"));
            var samples=RevealSoundtrack.Gather(echo,RevealSoundtrack.Decode(data));
            int hold=RevealSoundtrack.SampleAt(RevealRhythm.Hold(echo));
            Assert.AreEqual(8820,samples.Length-hold);
            Assert.IsTrue(samples.Skip(hold).All(v=>v==0));
            Assert.IsTrue(samples.All(v=>Math.Abs(v)<1));
            for(int i=0;i<8;i++)
            {
                int hit=RevealSoundtrack.SampleAt(RevealRhythm.At(i,echo));
                Assert.Greater(samples.Skip(hit).Take(1000).Max(v=>Math.Abs(v)),.035f);
            }
        }

        [TestCase(AIProvider.AzureOpenAI,AIConnection.Direct)]
        [TestCase(AIProvider.DeepSeek,AIConnection.Direct)]
        [TestCase(AIProvider.DeepSeek,AIConnection.Gateway)]
        public async Task EditableBriefProducesAnUnadoptedUncreditedPlan(AIProvider provider,AIConnection connection)
        {
            var ai=new AISettings{provider=provider,connection=connection,gatewayEndpoint="https://example.org",
                azureEndpoint="https://example.openai.azure.com",azureDeployment="test",azureAccessMode=AzureAccessMode.AzureOpenAI};
            string body=Asset("Testing").Replace("\"steps\":","\"reward\":700,\"steps\":").Replace("\"stage\":","\"evidence\":\"fake\",\"stage\":");
            if(connection==AIConnection.Direct)
                body="{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"content\":\""+
                    body.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\r","")+"\"}}]}";
            var fake=new Fake { result=new AIResponse(200,body) };
            string preference=new string('x',600)+" only-weekends";
            var draft=await new OnlineContentAdapter(ai,"secret-test-key",fake).Plan("QA","zero",preference,CancellationToken.None);
            Assert.That(fake.last.Body,Does.Contain("only-weekends").And.Contain("zero").And.Not.Contain("secret-test-key"));
            if(connection==AIConnection.Direct) Assert.That(fake.last.Body,Does.Contain("6000"));
            Assert.AreEqual(0,draft.Count); Assert.AreEqual(preference,draft.prompt);
            Assert.IsTrue(draft.Valid);
            Assert.That(JsonUtility.ToJson(draft),Does.Not.Contain("secret-test-key"));
        }

        [TestCase(false,false)]
        [TestCase(false,true)]
        [TestCase(true,false)]
        [TestCase(true,true)]
        public void DrawPreferencesControlPlaybackOnly(bool muteToday,bool muteEcho)
        {
            var prefs=new PlayerPreferences{skipImmediate=muteToday,skipEcho=muteEcho};
            var goals=new GoalPortfolio();
            var p=Example("General");
            Assert.True(goals.Adopt(p));
            for(int i=0;i<p.steps.Count;i++)
            {
                var step=p.Next;
                Assert.True(goals.Start(step));
                Assert.True(goals.Record(step,"记录 "+i,DateTime.Today));
                var seen=new System.Collections.Generic.List<GoalReveal>();
                do
                {
                    goals.SkipMuted(prefs);
                    if(goals.pending==GoalReveal.None) break;
                    seen.Add(goals.pending);
                    Assert.True(goals.Acknowledge(p,goals.pending));
                } while(goals.pending!=GoalReveal.None);
                Assert.AreEqual(!muteToday,seen.Contains(GoalReveal.Immediate));
                Assert.AreEqual(i>0 && !p.Complete && !muteEcho,seen.Contains(GoalReveal.Echo));
                Assert.AreEqual(p.Complete && !muteEcho,seen.Contains(GoalReveal.Finale));
                Assert.AreEqual(i+1,p.Count);
            }
            var day=new FeedbackRecord{kind=FeedbackKind.Deadline,showDraw=true,stardust=31};
            day.beats.Add(new FeedbackBeat());
            day.SkipMuted(prefs);
            Assert.AreEqual(!muteToday?0:muteEcho?2:1,day.drawsSeen);
            if(!muteToday) day.drawsSeen++;
            day.SkipMuted(prefs);
            Assert.AreEqual(muteEcho?2:1,day.drawsSeen);
            Assert.AreEqual(31,day.stardust);
            var group=new FeedbackRecord{kind=FeedbackKind.Echoes,showDraw=true,drawsSeen=1};
            group.beats.AddRange(new[]{new FeedbackBeat(),new FeedbackBeat(),new FeedbackBeat()});
            group.SkipMuted(prefs);
            Assert.AreEqual(muteEcho?3:1,group.drawsSeen);
        }

        [Test]
        public void RehearsalIsPrivateToOneStepAndNeverProgress()
        {
            var legacy=JsonUtility.FromJson<PlayerPreferences>("{\"version\":1}");
            Assert.True(legacy.AutoDraw(GoalReveal.Immediate));
            Assert.True(legacy.AutoDraw(GoalReveal.Finale));
            var archive=new ArchiveData();archive.Repair();
            var goals=archive.goals;
            var a=Example("Testing");var b=Example("Accounting");
            goals.Adopt(a);
            Assert.False(a.Next.Rehearse(" ","行动"));
            Assert.True(a.Next.Rehearse("十分钟","检查一个用例"));
            Assert.False(a.Next.started); Assert.AreEqual(0,a.Count);
            Assert.AreEqual(GoalReveal.None,goals.pending);
            goals.Adopt(b);Assert.False(b.Next.Rehearsed);
            archive.preferences.skipImmediate=true;
            var loaded=JsonUtility.FromJson<ArchiveData>(JsonUtility.ToJson(archive));
            loaded.Repair();
            Assert.True(loaded.preferences.skipImmediate); Assert.False(loaded.preferences.skipEcho);
            var plans=loaded.goals;
            Assert.True(plans.Select(a.id));
            var step=plans.Selected.Next;
            Assert.AreEqual("检查一个用例",step.response);
            Assert.True(plans.Start(step));step.review=RehearsalReview.Changed;
            Assert.True(plans.Record(step,"跑了两条用例",DateTime.Today));
            Assert.False(step.Rehearse("以后","改变记录"));
            Assert.True(plans.SkipMuted(loaded.preferences));
            Assert.AreEqual("我换了做法",step.ReviewText);
            Assert.False(plans.Selected.Next.Rehearsed);
        }

        [TestCase("先试一次最小版本","begin")]
        [TestCase("第一次公开演讲","courage")]
        [TestCase("制定标准","author")]
        [TestCase("列出可控的条件","control")]
        [TestCase("尊重意愿，让对方决定","release")]
        [TestCase("起草补救计划","repair")]
        [TestCase("给同学写教程","teach")]
        [TestCase("社区服务","serve")]
        [TestCase("规划新一轮练习","renew")]
        [TestCase("拒绝额外任务","boundary")]
        public void IntentHasACompleteReplaceableFilm(string action,string kind)
        {
            Assert.AreEqual(kind,GoalFilms.Match(action));
            var film=GoalFilms.Read(Asset("Films")).Find(kind);
            Assert.AreEqual(kind,film.asset);
            StringAssert.Contains(kind,GoalPlanner.Instructions);
            Assert.IsTrue(film.Valid);
            Assert.AreEqual(6,new[]{film.first,film.second,film.third,film.reveal,film.echo,film.finale}.Distinct().Count());
        }

        [Test]
        public void BrokenPlansCannotReplaceTheCurrentWork()
        {
            var context=GoalPlanner.Request("goal","","brief");
            Assert.Throws<AIException>(()=>GoalPlanner.Parse(context,"{}","other"));
            Assert.Throws<AIException>(()=>GoalPlanner.Parse(context,Asset("General").Replace("\"proof\"","\"unknown\""),"other"));
            var plan=GoalPlanner.Parse(context,Asset("General").Replace("\"choose\"","\"unknown\""),"other");
            Assert.True(plan.Valid);
            var old=new ArchiveData{goals=null};old.Repair();
            Assert.IsEmpty(old.goals.plans);
        }
    }
}
