using System;
using System.Collections.Generic;
using System.Linq;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private readonly Dictionary<VideoModel,string> movieKeys=new Dictionary<VideoModel,string>();
        private static readonly string[] FilmStyles={"3D 动画","写实电影","手绘动画","定格动画"};
        private string MovieKey(VideoModel m) => movieKeys.TryGetValue(m,out var key)?key:"";
        private string MovieProject(VideoModel m) => m==VideoModel.Wan?Goals.wanWorkspace:m==VideoModel.Veo?Goals.veoProject:"";

        private void VideoSettings(Workshop w,Action back,VideoModel? requested=null,bool resume=false)
        {
            var d=w.draft;
            VideoModel m=requested??d.model;
            GoalPage("视频模型",back);
            Caption("Video context",resume?"恢复任务  ·  只需补充原账号凭证":"选择可用的文生视频服务",34,Paper,.813f,.873f);
            for(int i=0;i<VideoApi.Labels.Length;i++)
            {
                var option=(VideoModel)i;
                float x=.062f+i%2*.448f,y=.72f-i/2*.09f;
                var item=GoalButton("Model "+i,VideoApi.Name(option),()=>VideoSettings(w,back,option),y,y+.079f,x,x+.427f,option==m,29);
                if(resume) item.interactable=false;
            }
            Caption("Model ID",VideoApi.Id(m)+"   ·   "+VideoApi.Range(m),28,Amber,.463f,.533f);
            bool project=VideoApi.NeedsProject(m);
            string value=(resume?d.jobProject:MovieProject(m))??"";
            if(project)
            {
                Caption("Resource label",m==VideoModel.Wan?"百炼业务空间 ID  ·  北京":"Google Cloud 项目 ID  ·  us-central1",27,Mist,.414f,.461f);
                var field=GoalInput("Video project",value,"仅填 ID，不含域名",x=>value=x.Trim(),63,.349f,.413f,false);
                field.interactable=!resume;
            }
            else Caption("Provider help",m==VideoModel.Omni?"使用 Google AI Studio 的 Gemini API 密钥。":
                m==VideoModel.Grok?"使用 Grok API 密钥。":"使用火山方舟北京地域的 API 密钥。",29,Mist,.351f,.456f);
            Caption("Video key label",m==VideoModel.Veo?"OAuth 访问令牌  ·  仅本次会话":"API 密钥  ·  仅本次会话",28,Mist,.289f,.346f);
            string key=MovieKey(m);
            var secret=GoalInput("Video key","","可以先选模型，生成前再填写",s=>key=s,2048,.216f,.288f,false);
            secret.contentType=InputField.ContentType.Password;
            secret.text=key;
            var note=WorkshopNote("Key notice","视频服务单独计费。此页不会发起生成。\n密钥只发给所选服务，不写入存档。",31,Mist,.124f,.207f);
            GoalButton("Save video settings",resume?"保存凭证，返回任务":"使用此模型",()=>{
                if(key.Length>0 && (key.Any(char.IsControl) || string.IsNullOrWhiteSpace(key)))
                {note.text="请检查密钥格式。";note.color=Peach;return;}
                movieKeys[m]=key.Trim();
                if(!resume)
                {
                    Goals.videoModel=d.model=m;
                    if(!VideoApi.Accepts(m,d.seconds)) d.seconds=VideoApi.DefaultSeconds(m);
                    if(m==VideoModel.Veo) Goals.veoProject=value;
                    if(m==VideoModel.Wan) Goals.wanWorkspace=value;
                    Save();
                }
                back();
            },.031f,.115f,primary:true);
        }

        private void FilmFormat(Workshop w)
        {
            var d=w.draft;
            void Back()=>WorkshopChoices(w,true,0);
            void Here()=>FilmFormat(w);
            GoalPage("03   设计短片",Back);
            Caption("Format goal",Brief(d.subject,45),38,Paper,.788f,.879f);
            Caption("Format stats","已选 "+d.methodPicks.Count+" 种办法   ·   覆盖 "+d.Covered+" / "+d.riskPicks.Count+" 项困难",29,Palette.Mint,.725f,.787f);
            GoalButton("Select video service",VideoApi.Name(d.model)+"   ·   选择模型",()=>VideoSettings(w,Here),
                .639f,.716f,size:32);
            Caption("Duration label","时长  ·  "+VideoApi.Range(d.model),30,Amber,.547f,.633f,.063f,.615f);
            string duration=d.seconds.ToString();
            var field=GoalInput("Duration",duration,"秒",s=>{
                duration=s;
                if(int.TryParse(s,out int val) && VideoApi.Accepts(d.model,val)) d.seconds=val;
            },2,.553f,.626f,false,.634f,.935f);
            field.contentType=InputField.ContentType.IntegerNumber;
            Caption("Style","画面风格   ·   竖屏 9:16",29,Mist,.485f,.546f);
            var styles=new Button[FilmStyles.Length];
            void SelectStyle(string choice)
            {
                d.style=choice;
                for(int k=0;k<styles.Length;k++)
                {
                    bool on=FilmStyles[k]==choice;
                    styles[k].targetGraphic.color=on?Palette.Mint:Slate;
                    styles[k].GetComponentInChildren<Text>().color=on?Night:Paper;
                }
            }
            for(int i=0;i<FilmStyles.Length;i++)
            {
                string choice=FilmStyles[i];
                float x=.061f+i*.223f;
                styles[i]=GoalButton("Style "+i,choice,()=>SelectStyle(choice),.412f,.482f,x,x+.209f,false,26);
            }
            SelectStyle(d.style);
            GoalInput("Directing notes",d.direction,"选填镜头偏好，例如跟拍手部操作、暖色晨光",v=>d.direction=v,140,.29f,.391f);
            var note=WorkshopNote("Style note","文字 AI 将收到目标、条件、已选内容和短片要求。\n提示词写好后，可以先修改再决定是否生成视频。",31,Mist,.202f,.282f);
            void Write()
            {
                if(!int.TryParse(duration,out int s) || !VideoApi.Accepts(d.model,s))
                { note.text="此模型支持 "+VideoApi.Range(d.model)+"，请输入对应的整数秒数。";note.color=Peach;return; }
                d.seconds=s;
                RequestProposals(w,NarrativePurpose.RehearsalScript,Here);
            }
            bool prior=!string.IsNullOrWhiteSpace(d.prompt);
            GoalButton("Write script",prior?"重写提示词并替换原稿":"让 AI 编写视频提示词",Write,.028f,.116f,primary:true,size:36);
            if(prior) GoalButton("Keep prompt","保留原稿，继续编辑",()=>EditScript(w),.127f,.194f,size:30);
            else OfferMethods(w,.127f,.194f);
        }

        private void OfferMethods(Workshop w,float lo,float hi)
        {
            var d=w.draft;
            if(w.step!=null && w.plan==Goals.Selected && w.plan.Next==w.step)
                GoalButton("Adopt methods",w.step.Rehearsed?"用这些办法替换当前步骤预案":"把所选办法带到当前行动",()=>{
                    if(w.step.Rehearse(d.RiskSummary,d.ActionSummary)) { Save();w.exit(); }
                },lo,hi,size:30);
            else if(w.plan==null && !IsPractice)
                GoalButton("Turn into goal","以此起草现实目标",()=>{
                    Save();
                    NewGoal(Brief(d.subject,120),Brief(d.RiskSummary+"  可尝试 "+d.ActionSummary,180));
                },lo,hi,size:30);
            else GoalButton("Keep workshop","保留预演，返回",()=>{Save();w.exit();},lo,hi,size:30);
        }

        private void EditScript(Workshop w)
        {
            var d=w.draft;
            void Here()=>EditScript(w);
            void Previous(){ Save();FilmFormat(w); }
            GoalPage("04   视频提示词",Previous);
            Caption("Script subject",Brief(d.subject,44),36,Paper,.789f,.873f);
            GoalButton("Script settings",VideoApi.Name(d.model)+"   /   "+d.seconds+" 秒   /   "+d.style+"    修改",Previous,.706f,.78f,size:29);
            GoalInput("Video prompt",d.prompt,"请写下或修改镜头内容",s=>d.prompt=s,1500,.366f,.69f);
            var info=WorkshopNote("Script note","点正文即可修改。\n调整时长或风格后，请核对分镜的秒数和画面。",31,Mist,.278f,.358f);
            GoalButton("Read full prompt","浏览全文",()=>{
                Save();GoalPage("分镜全文",Here);
                GoalParagraph("All shots",d.prompt,37,.176f,.852f);
                GoalButton("Back to edit","继续编辑",Here,.048f,.14f,primary:true);
            },.204f,.273f,.062f,.346f,false,29);
            GoalButton("Copy prompt","复制提示词",()=>{GUIUtility.systemCopyBuffer=d.prompt;info.text="提示词已复制。";},
                .204f,.273f,.361f,.642f,false,28);
            GoalButton("Keep script","保存并返回",()=>{Save();w.exit();},.204f,.273f,.658f,.938f,false,28);
            OfferMethods(w,.127f,.193f);
            GoalButton("Review submission",d.Pending?"查询已提交的任务":"检查并生成视频",()=>{
                if(!d.Pending && !GoalPlanner.Text(d.prompt,1500))
                {info.text="请先填写完整的提示词。";info.color=Peach;return;}
                Save(); FilmShelf(w,Here,true);
            },.029f,.115f,primary:true,size:35);
        }
    }
}
