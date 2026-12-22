using System;
using Horizon.Game;
using UnityEngine;
using UnityEngine.UI;
using Sound = Horizon.UI.HorizonWorld3D.PrizeSound;

namespace Horizon.UI
{
    public sealed class PrizeDrawPanel : MonoBehaviour
    {
        private readonly Button[] cards = new Button[PrizeDraw.Slots];
        private readonly Text[] faces = new Text[PrizeDraw.Slots];
        private readonly Graphic[] enamel = new Graphic[PrizeDraw.Slots];
        private static readonly Color Purple = new Color(.153f,.082f,.355f);
        private static readonly Color Brass = new Color(1,.685f,.20f);
        private RectTransform stage;
        private Text headline, readout, status, count, primaryText, secondaryText;
        private Button primary, secondary;
        private PrizeSkyGraphic dial, trails;
        private CinematicRevealGraphic field;
        private AudioSource voice;
        private HorizonWorld3D world;
        private PlayerPreferences options;
        private PrizeDraw draw;
        private DrawTiming timing;
        private Action<PrizeDraw> save;
        private Action close;
        private bool animating, automatic, suspended, revealed, preview;
        private float clock, elapsed, wait, finish = -1;
        private int displayed = -1;

        public void Open(FeedbackRecord receipt, PlayerPreferences settings, HorizonWorld3D source,
            bool demo, Action<PrizeDraw> persist, Action exit)
        {
            draw = new PrizeDraw(receipt);
            options = settings; world = source; preview = demo;
            save = persist; close = exit;
            automatic = demo || settings.autoOpenDraw;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false; voice.spatialBlend = 0;
            RectTransform surface = (RectTransform)transform;
            View.Fill(surface,"Night backdrop",new Color(.019f,.012f,.083f),0,0,1,1,true);
            stage = View.Rect(surface,"Prize stage",0,0,1,1);
            dial = PrizeSkyGraphic.Make(stage,false);
            field = CinematicRevealGraphic.Attach(stage,1);
            string type = demo ? "演出预览" : receipt.kind == FeedbackKind.Deadline ? "终局成果" :
                receipt.kind == FeedbackKind.Echoes ? "回声抵达" : "行动完成";
            Caption(stage,"Prize chapter",type+"   /   星辉开奖",32,Palette.Gold,.04f,.931f,.66f,.982f);
            count=Caption(stage,"Chances","",26,Palette.Mint,.66f,.931f,.966f,.982f);
            View.Line(stage,new Color(.69f,.48f,.27f,.75f),.07f,.92f,.93f,.92f);
            status=Caption(stage,"Prize cue","",31,Palette.Text,.03f,.852f,.97f,.908f);
            headline=Metal(stage,"Prize face",96,.626f,.796f);
            for (int i=0;i<cards.Length;i++)
            {
                int slot=i;
                float x=i<4?.1775f+.215f*i:.285f+.215f*(i-4), y=i<4?.525f:.394f;
                Button b=cards[i]=View.Button(stage,"Reveal star "+i,"",()=>Select(slot),
                    x-.092f,y-.055f,x+.092f,y+.055f,Brass,Palette.Text);
                b.transition=Selectable.Transition.None;
                var inset=enamel[i]=View.Panel(b.transform,"Sapphire face",Purple,.026f,.021f,.974f,.979f,18);
                View.Line(inset.transform,Palette.Gold,.25f,.802f,.75f,.802f,.009f);
                View.Line(inset.transform,Palette.Gold,.25f,.18f,.75f,.18f,.009f);
                faces[i]=Caption(inset.transform,"Seal",(slot+1).ToString("00"),43,Palette.Gold,.026f,.17f,.974f,.84f);
                faces[i].fontStyle=FontStyle.Bold;
            }
            trails=PrizeSkyGraphic.Make(stage,true);
            View.Panel(stage,"Vault rim",Brass,.142f,.201f,.858f,.294f,45);
            View.Panel(stage,"Vault enamel",new Color(.19f,.032f,.069f),.147f,.204f,.853f,.291f,42);
            readout=Metal(stage,"Shine total",68,.205f,.289f);
            Caption(stage,"Draw terms",demo?"预览局 · 不计入存档":
                "底分 "+draw.Initial+"  ·  加分、倍增、三连、停牌  ·  星辉单独累计",
                23,Palette.Muted,.026f,.142f,.974f,.194f);
            secondary=View.Button(surface,"Prize alternative","",Alternative,.062f,.043f,.439f,.124f,Palette.Panel,Palette.Text,28);
            primary=View.Button(surface,"Prize primary","",Primary,.46f,.043f,.938f,.124f,Palette.Gold,Palette.Ink,32);
            secondaryText=secondary.GetComponentInChildren<Text>();
            primaryText=primary.GetComponentInChildren<Text>();
            for(int i=0;i<draw.Count;i++) Expose(draw.Step(i));
            Idle(false);
            View.RefreshText(surface);
        }

