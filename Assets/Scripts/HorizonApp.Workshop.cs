using System;
using System.Linq;
using System.Threading;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        // The calling screen owns navigation. Saved drafts own selections, not the simulation.
        private sealed class Workshop
        {
            public GoalPlan plan;
            public GoalStep step;
            public RehearsalDraft draft;
            public bool whole;
            public Action exit;
        }

        // Keep explanatory and billing text readable. Best-fit would squeeze
        // long Chinese sentences into one line even when there is room for three.
        private Text WorkshopNote(string id,string value,int size,Color tint,float bottom,float top)
        {
            var label=Caption(id,value,size,tint,bottom,top);
            label.resizeTextForBestFit=false;
            label.lineSpacing=1.1f;
            return label;
        }

        private void OpenWorkshop(GoalPlan plan,GoalStep step,Action exit,bool whole=false)
        {
            var w=new Workshop{plan=plan,step=step,whole=whole || step==null,exit=exit};
            WorkshopStart(w);
        }

        // A job may finish long after its action, goal or simulation day has changed.
        private void RehearsalLibrary(Action back,int page=0,bool newIfEmpty=false)
        {
            var library=Goals.rehearsals.Where(d=>d.Pending || HasFilm(d) || d.risks.Length>0 ||
                d.edited || (d.scope.StartsWith("idea:") && !string.IsNullOrWhiteSpace(d.subject)))
                .Reverse().OrderByDescending(d=>d.Pending).ToList();
            void New()
            {
                var draft=Goals.rehearsals.Find(d=>d.scope.StartsWith("idea:") && !library.Contains(d)) ??
                    Goals.Rehearsal("idea:"+Guid.NewGuid().ToString("N"),"","");
                WorkshopStart(new Workshop{draft=draft,exit=back});
            }
            if(library.Count==0 && newIfEmpty) {New();return;}
            page=Math.Min(page,(library.Count-1)/5);
            GoalPage("我的预演",back);
            Caption("Library intro",library.Count>0?"按行动回看提示词和成片，或继续查询任务。":"暂无记录。开始预演后，草稿和成片会显示在这里。",31,Mist,.79f,.88f);
            for(int i=page*5;i<Math.Min(page*5+5,library.Count);i++)
            {
                var d=library[i];
                float y=.78f-i%5*.115f;
                void Return()=>RehearsalLibrary(back,page);
                var row=Hit(root,"Open rehearsal "+i,()=>{
                    var w=new Workshop{draft=d,exit=Return};
                    foreach(var p in Goals.plans)
                    {
                        if(d.scope=="plan:"+p.id) {w.plan=p;w.whole=true;w.step=p.Next;break;}
                        string prefix="task:"+p.id+":";
                        if(d.scope.StartsWith(prefix,StringComparison.Ordinal) && int.TryParse(d.scope.Substring(prefix.Length),out int n) &&
                            n>=0 && n<p.steps.Count) {w.plan=p;w.step=p.steps[n];break;}
                    }
                    WorkshopStart(w);
                },.055f,y-.11f,.945f,y);
                string status=d.Pending?"待查询":HasFilm(d)?"已保存成片":!string.IsNullOrEmpty(d.prompt)?"可编辑提示词":
                    d.methods.Length>0?"选择办法":d.risks.Length>0?"选择困难":"草稿";
                Caption("Draft title",string.IsNullOrWhiteSpace(d.subject)?"未命名预演":Brief(d.subject,23),34,Paper,y-.061f,y,.07f,.856f);
                Caption("Draft status",status+"   ·   "+VideoApi.Name(d.Pending?d.jobModel:d.model),
                    28,d.Pending?Amber:Palette.Mint,y-.105f,y-.061f);
                Icon(row.transform,Mark.Arrow,Amber,.944f,.5f,.05f,.28f);
                View.Fill(row.transform,"Line",Rule,0,0,1,.009f);
            }
            if(library.Count>0) Pages(page,library.Count,p=>RehearsalLibrary(back,p));
            GoalButton("New rehearsal","预演另一件事",New,.027f,.108f,primary:true);
        }

        private void LifeWorkshop(bool fromSetup)
        {
            string subject=fromSetup?imagineGoal:Goals.Selected?.Next?.task.title??"";
            string scope=fromSetup?"today:"+(session?.RunNumber??0)+":"+(session?.Day??0)+":"+
                (archive.playGuide.imagineFromBoard?archive.playGuide.preparedCardId:imagineTargetCardId):"free";
            var w=new Workshop{draft=Goals.Rehearsal(scope,subject,""),exit=()=>{
                if(session==null) ShowHome(); else BuildBoard();
                if(overlay!=null || busy) return;
                if(fromSetup) ShowImagineSetup(); else ShowMasterHub();
            }};
            PersistLiveLife();
            CloseMasterPage();
            WorkshopStart(w);
        }

        private void WorkshopStart(Workshop w)
        {
            if(w.plan!=null)
            {
                var plan=w.plan;
                var t=w.step?.task;
                w.draft=w.whole?Goals.Rehearsal("plan:"+plan.id,plan.title,plan.situation??""):
                    Goals.Rehearsal("task:"+plan.id+":"+plan.steps.IndexOf(w.step),
                        plan.title+" · "+t.title,AIText.Bound(t.action+"\n"+t.proof,320));
            }
            var d=w.draft;
            GoalPage("AI 行动预演",()=>{Save();w.exit();});
            Caption("Workshop intro","先想想可能卡在哪里",46,Paper,.792f,.878f);
            if(w.plan!=null && w.step!=null)
            {
                for(int i=0;i<2;i++)
                {
                    bool whole=i==1;
                    float x=.062f+i*.449f;
                    GoalButton(whole?"Whole goal":"This action",whole?"整个目标":"这次行动",()=>{
                        w.whole=whole; WorkshopStart(w);
                    },.71f,.784f,x,x+.426f,w.whole==whole,32);
                }
            }
            else Caption("Scope label",w.plan==null?"写下想做的具体行动或目标":"整个目标",32,Amber,.706f,.787f);
            GoalInput("Rehearsal subject",d.subject,"例如，参加第一次会计自考",s=>d.ChangeSubject(s,d.situation),240,.591f,.688f);
            Caption("Situation label","条件和限制  ·  选填",30,Mist,.53f,.586f);
            GoalInput("Rehearsal conditions",d.situation,"例如，每晚只能学习半小时",s=>d.ChangeSubject(d.subject,s),320,.42f,.53f);
            string service=archive.ai.provider==AIProvider.Local?"先配置文字 AI":archive.ai.provider==AIProvider.DeepSeek?"DeepSeek":"Azure";
            var note=WorkshopNote("Workshop notice",service+"  ·  生成时发送上面两项。\n先选困难和办法，再写分镜。改动主题或条件会重置选项。",32,Mist,.304f,.414f);
            GoalButton("Configure writer","文字 AI",()=>ConfigureWriter(()=>WorkshopStart(w)),.226f,.295f,.062f,.322f,false,29);
            GoalButton("Video model","视频模型",()=>VideoSettings(w,()=>WorkshopStart(w)),.226f,.295f,.34f,.624f,false,29);
            GoalButton("My film",d.Pending?"查询进度":HasFilm(d)?"上次成片":"我的预演",()=>{
                if(d.Pending || HasFilm(d)) FilmShelf(w,()=>WorkshopStart(w));
                else RehearsalLibrary(()=>WorkshopStart(w));
            },.226f,.295f,.643f,.938f,false,29);
            bool prior=d.risks.Length>0;
            void Discover()
            {
                if(!GoalPlanner.Text(d.subject,240)) {note.text="请先写下要预演的目标或行动。";note.color=Peach;return;}
                RequestProposals(w,NarrativePurpose.RehearsalRisks,()=>WorkshopStart(w));
            }
            if(prior)
            {
                GoalButton("Reset risks","重新生成困难（替换这份草稿）",Discover,.139f,.205f,size:27);
                GoalButton("Resume workshop",!string.IsNullOrWhiteSpace(d.prompt)?"继续编辑提示词":d.methods.Length>0?"继续选择办法":"继续选择困难",()=>{
                    if(d.risks.Length==0) {WorkshopStart(w);return;}
                    if(!string.IsNullOrWhiteSpace(d.prompt)) EditScript(w);
                    else WorkshopChoices(w,d.methods.Length>0,0);
                },.033f,.124f,primary:true,size:36);
            }
            else
            {
                Caption("No effect","预演不消耗天数，也不会增加完成步数。",27,Palette.Mint,.133f,.21f);
                GoalButton("Generate risks","让 AI 列出至少 10 种困难",Discover,.033f,.124f,primary:true,size:36);
            }
        }

        private void ConfigureWriter(Action back)
        {
            goalSettingsReturn=back;
            aiSettingsReturnToFuture=false;
            ShowAISettings();
        }

        private async void RequestProposals(Workshop w,NarrativePurpose phase,Action back)
        {
            var cfg=archive.ai;
            var credential=aiSecrets.Get(cfg.provider,cfg.connection);
            if(cfg.provider==AIProvider.Local || string.IsNullOrWhiteSpace(credential))
            { ConfigureWriter(back); return; }
            Save();
            GoalPage("AI 行动预演",back);
            var draft=w.draft;
            var request=new CancellationTokenSource();
            aiRequest=request;
            Caption("Proposal goal",Brief(draft.subject,48),39,Paper,.718f,.851f);
            string job=phase==NarrativePurpose.RehearsalRisks?"梳理常见困难":phase==NarrativePurpose.RehearsalMethods?
                "为所选困难寻找应对办法":"把选择写成分镜提示词";
            var status=Caption("Proposal progress","正在"+job+"…",39,Amber,.50f,.68f);
            var info=WorkshopNote("Proposal info","可以返回取消。此时不会调用视频模型。",30,Mist,.34f,.5f);
            var close=GoalButton("Stop writing","返回并取消",back,.05f,.14f);
            try
            {
                var writer=new OnlineContentAdapter(cfg,credential,aiTransport??(aiTransport=new UnityAITransport()));
                string json=await writer.Rehearse(draft.Request(phase),request.Token);
                if(aiRequest!=request || request.IsCancellationRequested) return;
                draft.Accept(phase,json);
                Save();
                if(phase==NarrativePurpose.RehearsalScript) EditScript(w);
                else WorkshopChoices(w,phase==NarrativePurpose.RehearsalMethods,0);
            }
            catch(Exception ex)
            {
                if(status==null || !status.gameObject.activeInHierarchy) return;
                if(aiRequest!=request || request.IsCancellationRequested)
                {
                    status.text="已暂停生成";
                    info.text="原有选择已保留。返回后可以再次生成。";
                    close.GetComponentInChildren<Text>().text="返回预演";
                    return;
                }
                status.text=ex is OperationCanceledException?"已停止生成":"这次没有生成完整内容";
                info.text=ex is AIException error?(error.Code!=AIError.InvalidContent?error.Message:
                    phase==NarrativePurpose.RehearsalScript?"提示词缺失或超长。请重试。":"需至少 10 项不同的候选内容，办法要覆盖已选困难。请重试。"):"请稍后重试。";
                close.GetComponentInChildren<Text>().text="返回修改";
                GoalButton("Retry writer","重新生成",()=>RequestProposals(w,phase,back),.165f,.25f,primary:true);
                GoalButton("Change writer","检查文字 AI 配置",()=>ConfigureWriter(back),.263f,.329f,size:29);
            }
            finally
            {
                if(aiRequest==request) aiRequest=null;
                request.Dispose();
            }
        }

        private void WorkshopChoices(Workshop w,bool method,int page)
        {
            var d=w.draft;
            int count=method?d.methods.Length:d.risks.Length;
            var selected=method?d.methodPicks:d.riskPicks;
            void Here()=>WorkshopChoices(w,method,page);
            void Back()
            {
                Save();
                if(method) WorkshopChoices(w,false,0); else WorkshopStart(w);
            }
            GoalPage(method?"02   选择办法":"01   选择困难",Back);
            Caption("Choice title",method?"哪些办法适合你？":"你常遇到哪些困难？",46,Paper,.807f,.883f);
            var counter=Caption("Selection count","",29,Palette.Mint,.746f,.805f);
            Text nextLabel=null;
            void Refresh()
            {
                counter.text="可多选   ·   已选 "+selected.Count+" / "+count+
                    (method?"    覆盖 "+d.Covered+" / "+d.riskPicks.Count+" 项困难":"    只把勾选的内容带到下一轮");
                counter.color=Palette.Mint;
                if(nextLabel!=null && !method) nextLabel.text=d.methods.Length>0?"继续选择办法":"让 AI 提出应对办法";
            }
            Refresh();
            for(int n=page*5;n<Math.Min(count,page*5+5);n++)
            {
                int i=n;
                float y=.738f-(i%5)*.108f;
                var row=View.Rect(root,"Opportunity "+i,.061f,y-.098f,.939f,y);
                var surface=View.Panel(row,"Selection",Slate,0,0,1,1,18);
                var symbol=View.Label(row,"Number","",32,Amber,TextAnchor.MiddleCenter,.01f,0,.147f,1);
                var title=View.Label(row,"Proposal",Brief(method?d.methods[i].action:d.risks[i],36),34,Paper,
                    TextAnchor.MiddleLeft,.15f,.035f,.836f,.965f);
                title.supportRichText=false;
                title.resizeTextForBestFit=false;
                void Paint()
                {
                    bool on=selected.Contains(i);
                    symbol.text=on?"已选":(i+1).ToString("00");
                    symbol.fontSize=on?25:32;
                    symbol.color=on?Palette.Mint:Amber;
                    surface.color=on?new Color32(24,72,73,255):Slate;
                }
                Paint();
                Hit(row,"Pick "+i,()=>{ d.Toggle(method,i); Paint(); Refresh(); },0,0,.832f,1);
                var detail=Hit(row,"Inspect "+i,()=>ChoiceDetails(w,method,i,Here),.835f,0,1,1);
                View.Label(detail.transform,"Info",method?"依据":"全文",25,Mist,TextAnchor.MiddleCenter,0,0,1,1);
            }
            Pages(page,count,p=>{Save();WorkshopChoices(w,method,p);});
            Caption("Choice note",method?"点「依据」看必要条件和验证办法。":"至少 10 种办法。改选会重置后续内容。",24,Mist,.183f,.206f);
            nextLabel=GoalButton("Confirm selection",method?"用所选办法设计预演":d.methods.Length>0?"继续选择办法":"让 AI 提出应对办法",()=>{
                if(selected.Count==0) {counter.text="请先选择至少一项。";counter.color=Peach;return;}
                Save();
                if(method) FilmFormat(w);
                else if(d.methods.Length>0) WorkshopChoices(w,true,0);
                else RequestProposals(w,NarrativePurpose.RehearsalMethods,Here);
            },.023f,.109f,primary:true,size:34).GetComponentInChildren<Text>();
        }

        private void ChoiceDetails(Workshop w,bool method,int i,Action back)
        {
            var d=w.draft;
            GoalPage("第 "+(i+1)+" 项",back);
            Caption("Detail label",method?"我的应对动作":"可能遇到的困难",32,Amber,.807f,.877f);
            if(method)
            {
                var m=d.methods[i];
                GoalParagraph("Method action",m.action,37,.674f,.801f);
                Caption("Risk label","针对哪些困难",29,Mist,.617f,.672f);
                GoalParagraph("Risk mapping",string.Join("\n",m.forRisks.Select(r=>d.ChosenRisks[r-1])),32,.452f,.615f);
                Caption("Why label","必要条件与作用",29,Palette.Mint,.394f,.45f);
                GoalParagraph("Method reason",m.why,32,.294f,.394f);
                Caption("Check label","怎样验证",29,Palette.Mint,.237f,.29f);
                GoalParagraph("Method test",m.check,32,.136f,.235f);
            }
            else GoalParagraph("Obstacle detail",d.risks[i],42,.3f,.797f);
            GoalButton("Change selection",(method?d.methodPicks:d.riskPicks).Contains(i)?"取消选择":"选中这一项",
                ()=>{d.Toggle(method,i);Save();back();},.033f,.122f,primary:true);
        }
    }
}
