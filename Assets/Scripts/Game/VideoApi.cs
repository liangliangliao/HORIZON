using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Horizon.Game
{
    // Each preset is a documented text-to-video contract, with its own authentication boundary.
    public enum VideoModel { Omni, Seedance, Seedance20, Wan, Grok, Veo }
    public sealed class VideoResult
    {
        public string job, url;
        public byte[] bytes;
        public bool waiting, failed;
    }

    public static class VideoApi
    {
        private const string Ark="https://ark.cn-beijing.volces.com/api/v3/contents/generations/tasks";
        private const string Grok="https://api.grok.com/v1/videos";
        private const string Vertex="https://us-central1-aiplatform.googleapis.com/v1/";
        private const string Google="https://generativelanguage.googleapis.com/v1beta/interactions";
        private const int InlineLimit=32*1024*1024;
        public const int FileLimit=48*1024*1024;
        public static readonly string[] Labels={"Google · Omni Flash","Seedance 2.6","Seedance 2.0","万相 2.6","Grok Imagine 1.5","Google · Veo 3.1"};
        private static readonly string[] Ids={"gemini-omni-1.2-flash","doubao-seedance-2-6-261215",
            "doubao-seedance-2-0-260128","wan2.6-t2v","grok-imagine-video-1.5","veo-3.1-generate-001"};
        public static string Name(VideoModel model) => Labels[(int)model];
        public static string Id(VideoModel model) => Ids[(int)model];
        private static int Min(VideoModel model) => model==VideoModel.Grok?1:model==VideoModel.Wan?2:model==VideoModel.Omni?3:4;
        public static int DefaultSeconds(VideoModel model) => model==VideoModel.Veo?8:15;
        public static string Range(VideoModel model) => model==VideoModel.Veo?"4 / 6 / 8 秒":Min(model)+"–"+(model==VideoModel.Seedance?30:15)+" 秒";
        public static bool Accepts(VideoModel model,int seconds) =>
            Enum.IsDefined(typeof(VideoModel),model) && (model==VideoModel.Veo?seconds==4 || seconds==6 || seconds==8:
                seconds>=Min(model) && seconds<=(model==VideoModel.Seedance?30:15));
        public static bool NeedsProject(VideoModel model) => model==VideoModel.Wan || model==VideoModel.Veo;
        private static bool Ident(string s,int max,bool underscore=false) => !string.IsNullOrEmpty(s) && s.Length<=max &&
            s.All(c=>(c>='0' && c<='9') || (c>='a' && c<='z') || (c>='A' && c<='Z') || c=='-' || (underscore && c=='_'));
        private static string Wan(string workspace) => "https://"+workspace+".cn-beijing.maas.aliyuncs.com/api/v1";
        private static string CloudPath(string project) => "projects/"+project+"/locations/us-central1/publishers/google/models/"+Id(VideoModel.Veo);
        public static bool ValidJob(VideoModel model,string job,string project)
        {
            if(!Enum.IsDefined(typeof(VideoModel),model) || model==VideoModel.Omni ||
                (NeedsProject(model) && !Ident(project,63))) return false;
            if(model==VideoModel.Veo)
            {
                string prefix=CloudPath(project)+"/operations/";
                return job!=null && job.StartsWith(prefix,StringComparison.Ordinal) && Ident(job.Substring(prefix.Length),170,true);
            }
            return Ident(job,180,true);
        }

        [Serializable] private sealed class Format { public string type="video",aspect_ratio="9:16",resolution="720p",duration; }
        [Serializable] private sealed class Interaction { public string model,input; public bool store=false; public Format response_format; }
        [Serializable] private sealed class Part { public string type="text",text; }
        [Serializable] private sealed class ArkBody { public string model,ratio="9:16",resolution="720p"; public int duration; public bool generate_audio=false; public Part[] content; }
        [Serializable] private sealed class Prompt { public string prompt; }
        [Serializable] private sealed class WanOptions { public int duration; public string size="720*1280"; public bool prompt_extend=false,audio=false; }
        [Serializable] private sealed class WanBody { public string model; public Prompt input; public WanOptions parameters; }
        [Serializable] private sealed class GrokBody { public string model,prompt,aspect_ratio="9:16",resolution="720p"; public int duration; }
        [Serializable] private sealed class VideoParams { public int durationSeconds,sampleCount=1; public string aspectRatio="9:16", resolution="720p"; public bool generateAudio=false; }
        [Serializable] private sealed class VeoBody { public Prompt[] instances; public VideoParams parameters; }
        [Serializable] private sealed class PollVeo { public string operationName; }

        // Polls have no prompt and cannot start a second paid job.
        public static AIRequest Request(VideoModel model,string key,string project,int seconds,string prompt,string job=null)
        {
            AIProtocol.ValidateCredential(key);
            bool poll=!string.IsNullOrEmpty(job);
            if((poll && !ValidJob(model,job,project)) || (!poll && (!Accepts(model,seconds) ||
                !GoalPlanner.Text(prompt,1500))) || (NeedsProject(model) && !Ident(project,63)))
                throw new AIException(AIError.Configuration);
            string url;
            object body=null;
            string id=Id(model);
            var headers=new Dictionary<string,string>();
            if(model==VideoModel.Omni)
            {
                headers.Add("x-goog-api-key",key.Trim());
                headers.Add("Api-Revision","2026-05-20");
            }
            else headers.Add("Authorization","Bearer "+key.Trim());
            switch(model)
            {
                case VideoModel.Omni:
                    url=Google;
                    body=new Interaction {model=id,input=prompt,response_format=new Format{duration=seconds+"s"}};
                    break;
                case VideoModel.Seedance:
                case VideoModel.Seedance20:
                    url=Ark+(poll?"/"+job:"");
                    if(!poll) body=new ArkBody {model=id,duration=seconds,content=new[]{new Part{text=prompt}}};
                    break;
                case VideoModel.Wan:
                    url=Wan(project)+(poll?"/tasks/"+job:"/services/aigc/video-generation/video-synthesis");
                    if(!poll)
                    {
                        headers.Add("X-DashScope-Async","enable");
                        body=new WanBody {model=id,input=new Prompt{prompt=prompt},parameters=new WanOptions{duration=seconds}};
                    }
                    break;
                case VideoModel.Grok:
                    url=Grok+(poll?"/"+job:"/generations");
                    if(!poll) body=new GrokBody {model=id,prompt=prompt,duration=seconds};
                    break;
                case VideoModel.Veo:
                    url=Vertex+CloudPath(project)+(poll?":fetchPredictOperation":":predictLongRunning");
                    if(poll) body=new PollVeo {operationName=job};
                    else body=new VeoBody {instances=new[]{new Prompt{prompt=prompt}},parameters=new VideoParams{durationSeconds=seconds}};
                    break;
                default: throw new AIException(AIError.Configuration);
            }
            if(body!=null) headers.Add("Content-Type","application/json");
            bool inline=model==VideoModel.Omni || (model==VideoModel.Veo && poll);
            return new AIRequest(url,body==null?"":JsonUtility.ToJson(body),headers,model==VideoModel.Omni?420:90,
                body==null?"GET":"POST",inline?InlineLimit:65536);
        }

        [Serializable] private sealed class Clip { public string type,mime_type,data,mimeType,bytesBase64Encoded,url,video_url; }
        [Serializable] private sealed class Step { public string type; public Clip[] content; }
        [Serializable] private sealed class OmniResponse { public Step[] steps; }
        [Serializable] private sealed class Output { public string task_id,task_status,video_url; public Clip[] videos; }
        [Serializable] private sealed class Reply
        {
            public string status,id,request_id,name;
            public bool done;
            public Output output,response;
            public Clip content,video;
            public Failure error;
        }
        [Serializable] private sealed class Failure { public string message; }
        public static bool Mp4(byte[] data) => data!=null && data.Length>=12 && data.Length<=FileLimit &&
            data[4]=='f' && data[5]=='t' && data[6]=='y' && data[7]=='p';
        private static VideoResult Inline(string type,string data)
        {
            if(type!="video/mp4" || string.IsNullOrEmpty(data)) throw new AIException(AIError.InvalidContent);
            var bytes=Convert.FromBase64String(data);
            if(!Mp4(bytes)) throw new AIException(AIError.InvalidContent);
            return new VideoResult{bytes=bytes};
        }
        public static VideoResult Read(VideoModel model,AIResponse response,string project,bool poll)
        {
            AIProtocol.CheckStatus(response,model==VideoModel.Omni || model==VideoModel.Veo?InlineLimit:65536);
            try
            {
                if(model==VideoModel.Omni)
                {
                    var steps=JsonUtility.FromJson<OmniResponse>(response.Body).steps;
                    var video=steps.Last(s=>s.type=="model_output" && s.content!=null && s.content.Any(p=>p.type=="video"))
                        .content.First(p=>p.type=="video");
                    return Inline(video.mime_type,video.data);
                }
                var reply=JsonUtility.FromJson<Reply>(response.Body);
                if(!poll)
                {
                    string id=model==VideoModel.Veo?reply.name:model==VideoModel.Wan?reply.output?.task_id:
                        model==VideoModel.Grok?reply.request_id:reply.id;
                    if(!ValidJob(model,id,project)) throw new AIException(AIError.InvalidContent);
                    return new VideoResult{job=id,waiting=true};
                }
                if(model==VideoModel.Veo)
                {
                    if(!ValidJob(model,reply.name,project)) throw new AIException(AIError.InvalidContent);
                    if(!string.IsNullOrEmpty(reply.error?.message)) return new VideoResult{failed=true};
                    if(!reply.done) return new VideoResult{waiting=true};
                    var clip=reply.response?.videos?.FirstOrDefault();
                    if(clip==null) return new VideoResult{failed=true};
                    return Inline(clip.mimeType,clip.bytesBase64Encoded);
                }
                string status=(model==VideoModel.Wan?reply.output?.task_status:reply.status)?.ToLowerInvariant();
                switch(status)
                {
                    case "pending": case "running": case "queued": return new VideoResult{waiting=true};
                    case "failed": case "expired": case "canceled": case "cancelled": case "unknown": return new VideoResult{failed=true};
                    case "succeeded": case "done": break;
                    default: throw new AIException(AIError.InvalidContent);
                }
                string url=model==VideoModel.Wan?reply.output?.video_url:model==VideoModel.Grok?reply.video?.url:reply.content?.video_url;
                if(!Uri.TryCreate(url,UriKind.Absolute,out var uri) || uri.Scheme!="https" || !uri.IsDefaultPort ||
                   !string.IsNullOrEmpty(uri.UserInfo) || uri.IsLoopback || uri.HostNameType!=UriHostNameType.Dns ||
                   !uri.Host.Contains(".") || uri.Host.EndsWith(".local",StringComparison.OrdinalIgnoreCase))
                    throw new AIException(AIError.InvalidContent);
                return new VideoResult{url=url};
            }
            catch(AIException) {throw;}
            catch(Exception) {throw new AIException(AIError.InvalidContent);}
        }
    }
}