        private static Text Caption(Transform parent,string name,string text,int size,Color color,
            float x,float y,float right,float top) =>
            View.Label(parent,name,text,size,color,TextAnchor.MiddleCenter,x,y,right,top);

        private static Text Metal(Transform parent,string name,int size,float bottom,float top)
        {
            var t=Caption(parent,name,"",size,Brass,.10f,bottom,.90f,top);
            CinematicTypography.Upgrade(t,true);
            CinematicTypography.Emboss(t);
            CinematicTypography.Present(t,Palette.Gold,.26f,.19f,1,true);
            return t;
        }

        private void Play(Sound sound,float gain)
        {
            if(suspended || !options.sound || VisualPreferences.Draw.Volume<=0) return;
            voice.PlayOneShot(world.PrizeClip(sound),gain*VisualPreferences.Draw.Volume);
        }

        private void Amount(int value)
        {
            if(value==displayed) return;
            displayed=value;
            readout.text=value.ToString();
        }

        private void Expose(PrizeStep step)
        {
            int i=step.Slot;
            faces[i].text=step.Label;
            faces[i].color=step.Face==PrizeFace.Stop?Palette.Coral:step.Multiplier?Palette.Gold:Palette.Mint;
            enamel[i].color=step.Multiplier?new Color(.31f,.057f,.058f):Palette.Deep;
            cards[i].targetGraphic.color=faces[i].color;
            cards[i].interactable=false;
        }

        private void Idle(bool celebrate)
        {
            animating=false;
            stage.anchoredPosition=Vector2.zero;
            field.Clear();
            headline.rectTransform.localScale=readout.rectTransform.localScale=Vector3.one;
            Amount(draw.Score);
            for(int i=0;i<cards.Length;i++)
            {
                cards[i].interactable=draw.Phase==DrawPhase.Select && !draw.Opened(i);
                cards[i].transform.localRotation=Quaternion.identity;
                cards[i].transform.localScale=Vector3.one;
            }
            count.text="已翻  "+draw.Count+" / "+draw.Limit;
            wait=draw.Count==0?1.65f:.58f;
            bool done=draw.Phase==DrawPhase.Complete;
            bool decide=draw.Phase==DrawPhase.Decide;
            headline.text=done?draw.Score.ToString():decide?"停牌":draw.Count>0?draw.Last.Label:"?";
            headline.color=decide?Palette.Coral:Brass;
            if(done)
            {
                status.text=preview?"演出结束 · 预览不入账":"本局星辉已收下";
                primaryText.text=preview?"返回设置":"查看回执";
                if(celebrate) { finish=0; Play(Sound.Finale,.73f); }
            }
            else if(decide)
            {
                automatic=false;
                status.text="保留当前星辉，还可以免费续开一次";
                primaryText.text="免费续开";
            }
            else
            {
                status.text=automatic?"自动翻牌中 · 点牌可自己选":"选一张牌，揭开下一份奖励";
                primaryText.text=automatic?"切换手动":"自动翻牌";
            }
            secondary.gameObject.SetActive(!done);
            secondaryText.text=decide?"收下当前分":"快速结算";
        }

        private void Select(int slot)
        {
            if(animating || suspended || !draw.Pick(slot)) return;
            save(draw);
            timing=new DrawTiming(draw.Last);
            elapsed=0; animating=true; revealed=false;
            status.text="第 "+draw.Count+" 次  ·  星光汇聚";
            headline.text="?"; headline.color=Palette.Gold;
            secondaryText.text="快速结算";
            if(!options.reducedMotion) Play(Sound.Wind,.57f);
        }

        private void Primary()
        {
            if(suspended) return;
            if(!animating && draw.Phase==DrawPhase.Complete) { close(); return; }
            if(!animating && draw.Phase==DrawPhase.Decide)
            {
                if(draw.Continue()) { save(draw); Idle(false); }
                return;
            }
            automatic=!automatic;
            primaryText.text=automatic?"切换手动":"自动翻牌";
            if(!animating)
            {
                if(automatic) Select(draw.NextSlot);
                else Idle(false);
            }
        }

        private void Alternative()
        {
            if(suspended || (!animating && draw.Phase==DrawPhase.Complete)) return;
            voice.Stop();
            if(!animating && draw.Phase==DrawPhase.Decide) draw.Bank();
            else draw.FastFinish();
            save(draw);
            for(int i=0;i<draw.Count;i++) Expose(draw.Step(i));
            Idle(false);
        }

        // Back can leave an unfinished ticket. Never turn a back press into a pick.
        public void Leave() { voice.Stop(); close(); }
        private void OnApplicationPause(bool value)
        {
            suspended=value;
            if(voice==null) return;
            if(value) voice.Pause(); else voice.UnPause();
        }

