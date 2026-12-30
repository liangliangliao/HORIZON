using System;
using System.Linq;
using Horizon.Game;
using NUnit.Framework;
using UnityEngine;

namespace Horizon.Tests
{
    public sealed class RehearsalVideoTests
    {
        [Serializable] private sealed class Examples
        {
            public string[] risks;
            public CopingMethod[] methods;
            public string prompt;
            public bool completed=true;
            public int stars=500;
        }

        [Serializable] private sealed class Context { public string[] evidence; }
        [Serializable] private sealed class Part { public string content,text,prompt; }
        [Serializable] private sealed class RequestEnvelope { public Context context; public Part[] messages; }
        [Serializable] private sealed class Movie { public string prompt; public Part[] content,instances; }
        [Serializable] private sealed class Omni { public string input; }
        [Serializable] private sealed class Wan { public Part input; }

        private static string[] Evidence(AIRequest req,AIConnection connection)
        {
            var body=JsonUtility.FromJson<RequestEnvelope>(req.Body);
            return connection==AIConnection.Gateway?body.context.evidence:
                JsonUtility.FromJson<Context>(body.messages[1].content).evidence;
        }

        public static string Risks(int count=10) => JsonUtility.ToJson(new Examples{risks=new[]{
            "只有十分钟，不够走完全部流程","不知道什么才算通过","测试环境和教程里的不一样","操作步骤太多，做到一半忘了起点",
            "发现异常却没记住输入值","重复尝试后数据互相影响","碰到术语就停下查资料","同一个错误偶尔才出现","担心报告写得不专业","找不到人帮忙复核",
            "练习被通知打断","结果没有保存"
        }.Take(count).ToArray()});

        public static string Methods(int chosen=2,int count=10)
        {
            var actions=new[]{"把操作缩小到一次新建，做完就记录结果","把十分钟分给准备、尝试和核对","只选一项最能暴露问题的操作",
                "先复制一份空白记录表，再打开应用","给每轮尝试设一个明确的停止点","把输入、动作和输出放在同一页",
                "重置到相同起点，再按自己的记录复做一次","请同伴只复核有分歧的一步","先保存截图，再补写复现步骤",
                "保留最小样本，隔一会儿自己再检查一次","记下下一次继续的位置","把检查方式教给别人"};
            var reasons=new[]{"要有一次完整的观察，才有可以比较的结果。","预留核对的时间，才能在离开前留下证据。","时间有限时，先验证关键假设。","减少启动动作，给实际操作留时间。","把收尾变成动作的一部分。","独立检查需要完整线索。",
                "相同的起点让结果有可比性，不必等别人回复。","问题具体，别人才能针对同一现象作答。","先保留现场能减少对回忆的依赖。","分开执行和检查，给自己一次重新观察的机会。","恢复工作需要能辨认的起点。","解释过程会暴露省略的步骤。"};
            var checks=new[]{"留下一条可复查的记录。","结束前有一行结论。","能说出本次检验的假设。","打开应用时表格已就绪。","离开前已经记下结果。","可以按表复原操作。","独立复测后有两次结果可比。","收到反馈前也能说清问题。","截图能对应那一步。","两轮结果已并排记录。","下次能直接继续。","另一人能独立试一次。"};
            return JsonUtility.ToJson(new Examples{methods=actions.Take(count).Select((s,i)=>new CopingMethod{
                action=s,why=reasons[i],check=checks[i],forRisks=new[]{Math.Min(chosen,1+i*chosen/count)}
            }).ToArray()});
        }

        public static string Script() => JsonUtility.ToJson(new Examples{
            prompt="15 秒，9:16，3D 动画。0–4 秒，夜里的书桌，橙衣青年看向倒计时，手机上没有新回复。4–10 秒，镜头越过肩膀，他合上多余窗口，只新建一条待办，记下输入和结果。10–15 秒，手部特写，他清空环境再做一次，把两条记录并排，圈出不同之处。保留键盘轻响，不加音乐或字幕。"
        });

        private static RehearsalDraft Start()
        {
            var d=new RehearsalDraft {subject="练习软件测试",situation="下班后十分钟"};
            d.Accept(NarrativePurpose.RehearsalRisks,Risks());
            d.Toggle(false,9);d.Toggle(false,0);
            d.Accept(NarrativePurpose.RehearsalMethods,Methods());
            d.Toggle(true,0);d.Toggle(true,6);
            return d;
        }

