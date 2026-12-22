using System;
using System.Collections;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private PrizeDrawPanel prizePanel;

        private void AddPrizeEntry(float x0,float y0,float x1,float y1)
        {
            var receipt=archive.pendingFeedback;
            if(receipt==null || receipt.stardust<=0) return;
            Button open=null;
            void Refresh()
            {
                if(open==null) return;
                var restored=receipt.draw==null?null:new PrizeDraw(receipt);
                bool done=restored!=null && restored.Phase==DrawPhase.Complete;
                open.interactable=!done;
                open.GetComponentInChildren<Text>().text=done?"本局星辉  +"+restored.Score:
                    restored!=null && restored.Count>0?"继续开奖  ·  "+restored.Score+" 星辉":"翻牌开奖  ·  "+(receipt.stardust*100)+" 底分";
            }
            open=View.Button(root,"Play prize draw","",()=>{
                if(busy || overlay!=null || world.Cinematics.IsPlaying || archive.pendingFeedback!=receipt) return;
                ShowPrizeDraw(receipt,false,Refresh);
            },x0,y0,x1,y1,Palette.Gold,Palette.Ink,28);
            Refresh();
            if(archive.preferences.autoOpenDraw && (receipt.draw?.picks??0)==0 && !archive.ghostOpen)
                StartCoroutine(OpenAfterMovie(receipt,open,viewGeneration));
        }

        private IEnumerator OpenAfterMovie(FeedbackRecord receipt, Button entry,int generation)
        {
            yield return new WaitForSecondsRealtime(.34f);
            while(generation==viewGeneration && (busy || world.Cinematics.IsPlaying)) yield return null;
            if(generation==viewGeneration && overlay==null && entry!=null && entry.interactable &&
                receipt==archive.pendingFeedback && (receipt.draw?.picks??0)==0) entry.onClick.Invoke();
        }

        private void ShowPrizeDraw(FeedbackRecord receipt,bool demo,Action onClose)
        {
            if(prizePanel!=null) return;
            var previous=overlay;
            if(previous!=null) previous.gameObject.SetActive(false);
            overlay=View.Rect(root,"Star prize round",0,0,1,1);
            prizePanel=overlay.gameObject.AddComponent<PrizeDrawPanel>();
            prizePanel.Open(receipt,archive.preferences,world,demo,round=>{
                if(demo || receipt!=archive.pendingFeedback) return;
                round.Credit(receipt,archive.wallet);
                Save();
            },()=>{
                if(prizePanel==null) return;
                prizePanel.gameObject.SetActive(false);
                Destroy(prizePanel.gameObject);
                prizePanel=null;
                overlay=previous;
                if(previous!=null) previous.gameObject.SetActive(true);
                onClose?.Invoke();
            });
        }

        private void DrawSettings()
        {
            var p=archive.preferences;
            SettingsPanel("开奖演出",p.reducedMotion?"减弱动效已开启，保留数字和翻牌结果":
                p.batterySaver?"省电画质会限制光效和粒子数量":"总强度控制视觉效果，音量单独调节");
            void Adjust(int row,string label,int bias,Action<int> set,int high=60)
            {
                float y=.714f-row*.088f;
                int value=DrawTuning.Percent(Mathf.Min(high,bias));
                View.Label(overlay,label+" amount",label+"   "+value+"%",29,Palette.Text,
                    TextAnchor.MiddleLeft,.076f,y+.014f,.55f,y+.073f);
                View.Fill(overlay,"Track",Palette.Panel,.079f,y+.006f,.519f,y+.011f);
                View.Fill(overlay,"Intensity",Palette.Gold,.079f,y+.006f,.079f+.44f*value/(100+high),y+.011f);
                void Change(int delta)
                {
                    set(Mathf.Clamp(value+delta-100,-100,high));
                    ApplyPreferences(); Save(); DrawSettings();
                }
                View.Button(overlay,"Decrease "+row,"−",()=>Change(-10),.566f,y,.732f,y+.068f,
                    Palette.Panel,Palette.Text,36).interactable=value>0;
                View.Button(overlay,"Increase "+row,"+",()=>Change(10),.756f,y,.925f,y+.068f,
                    Palette.Panel,Palette.Mint,36).interactable=value<100+high;
            }
            Adjust(0,"总强度",p.drawPower,n=>p.drawPower=n);
            Adjust(1,"光晕与冲击波",p.drawGlow,n=>p.drawGlow=n);
            Adjust(2,"粒子与飞星",p.drawSparks,n=>p.drawSparks=n);
            Adjust(3,"镜头冲击",p.drawKick,n=>p.drawKick=n);
            Adjust(4,p.sound?"开奖音量":"开奖音量（静音）",p.drawVolume,n=>p.drawVolume=n,0);
            View.Button(overlay,"Auto prize","回执自动开奖   "+(p.autoOpenDraw?"开启":"关闭"),()=>{
                p.autoOpenDraw=!p.autoOpenDraw; Save(); DrawSettings();
            },.075f,.267f,.925f,.332f,Palette.Panel,p.autoOpenDraw?Palette.Mint:Palette.Text,27);
            View.Button(overlay,"Reset prize","恢复强度",()=>{
                p.drawPower=p.drawGlow=p.drawSparks=p.drawKick=p.drawVolume=0;
                ApplyPreferences(); Save(); DrawSettings();
            },.075f,.175f,.457f,.245f,Palette.Panel,Palette.Text,27);
            View.Button(overlay,"Preview prize","试玩开奖",()=>ShowPrizeDraw(new FeedbackRecord {
                kind=FeedbackKind.Deadline,runNumber=2,day=12,stardust=3
            },true,null),.48f,.175f,.925f,.245f,Palette.Gold,Palette.Ink,29);
            View.Button(overlay,"Back draw settings","返回设置",RenderSettings,
                .075f,.067f,.925f,.144f,Palette.Mint,Palette.Ink,30);
            View.RefreshText(overlay);
        }
    }
}
