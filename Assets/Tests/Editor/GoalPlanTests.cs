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
            Assert.AreEqual(14,library.scenes.Select(s=>s.name).Distinct().Count());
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