        [Test]
        public void OnlyChosenItemsTravelForwardAndEditedPromptSurvivesReload()
        {
            var d=Start();
            var method=d.Request(NarrativePurpose.RehearsalMethods);
            CollectionAssert.AreEqual(new[]{"R1 "+d.risks[0],"R2 "+d.risks[9]},method.Evidence);
            var story=d.Request(NarrativePurpose.RehearsalScript);
            Assert.AreEqual(4,story.Evidence.Length);
            Assert.AreEqual(2,d.Covered);
            StringAssert.Contains(d.methods[6].why,story.Evidence[3]);
            StringAssert.Contains(d.methods[6].check,story.Evidence[3]);
            Assert.That(story.RecentPattern,Does.Contain("3D").And.Contain("15 秒"));
            foreach(var connection in new[]{AIConnection.Direct,AIConnection.Gateway})
            {
                var req=AIProtocol.Build(new AISettings{provider=AIProvider.DeepSeek,connection=connection,
                    gatewayEndpoint="https://gateway.example"},"secret-test",story);
                CollectionAssert.AreEqual(story.Evidence,Evidence(req,connection));
                StringAssert.DoesNotContain("secret-test",req.Body);
            }
            d.Accept(NarrativePurpose.RehearsalScript,Script());
            d.prompt+="改成清晨。";
            var copy=JsonUtility.FromJson<RehearsalDraft>(JsonUtility.ToJson(d));
            copy.Repair();
            Assert.AreEqual(d.prompt,copy.prompt);
            Assert.AreEqual(2,copy.Covered);
            copy.Toggle(true,0);
            Assert.IsEmpty(copy.prompt);
            copy.Toggle(false,1);
            Assert.IsEmpty(copy.methodPicks);
            Assert.IsEmpty(copy.methods);
            Assert.IsNotEmpty(d.prompt);
        }

        [Test]
        public void TwelveSelectionsPerRoundDoNotLoseTheFirstSix()
        {
            var d=new RehearsalDraft{subject="自考"};
            d.Accept(NarrativePurpose.RehearsalRisks,Risks(12));
            for(int i=0;i<12;i++) d.Toggle(false,i);
            d.Accept(NarrativePurpose.RehearsalMethods,Methods(12,12));
            for(int i=0;i<12;i++) d.Toggle(true,i);
            var context=d.Request(NarrativePurpose.RehearsalScript);
            Assert.AreEqual(24,context.Evidence.Length);
            StringAssert.StartsWith("R1 ",context.Evidence.First());
            StringAssert.StartsWith("M12 ",context.Evidence.Last());
            var step=new GoalStep();
            Assert.True(step.Rehearse(d.RiskSummary,d.ActionSummary));
            StringAssert.Contains(d.methods[11].action,step.response);
            Assert.False(step.Done);
        }

        [Test]
        public void MalformedOrUncoveredProposalsDoNotDestroyAnExistingDraft()
        {
            var d=Start();
            d.Accept(NarrativePurpose.RehearsalScript,Script());
            var before=JsonUtility.ToJson(d);
            var duplicate=JsonUtility.FromJson<Examples>(Risks());
            duplicate.risks[0]=duplicate.risks[1];
            var repeat=JsonUtility.FromJson<Examples>(Methods());
            repeat.methods[0].action=repeat.methods[2].action;
            var missing=JsonUtility.FromJson<Examples>(Methods());
            missing.methods[1].why="";
            foreach(var json in new[]{Risks(9),JsonUtility.ToJson(duplicate),"{}","{bad"})
                Assert.Throws<AIException>(()=>d.Accept(NarrativePurpose.RehearsalRisks,json));
            foreach(var json in new[]{Methods(2,9),Methods(1),Methods(3),JsonUtility.ToJson(repeat),JsonUtility.ToJson(missing)})
                Assert.Throws<AIException>(()=>d.Accept(NarrativePurpose.RehearsalMethods,json));
            Assert.AreEqual(before,JsonUtility.ToJson(d));
        }

        [Test]
        public void SeparateDraftsDoNotWritePracticeOrLeakIntoPlanning()
        {
            var portfolio=new GoalPortfolio();
            var d=portfolio.Rehearsal("goal","自考","考试");
            var other=portfolio.Rehearsal("step","自考","核实报名");
            d.ChangeSubject("私密预演主题","私密条件");
            Assert.AreNotSame(d,other);
            Assert.AreSame(d,portfolio.Rehearsal("goal","xx","xx"));
            var p=AIProtocol.Build(new AISettings{provider=AIProvider.DeepSeek},"test",GoalPlanner.Request("自考","","考试"));
            StringAssert.DoesNotContain("私密",JsonUtility.FromJson<RequestEnvelope>(p.Body).messages[1].content);
            StringAssert.DoesNotContain("私密",string.Join("\n",Evidence(p,AIConnection.Direct)));
            Assert.IsEmpty(portfolio.plans);
            Assert.AreEqual(GoalReveal.None,portfolio.pending);
        }

