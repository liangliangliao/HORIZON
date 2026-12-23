using System.Collections;
using System.Linq;
using Horizon.Game;
using Horizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon
{
    public sealed partial class HorizonApp
    {
        private RectTransform practicePage, practiceOptions;
        private Text practiceCaption, practiceHeading, practiceMeter, practiceCosts;
        private Image practiceSubtitle;
        private RectTransform practicePlaque;
        private Button practiceNext, practiceBack;
        private bool practiceCut, practiceBackground, skipPracticeReveal;
        private Button practiceSkip;

        private void OpenPractice(HorizonCardDrag drag, CardSpec card)
        {
            var film=PracticeFilms.For(card.Id);
            BeginActionScene(film,card.Name,LeavePractice);
            var draft=session.Practice;
            if(draft!=null && draft.cardId==card.Id && draft.day==session.Day && draft.Valid)
            {
                StartCoroutine(RunPractice(practicePage,drag,card,film));
                return;
            }
            practiceHeading.text=PracticeReward.Timing(card,session.ImmediateEffect(card))+" · 选择困难数";
            practiceCaption.text=film.Goal+"\n"+(card.Delay==0 ? "完成当天结清。" :
                session.Day+card.Delay>session.Deadline ? "后续超出本局，只结算当天变化。" :
                "后续在第 "+(session.Day+card.Delay)+" 天自动结算。");
            NewPracticeOptions();
            for(int i=1;i<=3;i++)
            {
                int difficulty=i;
                float x=.05f+(i-1)*.305f;
                string label=new[]{"轻松","标准","挑战"}[i-1]+" · "+i+" 道困难";
                View.Button(practiceOptions,"Practice difficulty "+i,label,()=>
                {
                    if(practiceOptions==null) return;
                    ClearPracticeOptions(); session.BeginPractice(card,difficulty); PersistMasterAction();
                    StartCoroutine(RunPractice(practicePage,drag,card,film));
                },x,.058f,x+.285f,.153f,Palette.Panel,Palette.Mint,28);
            }
        }

        private void BeginActionScene(PracticeScript film,string title,System.Action leave)
        {
            busy=true;
            skipPracticeReveal=false;
            practicePage=MasterPage("Practice film",title,leave);
            practicePage.Find("Master shade").GetComponent<Image>().color=Color.clear;
            practicePage.Find("Master back").gameObject.SetActive(false);
            practiceBack=practicePage.Find("Back master").GetComponent<Button>();
            practiceBack.transform.SetAsLastSibling();
            world.BeginPracticeSet(film);
            practiceSubtitle=View.Fill(practicePage,"Subtitle background",new Color(.014f,.03f,.05f,.95f),0,0,1,.33f);
            practiceCosts=null;
            practiceHeading=View.Label(practicePage,"Scene heading","选择挑战",24,Palette.Mint,TextAnchor.MiddleLeft,.07f,.272f,.94f,.318f);
            practiceCaption=View.Label(practicePage,"Action caption",film.Goal,37,Palette.Text,TextAnchor.MiddleLeft,.07f,.184f,.94f,.27f);
            practicePlaque=View.Panel(practicePage,"Prize readout",new Color(.042f,.031f,.075f,.95f),.16f,.785f,.84f,.878f,24).rectTransform;
            View.Fill(practicePlaque,"Engraved lower edge",Palette.Gold,.12f,.035f,.88f,.061f);
            practicePlaque.gameObject.SetActive(false);
            int counterSize=78;
            practiceMeter=View.Label(practicePage,"Reward counter","",counterSize,Palette.Gold,TextAnchor.MiddleCenter,.18f,.796f,.82f,.869f);
            CinematicTypography.Upgrade(practiceMeter,true);
            CinematicTypography.Emboss(practiceMeter);
            CinematicTypography.Present(practiceMeter,Palette.Gold,.60f,.13f,.8f,true);
            practiceNext=View.Button(practicePage,"Next shot","下一镜",()=>practiceCut=true,.71f,.032f,.94f,.099f,Palette.Panel,Palette.Text,24);
            practiceNext.gameObject.SetActive(false);
            practiceSkip=View.Button(practicePage,"Skip practice reward","跳过开奖",()=>skipPracticeReveal=true,
                .06f,.032f,.36f,.099f,Palette.Panel,Palette.Text,24);
            practiceSkip.gameObject.SetActive(false);
        }

        private void NewPracticeOptions()
        { ClearPracticeOptions(); practiceOptions=View.Rect(practicePage,"Practice options",0,0,1,1); }
        private void ClearPracticeOptions()
        {
            if(practiceOptions==null) return;
            practiceOptions.gameObject.SetActive(false); Destroy(practiceOptions.gameObject); practiceOptions=null;
        }
        private void LeavePractice()
        {
            if(practicePage==null) return;
            practicePage=null; ClearPracticeOptions();
            if(!session.HasChosen) session.AbandonPractice();
            PersistMasterAction(); CloseMasterPage();
            if(archive.pendingFeedback!=null) ShowFeedback(); else BuildBoard();
        }
        private IEnumerator FilmBeat(RectTransform owner,PracticeShot shot,float duration,string heading,string caption,
            PracticeMove move,int beat,int axis=-1,int ticks=0)
        {
            if(owner!=practicePage || owner==null) yield break;
            practiceHeading.text=heading; practiceCaption.text=caption;
            practiceNext.gameObject.SetActive(true); practiceCut=false;
            float elapsed=0;
            while(owner==practicePage && owner!=null)
            {
                if(shot>=PracticeShot.Charge && skipPracticeReveal) break;
                if(!practiceBackground && !userPaused)
                {
                    elapsed+=Mathf.Min(.1f,Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime);
                    float p=practiceCut?1:Mathf.Clamp01(elapsed/duration);
                    world.SamplePractice(shot,p,move,beat);
                    if(shot>=PracticeShot.Charge && !archive.preferences.reducedMotion)
                        CinematicTypography.Sweep(practiceMeter,p*2.3f);
                    if(axis>=0)
                    {
                        float landing=archive.preferences.reducedMotion ? 1f : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.88f,p));
                        int displayed=Mathf.FloorToInt(Mathf.Abs(ticks)*landing);
                        practiceMeter.color=ticks<0 ? Palette.Coral : Palette.Gold;
                        practiceMeter.text=PracticeReward.Names[axis]+" "+(ticks<0?"−":"+")+PracticeReward.Format(displayed);
                    }
                    if(p>=1) break;
                }
                yield return null;
            }
            if(owner==practicePage && owner!=null) practiceNext.gameObject.SetActive(false);
        }

        private IEnumerator RunPractice(RectTransform owner,HorizonCardDrag drag,CardSpec card,PracticeScript film)
        {
            var take=session.Practice;
            yield return FilmBeat(owner,PracticeShot.Establish,3.1f,"目标",film.Goal,film.MoveA,0);
            if(owner!=practicePage || owner==null) yield break;
            if(take.routes.Length>0)
            {
                int last=take.routes.Length-1; bool b=take.routes[last]=='B';
                yield return FilmBeat(owner,PracticeShot.Route,2.8f,"继续上次的行动",film.Route(last,b),film.Move(last,b),last);
            }
            while(owner==practicePage && owner!=null && !take.Complete)
            {
                int beat=take.routes.Length;
                string obstacle="困难 "+(beat+1)+" / "+take.difficulty;
                yield return FilmBeat(owner,PracticeShot.Setback,3.1f,obstacle,film.Hurdle(beat),film.MoveA,beat);
                if(owner!=practicePage || owner==null) yield break;
                practiceHeading.text=obstacle+"　·　你决定怎么做？";
                NewPracticeOptions();
                bool picked=false, second=false;
                for(int i=0;i<2;i++)
                {
                    bool b=i==1; float y=b?.020f:.102f;
                    View.Button(practiceOptions,"Practice route "+(b?"B":"A"),(b?"B　":"A　")+film.Route(beat,b),
                        ()=>{if(picked) return; picked=true; second=b; session.PickPracticeRoute(b); PersistMasterAction(); ClearPracticeOptions();},
                        .055f,y,.945f,y+.071f,Palette.Panel,b?Palette.Text:Palette.Mint,28);
                }
                while(!picked && owner==practicePage && owner!=null) yield return null;
                if(owner!=practicePage || owner==null) yield break;
                yield return FilmBeat(owner,PracticeShot.Route,3.2f,second?"你的选择 · B":"你的选择 · A",
                    film.Route(beat,second),film.Move(beat,second),beat);
            }
            if(owner!=practicePage || owner==null) yield break;
            int finalBeat=take.difficulty-1;
            float finishSeconds=2.0f;
            yield return FilmBeat(owner,PracticeShot.Success,finishSeconds,"完成 · "+card.Name,film.Success,film.Move(finalBeat,take.routes[finalBeat]=='B'),finalBeat);
            if(owner!=practicePage || owner==null) yield break;
            // The action has reached its outcome. Persist the receipt before showing any reveal.
            practiceBack.gameObject.SetActive(false);
            ActionRecord action=CommitPracticeCard(card);
            yield return PlayPracticeRewardCinematic(owner,new PracticeRewardCinematic(action));
            if(owner!=practicePage || owner==null) yield break;
            practiceSkip.gameObject.SetActive(false);
            practicePlaque.gameObject.SetActive(false);
            if(practiceCosts!=null)
            {
                practiceCosts.gameObject.SetActive(false);
                practiceSubtitle.color=new Color(.014f,.03f,.05f,.85f);
            }
            practiceHeading.text="完成凭证 +1 星尘 · 今日已结算";
            practiceCaption.text=PracticeReward.Label(action.actualNow)+"\n"+PracticeReward.EchoReceipt(action,session.Deadline).Replace('\n',' ');
            practiceMeter.text="";
            NewPracticeOptions();
            View.Button(practiceOptions,"Finish practice","查看行动回执",()=>
            {
                ClearPracticeOptions(); practicePage=null; CloseMasterPage();
                StartCoroutine(ResolveChoice(drag,card,action));
            },.16f,.04f,.84f,.14f,Palette.Mint,Palette.Ink,32);
        }

        private IEnumerator PlayPracticeRewardCinematic(RectTransform owner,PracticeRewardCinematic film)
        {
            var reveal=CinematicRevealGraphic.Attach(owner,practiceSubtitle.transform.GetSiblingIndex());
            var flight=PrizeFlightGraphic.Attach(owner,practiceSubtitle.transform.GetSiblingIndex());
            practiceSubtitle.color=Color.clear;
            var meter=(RectTransform)practiceMeter.transform;
            meter.anchorMin=new Vector2(.075f,.329f);
            meter.anchorMax=new Vector2(.925f,.483f);
            practiceMeter.color=new Color(1,.74f,.14f);
            CinematicTypography.ScoreLayout(practiceMeter,true);
            CinematicTypography.Size(practiceMeter,film.GainCount<2?126:film.GainCount==2?98:film.GainCount==3?74:53);
            practiceCosts=View.Label(owner,"Practice cost","",29,Palette.Coral,TextAnchor.MiddleCenter,.07f,.104f,.93f,.153f);
            practiceCaption.text="";
            practiceHeading.alignment=TextAnchor.MiddleCenter;
            practiceHeading.resizeTextMaxSize=40;
            practiceHeading.fontSize=40;
            practiceHeading.text=film.Theme.First;
            practiceSkip.GetComponentInChildren<Text>().text=themePreview?"结束预览":"查看回执";
            practiceSkip.gameObject.SetActive(true);
            Button focus=RewardChargeButton(owner);
            world.BeginPracticeRewardCinematic(film);
            float time=archive.preferences.reducedMotion?PracticeRewardCinematic.GainTime:0;
            while(owner==practicePage && owner!=null && !skipPracticeReveal)
            {
                if(!practiceBackground && !userPaused)
                {
                    bool reduced=archive.preferences.reducedMotion;
                    PracticeRewardCinematicFrame frame=film.Sample(time,reduced);
                    focus.gameObject.SetActive(!reduced && time>=.72f && time<PracticeRewardCinematic.HoldTime);
                    world.SamplePracticeRewardCinematic(film,frame);
                    float pose=Mathf.Min(time,PracticeRewardCinematic.HoldTime);
                    float charge=frame.Charge;
                    float effectAge=frame.Age<0?pose-PracticeRewardCinematic.ReleaseTime:frame.Age;
                    reveal.Sample(effectAge,charge,frame.Release,film.Seed,world.CaseRevealOrigin,false,reduced);
                    float resultAge=time-PracticeRewardCinematic.GainTime;
                    var score=new PrizeFlight(time,false,film.GainCount,reduced);
                    flight.Sample(score,film.Theme,world.CaseRevealOrigin,film.Seed);
                    float receiptLight=reduced?1:ImmersiveMotion.Smooth((resultAge+.02f)/.19f);
                    practiceSubtitle.color=new Color(.014f,.03f,.05f,.51f*receiptLight);
                    string gains=film.Changes(time,true,reduced), cost=film.Changes(time,false,reduced);
                    if(!film.HasGain && resultAge>=0) gains="今日暂无新增";
                    practiceMeter.text=gains;
                    if(film.GainCount>=4 && gains.Length>0)
                        CinematicTypography.Size(practiceMeter,gains.Contains("　")?52:76);
                    float emphasis=ImmersiveMotion.Punch(resultAge,.34f);
                    for(int axis=0;axis<6;axis++)
                        if(film.TicksAt(axis)>0) emphasis=Mathf.Max(emphasis,.71f*ImmersiveMotion.Punch(time-film.ContactTime(axis),.21f));
                    meter.localScale=Vector3.one*(reduced?1:1+(.15f*emphasis+.054f*score.ScorePulse)*VisualPreferences.Draw.Kick);
                    practiceCosts.text=cost.Length>0?"本次付出　"+cost:"";
                    practiceHeading.text=PracticeRewardStage(film,time,reduced);
                    practiceHeading.color=frame.Age<0?Color.Lerp(Palette.Mint,Palette.Gold,charge):Palette.Gold;
                    CinematicTypography.Sweep(practiceMeter,reduced?-1:time-PracticeRewardCinematic.GainTime);
                    if(time>=PracticeRewardCinematic.Duration) break;
                    time=Mathf.Min(PracticeRewardCinematic.Duration,time+
                        Mathf.Min(.1f,Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime));
                }
                yield return null;
            }
            if(reveal!=null) reveal.Clear();
            if(focus!=null) Destroy(focus.gameObject);
            if(flight!=null) Destroy(flight.gameObject);
            if(owner==practicePage && owner!=null)
            {
                CinematicTypography.ScoreLayout(practiceMeter,false);
                CinematicTypography.Size(practiceMeter,78);
                practiceHeading.alignment=TextAnchor.MiddleLeft;
                practiceHeading.fontSize=24;
                practiceHeading.resizeTextMaxSize=24;
                practiceHeading.color=Palette.Mint;
            }
            if(owner==practicePage && owner!=null && skipPracticeReveal)
                world.SamplePracticeRewardCinematic(film,film.Sample(PracticeRewardCinematic.Duration,archive.preferences.reducedMotion),playCues:false);
        }

        private static string PracticeRewardStage(PracticeRewardCinematic film,float time,bool reduced)
        {
            if(reduced || time>=PracticeRewardCinematic.CostTime) return "今日已入账";
            if(time>=PracticeRewardCinematic.PrizeTime) return film.HasGain?"成果特写":"今日结算";
            return film.Theme.Caption(time,false);
        }
    }
}