        private void Update()
        {
            if(suspended || draw==null || !preview && VisualPreferences.Paused) return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.08f);
            var fx=VisualPreferences.Draw;
            clock+=dt;
            if(finish>=0 && finish<1.5f)
            {
                float old=finish; finish+=dt;
                if(old<1.36f)
                    field.Sample(finish,0,EnergyRelease.Sample(finish,1),.53f,new Vector2(.5f,PrizeSkyGraphic.OriginY),false,options.reducedMotion);
                float punch=Mathf.Sin(Mathf.Min(1,finish/.41f)*Mathf.PI);
                headline.rectTransform.localScale=Vector3.one*(1+.27f*punch*fx.Kick);
            }
            if(!animating && automatic && draw.Phase==DrawPhase.Select && (wait-=dt)<=0) Select(draw.NextSlot);
            if(animating) Animate(dt);
            else if(draw.Phase==DrawPhase.Select)
            {
                for(int i=0;i<cards.Length;i++) if(!draw.Opened(i))
                {
                    var b=cards[i];
                    float pulse=Mathf.Sin(clock*3-i*.62f);
                    b.transform.localRotation=Quaternion.Euler(0,0,fx.Kick*(pulse*1.7f+(3-i)*.88f));
                    b.targetGraphic.color=Color.Lerp(Palette.Gold,Palette.Mint,(.5f+.5f*pulse)*fx.Light);
                }
            }
            dial.Sample(clock,animating,timing,elapsed,finish,draw.Count);
            trails.Sample(clock,animating,timing,elapsed,finish,draw.Count);
            CinematicTypography.Sweep(headline,fx.Light>0?clock:-1);
            CinematicTypography.Sweep(readout,fx.Light>0?clock+.45f:-1);
        }

        private void Animate(float dt)
        {
            var fx=VisualPreferences.Draw;
            float prev=elapsed;
            elapsed=Mathf.Min(timing.End,elapsed+(options.reducedMotion?dt*6:dt));
            float age=elapsed-timing.Impact;
            var step=timing.Step;
            var card=cards[step.Slot].transform;
            float charge=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/(timing.Impact-.16f)));
            float turn=Mathf.Clamp01((age+.21f)/.42f);
            float flip=turn<.5f?turn*180:turn*180-180;
            float strain=age<-.14f?charge*charge:0;
            card.localRotation=Quaternion.Euler(0,fx.Kick>0?flip:0,fx.Kick*strain*5*Mathf.Sin(elapsed*53));
            card.localScale=Vector3.one*(1+fx.Kick*(.19f*charge*(1-turn)+.15f*Mathf.Sin(Mathf.PI*turn)));
            float seed=(step.Slot+1)*.127f;
            bool stop=timing.Hits==0;
            field.Sample(age<0?Mathf.Min(age,-.14f):age,charge,
                EnergyRelease.Sample(age,stop?.51f:step.Multiplier?1:.84f),seed,
                new Vector2(.5f,PrizeSkyGraphic.OriginY),stop,options.reducedMotion);
            if(!options.reducedMotion)
            {
                for(int i=0;i<3;i++)
                {
                    float at=timing.Impact*(i==0?.24f:i==1?.54f:.76f);
                    if(prev<at && elapsed>=at) Play(Sound.Latch,.41f+i*.13f);
                }
                if(prev<timing.Impact-.13f && age>=-.13f) voice.Stop();
            }
            if(!revealed && age>=0)
            {
                revealed=true; Expose(step);
                headline.text=step.Label;
                headline.color=stop?Palette.Coral:Brass;
                status.text=stop?"停牌 · 已得星辉保留":timing.Hits==3?"三连  ·  150  +  300  +  600":
                    step.Before+"  "+step.Label;
                if(!options.reducedMotion)
                {
                    Play(Sound.Hit,stop?.39f:.83f);
                    MasterHaptics.Cue(26,step.Multiplier?145:85,options);
                }
                if(stop) Play(Sound.Rest,.68f);
                else if(step.Multiplier) Play(Sound.Double,.69f);
            }
            float kick=age<0?0:Mathf.Exp(-age*9)*fx.Kick;
            stage.anchoredPosition=new Vector2(Mathf.Sin(age*74),Mathf.Cos(age*82))*kick*12;
            headline.rectTransform.localScale=Vector3.one*(1+kick*.42f);
            float pop=0;
            for(int i=0;i<timing.Hits;i++)
            {
                float at=timing.Contact(i);
                if(prev<at && elapsed>=at && (!options.reducedMotion || i==0))
                    Play(Sound.Chime,.50f+i*.092f);
                pop=Mathf.Max(pop,Mathf.Sin(Mathf.PI*Mathf.Clamp01((elapsed-at)/.24f)));
            }
            readout.rectTransform.localScale=Vector3.one*(1+.20f*pop*fx.Kick);
            Amount(timing.Counter(elapsed));
            if(elapsed>=timing.End) Idle(true);
        }
    }
}