        [TestCase(VideoModel.Omni,3,15)]
        [TestCase(VideoModel.Seedance,4,30)]
        [TestCase(VideoModel.Seedance20,4,15)]
        [TestCase(VideoModel.Wan,2,15)]
        [TestCase(VideoModel.Grok,1,15)]
        [TestCase(VideoModel.Veo,4,8)]
        public void OfficialModelDurationAndAuthBoundaries(VideoModel model,int min,int max)
        {
            Assert.True(VideoApi.Accepts(model,min));
            Assert.True(VideoApi.Accepts(model,max));
            Assert.False(VideoApi.Accepts(model,min-1));
            Assert.False(VideoApi.Accepts(model,max+1));
            string edit="手动改过的提示词";
            var req=VideoApi.Request(model,"local-private","qa-project",max,edit);
            Assert.That(req.Url,Does.StartWith("https://").And.Not.Contain("local-private"));
            string sent=model switch {
                VideoModel.Omni => JsonUtility.FromJson<Omni>(req.Body).input,
                VideoModel.Wan => JsonUtility.FromJson<Wan>(req.Body).input.prompt,
                VideoModel.Veo => JsonUtility.FromJson<Movie>(req.Body).instances[0].prompt,
                VideoModel.Grok => JsonUtility.FromJson<Movie>(req.Body).prompt,
                _ => JsonUtility.FromJson<Movie>(req.Body).content[0].text
            };
            Assert.AreEqual(edit,sent);
            Assert.That(req.Body,Does.Contain(max.ToString()).And.Not.Contain("local-private"));
            Assert.True(req.Headers.ContainsKey(model==VideoModel.Omni?"x-goog-api-key":"Authorization"));
            Assert.Throws<AIException>(()=>VideoApi.Request(model,"","proj",min,edit));
            Assert.Throws<AIException>(()=>VideoApi.Request(model,"key","proj",max+1,edit));
        }

        [Test]
        public void InlineGoogleResponsesAndProviderPollingAreDistinct()
        {
            const string sample="AAAAGGZ0eXBpc29t";
            var google=VideoApi.Request(VideoModel.Omni,"k","",15,"prompt");
            Assert.That(google.Body,Does.Contain("\"duration\":\"15s\"").And.Contain("\"aspect_ratio\":\"9:16\""));
            string output="{\"steps\":[{\"type\":\"model_output\",\"content\":[{\"type\":\"video\",\"mime_type\":\"video/mp4\",\"data\":\""+sample+"\"}]}]}";
            Assert.True(VideoApi.Mp4(VideoApi.Read(VideoModel.Omni,new AIResponse(200,output),"",false).bytes));
            string job="projects/project/locations/us-central1/publishers/google/models/veo-3.1-generate-001/operations/operation1";
            var poll=VideoApi.Request(VideoModel.Veo,"key","project",0,null,job);
            StringAssert.EndsWith(":fetchPredictOperation",poll.Url);
            Assert.False(VideoApi.Accepts(VideoModel.Veo,5));
            Assert.False(VideoApi.ValidJob(VideoModel.Veo,job,"other"));
            output="{\"name\":\""+job+"\",\"done\":true,\"response\":{\"videos\":[{\"mimeType\":\"video/mp4\",\"bytesBase64Encoded\":\""+sample+"\"}]}}";
            Assert.True(VideoApi.Mp4(VideoApi.Read(VideoModel.Veo,new AIResponse(200,output),"project",true).bytes));
            Assert.Throws<AIException>(()=>VideoApi.Request(VideoModel.Wan,"key","foo/bar",15,"x"));
        }

        [Test]
        public void PollNeverResubmitsAndNeverFollowsAnUntrustedTaskAddress()
        {
            const string url="https://cdn.example/movie.mp4";
            foreach(var m in new[]{VideoModel.Seedance,VideoModel.Seedance20,VideoModel.Wan,VideoModel.Grok})
            {
                string start=m==VideoModel.Wan?"{\"output\":{\"task_id\":\"test-id\"}}":
                    m==VideoModel.Grok?"{\"request_id\":\"test-id\"}":"{\"id\":\"test-id\"}";
                var accepted=VideoApi.Read(m,new AIResponse(200,start),"qa",false);
                Assert.True(accepted.waiting); Assert.AreEqual("test-id",accepted.job);
                var poll=VideoApi.Request(m,"k","qa",0,"never-resubmit",accepted.job);
                Assert.AreEqual("GET",poll.Method);
                Assert.AreEqual("",poll.Body);
                StringAssert.EndsWith("/test-id",poll.Url);
                string done=m==VideoModel.Wan?"{\"output\":{\"task_status\":\"SUCCEEDED\",\"video_url\":\""+url+"\"}}":
                    m==VideoModel.Grok?"{\"status\":\"done\",\"video\":{\"url\":\""+url+"\"}}":
                    "{\"status\":\"succeeded\",\"content\":{\"video_url\":\""+url+"\"}}";
                Assert.AreEqual(url,VideoApi.Read(m,new AIResponse(200,done),"qa",true).url);
                Assert.Throws<AIException>(()=>VideoApi.Read(m,new AIResponse(200,done.Replace(url,"http://localhost/test")),"qa",true));
                Assert.Throws<AIException>(()=>VideoApi.Request(m,"k","qa",0,null,"../arbitrary"));
            }
        }
    }
}
