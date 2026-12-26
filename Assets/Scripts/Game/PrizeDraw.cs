using System;

namespace Horizon.Game
{
    // Offsets keep missing fields in old JsonUtility saves at 100%.
    public readonly struct DrawTuning
    {
        public readonly float Light, Sparks, Kick, CueLevel, Volume;
        public static int Percent(int bias) => 100 + Math.Max(-100, Math.Min(60, bias));
        public DrawTuning(PlayerPreferences p)
        {
            float master = p.reducedMotion ? 0 : Percent(p.drawPower) * .01f;
            Light = Math.Min(p.batterySaver ? .75f : 1.65f, master * Percent(p.drawGlow) * .01f);
            Sparks = Math.Min(p.batterySaver ? .4f : 1.6f, master * Percent(p.drawSparks) * .01f);
            Kick = Math.Min(1.5f, master * Percent(p.drawKick) * .01f);
            CueLevel = Math.Min(1, Percent(p.drawVolume) * .01f);
            Volume = p.sound ? CueLevel : 0;
        }
    }

    public enum RevealMotif { Finish, Pages, Room, Bloom, Workshop, Route, Connection, Savings,
        Rest, Screen, Stage, Table, Writing, Trace, Toast, Dispatch }

    // Persist the identity, never a scene reference or an outcome-dependent choice of motif.
    public readonly struct RevealTheme
    {
        public readonly RevealMotif Motif;
        public readonly PracticeProp Prop;
        public readonly string CardId, First, Second, Third, Today, Later;

        private RevealTheme(string id, PracticeProp prop, RevealMotif motif,
            string first, string second, string third, string today, string later)
        {
            CardId=id; Prop=prop; Motif=motif;
            First=first; Second=second; Third=third; Today=today; Later=later;
        }

        public static RevealTheme FromReceipt(RewardReceipt receipt) =>
            receipt==null || receipt.sourceDay<=0 ? For(null) : For(receipt.sourceCardId,receipt.action);

        public static RevealTheme For(string id, string legacyName=null)
        {
            PracticeScript film=null;
            foreach(string key in PracticeFilms.Ids)
            {
                if(key!=id && (!string.IsNullOrEmpty(id) || string.IsNullOrEmpty(legacyName) ||
                    CardCatalog.FindById(key)?.Name!=legacyName)) continue;
                film=PracticeFilms.For(key);
                break;
            }
            if(film==null) return new RevealTheme("",PracticeProp.Note,RevealMotif.Trace,
                "拾起印记","沿着来路","最后一段","留下印记","印记重现");
            RevealTheme Create(RevealMotif motif,string a,string b,string c,string today,string echo) =>
                new RevealTheme(film.Id,film.Prop,motif,a,b,c,today,echo);
            switch(film.Id)
            {
                case "dinner": return Create(RevealMotif.Toast,"斟好热茶","两杯靠近","再近一点","碰杯","暖意又回来了");
                case "smalljob": return Create(RevealMotif.Dispatch,"货物装箱","合上箱盖","封好最后一边","完成交接","签收单回来了");
                case "jog": return Create(RevealMotif.Finish,"踏上跑道","脚步加快","只差一步","冲过终点","脚印连成新路线");
                case "tidy": return Create(RevealMotif.Room,"清出地板","物品归架","拉开窗帘","晨光入室","窗边腾出了空间");
                case "garden": return Create(RevealMotif.Bloom,"破土","抽枝","花苞轻颤","迎光绽放","花开满枝");
                case "scroll": case "play": case "episode":
                    return Create(RevealMotif.Screen,"点亮屏幕","画面交叠","最后一帧","画面定格","屏幕再次亮起");
            }
            switch(film.Set)
            {
                case PracticeSet.Library: return Create(RevealMotif.Pages,"翻到这一页","找到线索","还差一笔","线索贯通","旧知连成答案");
                case PracticeSet.Street: return Create(RevealMotif.Route,"认出路标","经过路口","前方转弯","路线展开","旧路延伸");
                case PracticeSet.Cafe: return Create(RevealMotif.Connection,"发出讯息","等待回应","即将接通","两端相连","那次对话的回音");
                case PracticeSet.Workshop: return Create(RevealMotif.Workshop,"零件归位","齿轮啮合","最后一转","作品启动","飞轮重新转动");
                case PracticeSet.Bedroom: return Create(RevealMotif.Rest,"慢下来","深呼吸","天色渐亮","迎来清晨","又见晨光");
                case PracticeSet.Shop: return Create(RevealMotif.Savings,"收拢零钱","一笔一笔","最后一笔","账目结清","旧账揭晓");
                case PracticeSet.Stage: return Create(RevealMotif.Stage,"灯光渐暗","聚光交汇","最后一拍","全场点亮","余音再起");
                case PracticeSet.Kitchen: return Create(RevealMotif.Table,"摆好餐具","热气升起","即将入席","举杯","餐桌又暖了");
                default: return Create(RevealMotif.Writing,"展开手稿","逐行写下","最后一行","落笔成篇","手稿再次展开");
            }
        }

        public string Caption(float time,bool echo)
        {
            if(time>=RevealRhythm.Impact(echo)) return "揭晓 · "+(echo?Later:Today);
            if(time>=RevealRhythm.Hold(echo)) return "即将开启";
            if(time>=RevealRhythm.At(2,echo)) return Third;
            if(time>=RevealRhythm.At(1,echo)) return Second;
            return First;
        }
    }

