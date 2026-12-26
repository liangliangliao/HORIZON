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
        private void DrawSettings()
        {
            var p=archive.preferences;
            SettingsPanel("开奖演出",p.reducedMotion?"减弱动效已开启，保留行动结果":
                p.batterySaver?"省电画质会限制光效和粒子数量":"点下方主题预览，演示结果不入账");
            void Adjust(int row,string label,int bias,Action<int> set,int high=60)
            {
                float y=.714f-row*.079f;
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
            string[] ids={"jog","study","tidy","dinner","smalljob"};
            string[] names={"跑步","学习","整理","聚餐","帮忙"};
            for(int i=0;i<ids.Length;i++)
            {
                string id=ids[i]; float x=.06f+i*.178f;
                View.Label(overlay,"Theme "+id,names[i],26,Palette.Text,TextAnchor.MiddleCenter,x,.312f,x+.166f,.377f);
                View.Button(overlay,"Today "+id,"即时",()=>PreviewTheme(id,false),
                    x,.251f,x+.166f,.312f,Palette.Panel,Palette.Mint,23);
                View.Button(overlay,"Echo "+id,"回声",()=>PreviewTheme(id,true),
                    x,.18f,x+.166f,.241f,Palette.Panel,Palette.Gold,23);
            }
            View.Button(overlay,"Reset prize","恢复强度",()=>{
                p.drawPower=p.drawGlow=p.drawSparks=p.drawKick=p.drawVolume=0;
                ApplyPreferences(); Save(); DrawSettings();
            },.075f,.074f,.456f,.157f,Palette.Panel,Palette.Text,27);
            View.Button(overlay,"Back draw settings","返回设置",RenderSettings,
                .485f,.074f,.925f,.157f,Palette.Mint,Palette.Ink,30);
            View.RefreshText(overlay);
        }

        private bool themePreview;

        // Detached example. Do not choose a card, consume a saved take or claim a reward.
        private void PreviewTheme(string id,bool echo)
        {
            if(themePreview || busy || world.Cinematics.IsPlaying) return;
            var card=PracticeReward.ForAction(CardCatalog.FindById(id),1,12);
            var take=new PracticeTake {cardId=id,day=1,difficulty=2,routes="AB",pairedReveal=true,settleOnDueDay=true};
            const int budget=4320;
            PracticeReward.Allocate(take,budget,card.Now,card.Later,out var now,out var later);
            themePreview=true;
            SetPaused(false);
            if(echo)
            {
                var example=new DomainEvent {id="settings-"+id,title="回声预览",day=1+card.Delay,
                    kind=DomainEventKind.TimeEcho,tier=RewardTier.Major,detail="演示结果不会入账",
                    receipt=new RewardReceipt {action=card.Name,sourceDay=1,sourceCardId=id,resourcesRecorded=true,resources=later}};
                PlayMasterSpectacleCore(example,EndThemePreview,true);
                overlay.Find("Master title").GetComponent<Text>().text="演出预览 · 不入账";
                return;
            }
            BeginActionScene(PracticeFilms.For(id),"预览 · "+card.Name,EndThemePreview);
            practiceBack.gameObject.SetActive(false);
            var record=new ActionRecord {nodeId="settings-"+id,cardId=id,practice=take,practiceBudget=budget,actualNow=now};
            StartCoroutine(PreviewAction(practicePage,new PracticeRewardCinematic(record)));
        }

        private IEnumerator PreviewAction(RectTransform owner,PracticeRewardCinematic film)
        {
            yield return PlayPracticeRewardCinematic(owner,film);
            if(themePreview && practicePage==owner) EndThemePreview();
        }

        private void EndThemePreview()
        {
            if(!themePreview) return;
            themePreview=false;
            busy=false;
            practicePage=null;
            CloseMasterPage();
            SetPaused(true);
            DrawSettings();
        }
    }
}
