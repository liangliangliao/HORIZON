using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private VideoPlayer studioPlayer;
        private RenderTexture studioTexture;
        private static string ClipPath(string id) =>
            Guid.TryParseExact(id,"N",out _)?Path.Combine(Application.persistentDataPath,"Rehearsals",id+".mp4"):null;
        private static bool HasFilm(RehearsalDraft d) => File.Exists(ClipPath(d.clipId));

        private void FilmShelf(Workshop w,Action back,bool allowCreate=false,string message="")
        {
            var d=w.draft;
            var m=d.Pending?d.jobModel:d.model;
            void Here()=>FilmShelf(w,back,allowCreate);
            GoalPage(d.Pending?"视频任务":allowCreate?"确认生成":"我的预演",back);
            Caption("Screening model",VideoApi.Name(m),41,Paper,.79f,.872f);
            Caption("Screening length",d.Pending?"已提交  ·  只查询原任务":allowCreate?
                d.seconds+" 秒    /    "+d.style+"    /    9:16":"上次保存的成片",31,Amber,.717f,.785f);
            if(d.Pending)
            {
                Caption("Job reference","任务号  ·  "+Brief(d.jobId,75),28,Mist,.561f,.707f);
                GoalButton("Copy job","复制任务号",()=>GUIUtility.systemCopyBuffer=d.jobId,.448f,.533f,.061f,.49f);
                GoalButton("Forget job","停止追踪",()=>{
                    GoalPage("停止追踪",Here);
                    WorkshopNote("Pending notice","服务商可能仍在生成和计费。移除本机任务号后，无法在这里继续查询这次任务。",37,Paper,.46f,.75f);
                    GoalButton("Confirm forget","移除本机任务号",()=>{
                        d.jobId="";d.jobProject="";Save();back();
                    },.214f,.313f);
                    GoalButton("Keep tracking","保留并返回",Here,.074f,.172f,primary:true);
                },.448f,.533f,.51f,.939f);
            }
            else if(allowCreate) GoalParagraph("Final prompt",d.prompt,33,.444f,.70f);
            else Caption("Local film explanation","成片保存在本机，可从这份预演回看。",33,Paper,.45f,.702f);
            if(HasFilm(d))
                GoalButton("Play saved movie","播放上次成片",()=>PlayStudioVideo(d,Here),.352f,.427f,size:30);
            var info=WorkshopNote("Submission notice",!string.IsNullOrEmpty(message)?message:d.Pending?
                "继续查询不会重复下单。若服务商已完成，请及时下载。":allowCreate?
                "确认后，服务商将收到提示词和视频参数，可能扣费。\n每份预演保留最新成片。":
                "成片不包含在文字备份中。播放不会增加行动进度。",33,string.IsNullOrEmpty(message)?(allowCreate && !d.Pending?Amber:Mist):Peach,.213f,.345f);
            if(!d.Pending && !allowCreate) { GoalButton("Return to rehearsal","回到预演",back,.046f,.136f,primary:true);return; }
            string key=MovieKey(m);
            void Config()=>VideoSettings(w,()=>{
                if(!d.Pending && d.model!=m) EditScript(w);
                else Here();
            },m,d.Pending);
            if(!string.IsNullOrWhiteSpace(key))
                GoalButton("Set credentials",d.Pending?"更新凭证":"修改视频配置",Config,.14f,.21f,size:30);
            else if(!d.Pending)
                GoalButton("Edit before submission","返回修改提示词",back,.14f,.21f,size:30);
            GoalButton("Send video",string.IsNullOrWhiteSpace(key)?"先填写视频凭证":d.Pending?"继续查询并下载":"确认提交给视频模型",()=>{
                if(string.IsNullOrWhiteSpace(key)) {Config();return;}
                if(IsPractice || !saveStore.Save(archive))
                {info.text="当前无法保存任务。请先检查存档状态，或复制提示词稍后使用。";info.color=Peach;return;}
                try
                {
                    string project=d.Pending?d.jobProject:MovieProject(m);
                    AIRequest first=VideoApi.Request(m,key,project,d.seconds,d.prompt,d.jobId);
                    RunVideo(w,back,allowCreate,m,project,key,first);
                }
                catch(AIException error)
                { info.text=VideoApi.NeedsProject(m)?"请核对项目或业务空间 ID、凭证与时长。":error.Message;info.color=Peach; }
            },.028f,.121f,primary:true,size:34);
        }

        // CDN requests never include the API key. Only the HTTPS result of an
        // authenticated poll can reach here, never an editable URL or imported job.
        private static async Task<byte[]> FetchClip(string url,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using(var web=UnityWebRequest.Get(url))
            {
                web.redirectLimit=0;
                web.timeout=120;
                var pending=web.SendWebRequest();
                while(!pending.isDone)
                {
                    if(token.IsCancellationRequested) {web.Abort();token.ThrowIfCancellationRequested();}
                    if(web.downloadedBytes>VideoApi.FileLimit) {web.Abort();throw new AIException(AIError.InvalidContent);}
                    await Task.Yield();
                }
                token.ThrowIfCancellationRequested();
                if(web.result!=UnityWebRequest.Result.Success) throw new AIException(AIError.Network);
                if(web.downloadedBytes>VideoApi.FileLimit) throw new AIException(AIError.InvalidContent);
                return web.downloadHandler.data;
            }
        }

        private async void RunVideo(Workshop w,Action back,bool allowCreate,VideoModel m,string project,string key,AIRequest first)
        {
            var d=w.draft;
            void Return()=>FilmShelf(w,back,allowCreate,d.Pending?"已暂停本机查询，可以继续。":"本机已停止等待。服务商可能已收到请求，请先检查用量，避免重复提交。");
            GoalPage("制作预演",Return);
            var cts=new CancellationTokenSource();
            aiRequest=cts;
            var token=cts.Token;
            string progress=d.Pending?"正在恢复查询":"正在提交提示词";
            Caption("Pending model",VideoApi.Name(m),35,Amber,.708f,.804f);
            var status=Caption("Movie progress",progress,42,Paper,.536f,.70f);
            WorkshopNote("Wait tip","请保持应用在前台。返回只会停止本机等待，服务商可能继续处理和计费。",31,Mist,.337f,.513f);
            GoalButton("Stop waiting","停止等待",Return,.05f,.136f);
            var start=Time.realtimeSinceStartup;
            goalTick=dt=>status.text=progress+"   ·   "+(int)(Time.realtimeSinceStartup-start)+" 秒";
            try
            {
                var transport=aiTransport??(aiTransport=new UnityAITransport());
                var request=first;
                while(true)
                {
                    var response=await transport.Send(request,token);
                    token.ThrowIfCancellationRequested();
                    var result=VideoApi.Read(m,response,project,d.Pending);
                    if(result.failed)
                    {
                        d.jobId="";d.jobProject="";Save();
                        FilmShelf(w,back,allowCreate,"服务商返回失败、过期或内容受限。请核对账号和提示词后再决定是否重试。");
                        return;
                    }
                    if(result.waiting)
                    {
                        if(result.job!=null)
                        {
                            d.jobId=result.job;d.jobModel=m;d.jobProject=project;
                            if(!saveStore.Save(archive))
                            {
                                FilmShelf(w,back,allowCreate,"任务已受理，存档失败。请复制任务号并检查设备空间。");
                                return;
                            }
                        }
                        if(Time.realtimeSinceStartup-start>=600)
                        {FilmShelf(w,back,allowCreate,"生成还在进行。稍后可以用原任务号继续查询。");return;}
                        progress="已受理，等待生成";
                        await Task.Delay(6000,token);
                        token.ThrowIfCancellationRequested();
                        request=VideoApi.Request(m,key,project,0,null,d.jobId);
                        continue;
                    }
                    progress="正在保存视频";
                    byte[] bytes=result.bytes??await FetchClip(result.url,token);
                    token.ThrowIfCancellationRequested();
                    if(!VideoApi.Mp4(bytes)) throw new AIException(AIError.InvalidContent);
                    string id=Guid.NewGuid().ToString("N"), path=ClipPath(id), previous=ClipPath(d.clipId);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    try {File.WriteAllBytes(path,bytes);}
                    catch {if(File.Exists(path)) File.Delete(path);throw;}
                    d.clipId=id;d.jobId="";d.jobProject="";
                    if(!saveStore.Save(archive))
                    {
                        FilmShelf(w,back,false,"本次成片可播放。存档写入失败，退出前请检查设备空间。");
                        return;
                    }
                    if(previous!=null && !Goals.rehearsals.Exists(x=>ClipPath(x.clipId)==previous))
                        try { File.Delete(previous); } catch(IOException) { }
                    PlayStudioVideo(d,()=>FilmShelf(w,back,false));
                    return;
                }
            }
            catch(Exception ex)
            {
                if(this==null || status==null || !status.gameObject.activeInHierarchy) return;
                if(aiRequest!=cts || token.IsCancellationRequested)
                {
                    goalTick=null;
                    status.text=d.Pending?"查询已暂停，返回后可继续":"本机等待已停止，请先核对服务商记录";
                    return;
                }
                string why=ex is AIException e?e.Code==AIError.InvalidContent?"没有收到可用的视频或任务号。":e.Message:
                    ex is IOException?"请检查本机可用空间。":"下载或保存没有完成。";
                FilmShelf(w,back,allowCreate,why+(d.Pending?"已保留任务号，可以继续查询。":"再次生成前请先检查服务商任务记录。"));
            }
            finally {if(aiRequest==cts) aiRequest=null;cts.Dispose();}
        }

        private void StopStudioVideo()
        {
            if(studioPlayer!=null) {studioPlayer.Stop();studioPlayer.targetTexture=null;studioPlayer=null;}
            if(studioTexture!=null) {studioTexture.Release();Destroy(studioTexture);studioTexture=null;}
        }

        private void PlayStudioVideo(RehearsalDraft d,Action back)
        {
            Clear(true);
            goalBack=back;
            View.Fill(root,"Cinema",Color.black,-1,-1,2,2);
            var note=Caption("Player status","载入本机预演…",30,Mist,.922f,.989f,.06f,.94f,TextAnchor.MiddleCenter);
            var screen=View.Rect(root,"Movie frame",.01f,.125f,.99f,.92f);
            var raw=View.Rect(screen,"Preview video",0,0,1,1).gameObject.AddComponent<RawImage>();
            raw.raycastTarget=false;
            var fit=raw.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=9f/16;
            studioTexture=new RenderTexture(720,1280,0,RenderTextureFormat.ARGB32);
            studioTexture.Create();
            raw.texture=studioTexture;
            raw.enabled=false;
            var player=studioPlayer=screen.gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake=false;
            player.source=VideoSource.Url;
            player.url=ClipPath(d.clipId);
            player.renderMode=VideoRenderMode.RenderTexture;
            player.aspectRatio=VideoAspectRatio.FitInside;
            player.targetTexture=studioTexture;
            player.audioOutputMode=archive.preferences.sound?VideoAudioOutputMode.Direct:VideoAudioOutputMode.None;
            bool ended=false;
            var pause=GoalButton("Pause movie","暂停",()=>{
                if(!player.isPrepared) return;
                if(player.isPlaying) player.Pause();
                else {if(ended) player.time=0;ended=false;player.Play();}
            },.029f,.107f,.06f,.487f,true);
            var label=pause.GetComponentInChildren<Text>();
            pause.interactable=false;
            GoalButton("Close movie","返回",back,.029f,.107f,.513f,.94f);
            player.prepareCompleted+=p=>{
                if(p!=studioPlayer) return;
                note.text="预演短片  ·  仅供练习";
                raw.enabled=true;pause.interactable=true;p.Play();
            };
            player.errorReceived+=(p,msg)=>{
                if(p!=studioPlayer)return;
                pause.interactable=false;note.text="此设备无法播放这段视频。请检查文件或视频编码。";
            };
            player.loopPointReached+=p=>{if(p==studioPlayer) ended=true;};
            goalTick=dt=>label.text=ended?"重播":player.isPlaying?"暂停":"播放";
            player.Prepare();
        }
    }
}