    // The first answer is how many positive entries landed. Amounts are
    // revealed by the existing receipt clock. Never use the count as a multiplier.
    public readonly struct PrizeFlight
    {
        public readonly float Time, Age, Charge, Beat, Title, ScorePulse, HitAge;
        public readonly int Gains;
        public readonly bool Echo, Still;
        public PrizeFlight(float seconds,bool echo,int gains,bool still)
        {
            Echo=echo;
            Still=still;
            float age=seconds-RevealRhythm.Impact(echo);
            Time=age<0?Math.Min(seconds,RevealRhythm.Hold(echo)):seconds;
            Age=Time-RevealRhythm.Impact(echo);
            Charge=still?0:RevealRhythm.Charge(Time,echo);
            Beat=still?0:RevealRhythm.Peak(Time,echo);
            Gains=age>=0 || still?Math.Max(0,gains):0;
            float first=echo?RecordedEchoStory.RevealAt:PracticeRewardCinematic.GainTime;
            Title=still || age<0?0:ImmersiveMotion.Smooth(age/.14f)*(1-ImmersiveMotion.Smooth((seconds-first+.38f)/.33f));
            float hit=seconds-first;
            float power=0;
            for(int i=0;i<Gains;i++)
            {
                float enter=echo?RecordedEchoStory.ResultShownAt(i,gains):first+i*PracticeRewardCinematic.ObjectSpacing;
                float contact=echo?RecordedEchoStory.ResultContactAt(i,gains):
                    PracticeRewardCinematic.LandingTime+i*PracticeRewardCinematic.ObjectSpacing;
                if(seconds>=enter) hit=Math.Min(hit,seconds-enter);
                if(seconds>=contact) hit=Math.Min(hit,seconds-contact);
                power=Math.Max(power,Math.Max(ImmersiveMotion.Crest(seconds,enter-.042f,enter+.075f,enter+.46f),
                    ImmersiveMotion.Crest(seconds,contact-.062f,contact+.051f,contact+.52f)));
            }
            HitAge=hit;
            ScorePulse=still?0:power;
        }
    }

    // Three action beats, a recoil, then five tightening beats. The clock never sees the outcome.
    public static class RevealRhythm
    {
        public const int Count=8;
        public const float Silence=.40f;
        // The last five beats fit the remaining time in both stories.
        private static readonly float[] Returns={.325f,.576f,.771f,.899f,.969f};
        public static float Impact(bool echo) => echo?RecordedEchoStory.ImpactAt:PracticeRewardCinematic.ReleaseTime;
        public static float Hold(bool echo) => echo?RecordedEchoStory.HoldAt:PracticeRewardCinematic.HoldTime;
        public static float At(int index,bool echo)
        {
            if(index<3) return echo?RecordedEchoStory.GuideAt(index):PracticeRewardCinematic.LatchTime(index);
            float start=At(2,echo);
            return start+(Hold(echo)-start)*Returns[index-3];
        }

        // Actions with six physical steps use alternating beats in the coda.
        public static float Step(int index,bool echo) => At(index<4?index:2*index-3,echo);

        public static float Breath(float time,bool echo)
        {
            float third=At(2,echo);
            return ImmersiveMotion.Crest(time,third+.20f,third+.58f,At(3,echo));
        }

        public static float CloseUp(float time,bool echo)
        {
            float pose=Math.Min(time,Hold(echo));
            float near=ImmersiveMotion.Smooth((pose-At(3,echo))/(Hold(echo)-At(3,echo)));
            return near*(1-ImmersiveMotion.Smooth((time-Impact(echo))/.37f));
        }
        public static float Peak(float time,bool echo)
        {
            if(time>=Hold(echo)) return 0;
            float pulse=0;
            for(int i=0;i<Count;i++)
            {
                float at=At(i,echo);
                float span=(i+1<Count?At(i+1,echo):Hold(echo))-at;
                float rise=i<3?.52f:Math.Min(.41f,(at-At(i-1,echo))*.53f);
                pulse=Math.Max(pulse,(.30f+.10f*i)*ImmersiveMotion.Crest(time,at-rise,at,
                    at+Math.Min(.56f,span*.87f)));
            }
            return pulse;
        }
        public static float Charge(float time,bool echo)
        {
            if(time>=Impact(echo)) return 0;
            float pose=Math.Min(time,Hold(echo));
            float progress=ImmersiveMotion.Smooth((pose-.44f)/(Hold(echo)-.44f));
            float final=ImmersiveMotion.Smooth((pose-At(3,echo))/(Hold(echo)-At(3,echo)));
            float floor=.016f+.414f*progress+.30f*final;
            return Math.Min(1,(floor+(.58f-.32f*final)*Peak(pose,echo))*(1-.61f*Breath(pose,echo)));
        }
    }
}
