// Post-impact renderer extracted from HORIZON c283f7f. See docs/GOAL_STUDIO.md.
using System;

namespace Horizon.Game
{
    // Both tracks start on impact. Their own spacing, contacts and settlement
    // offsets are preserved, including the longer stagger of the final echo.
    public static class PracticeRewardCinematic
    {
        public const float PrizeTime = EnergyRelease.PrizeDelay;
        public const float GainTime = PrizeTime + .40f;
        public const float LandingTime = PrizeTime + 1.48f;
        public const float CostTime = PrizeTime + 2.18f;
        public const float Duration = PrizeTime + 3.55f;
        public const float ObjectSpacing = .118f;
    }

    public readonly struct RecordedEchoStory
    {
        public const float PrizeAt=EnergyRelease.PrizeDelay;
        public const float RevealAt=PrizeAt+.44f;
        public const float SettleAt=7.15f, Duration=SettleAt+1.80f;
        public const float MaterializeAfter=.20f;
        private const float ResultSpacing=2.56f;

        public readonly float PoseTime, Rest, Release, Assembly;
        public RecordedEchoStory(float pose, int count)
        {
            PoseTime=pose;
            Rest=Ease(SettleFor(count),DurationFor(count)-.22f,pose);
            Release=Ease(0,.11f,pose)*(1-Ease(.15f,.69f,pose));
            Assembly=.58f*Ease(.04f,.37f,pose)+.42f*Ease(.37f,1.12f,pose);
        }

        public static float ResultTurnAt(int slot,int count) => PrizeAt+ResultSpacing*Math.Min(slot,Math.Max(0,count-1));

        public static float ResultShownAt(int slot,int count) => ResultTurnAt(slot,count)+(RevealAt-PrizeAt);

        public static float ResultContactAt(int slot,int count) =>
            ResultTurnAt(slot,count)+1.57f;

        public static float ConvergenceAt(int count) => ResultContactAt(Math.Max(0,count-1),count)+.38f;

        public static float SettleFor(int count) => SettleAt+SlotsOffset(count);

        public static float DurationFor(int count) => Duration+SlotsOffset(count);

        private static float SlotsOffset(int count) => (Math.Max(1,count)-2)*ResultSpacing;

        public static float ConduitAt(int slot,int count) => ConvergenceAt(count)-.51f+.21f*slot/Math.Max(1,count-1);

        public static float CreditProgress(float time,float reveal,float contact)
        {
            if(time+.00002f>=contact) return 1;
            return .72f*Ease(reveal+.025f,reveal+.39f,time)+.19f*Ease(reveal+.39f,contact,time);
        }

        private static float Ease(float start,float end,float value) => ImmersiveMotion.Smooth((value-start)/(end-start));
    }

    // The first answer is how many positive entries landed. Amounts are
    // revealed by the existing receipt clock. Never use the count as a multiplier.
    public readonly struct PrizeFlight
    {
        public readonly float Time, Age, Charge, Beat, Title, ScorePulse, HitAge;
        public readonly int Gains;
        public readonly bool Echo, Still;
        public PrizeFlight(float age,bool echo,int gains,bool still)
            :this(new RevealMoment(age+RevealRhythm.Impact(echo),echo),gains,still) {}

        public PrizeFlight(RevealMoment moment,int gains,bool still)
        {
            bool echo=Echo=moment.Echo;
            Still=still;
            float age=Age=moment.Age;
            float seconds=age;
            Time=moment.Pose;
            Charge=moment.Charge;
            Beat=moment.Beat;
            Gains=age<0?0:Math.Max(0,gains);
            float first=echo?RecordedEchoStory.RevealAt:PracticeRewardCinematic.GainTime;
            Title=still?0:ImmersiveMotion.Smooth(age/.14f)*(1-ImmersiveMotion.Smooth((seconds-first+.38f)/.33f));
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

    public readonly struct EnergyRelease
    {
        public const float ScenicDuration=2.15f;
        public const float PrizeDelay=2.25f;
        public readonly float Age, Flash, Fire, Wave;
        private EnergyRelease(float age,float flash,float fire,float wave)
        { Age=age; Flash=flash; Fire=fire; Wave=wave; }
        // Close-up room reveals have a single short core, followed by a flame
        // and a moving light front that remain legible at normal playback speed.
        public static EnergyRelease SampleScenic(float age, float strength)
        {
            if (age < 0 || age >= ScenicDuration || strength <= 0) return new EnergyRelease(age, 0, 0, 0);
            strength = ImmersiveMotion.Unit(strength);
            float flash = strength * (1 - ImmersiveMotion.Smooth(age / .145f));
            float fire = strength * ImmersiveMotion.Smooth((age - .025f) / .14f) *
                (1 - ImmersiveMotion.Smooth((age - .46f) / 1.06f));
            float wave = strength * ImmersiveMotion.Smooth((age - .072f) / .21f) *
                (1 - ImmersiveMotion.Smooth((age - .65f) / 1.5f));
            return new EnergyRelease(age, flash, fire, wave);
        }

        public static float WaveTravel(float age) =>
            .38f*ImmersiveMotion.Smooth(age/.43f) + .62f*ImmersiveMotion.Smooth((age-.25f)/.83f);

        public static EnergyRelease SampleRecordedEcho(float age)
        {
            if(age<0 || age>=2.20f) return new EnergyRelease(age,0,0,0);
            float core=.84f*(1-ImmersiveMotion.Smooth(age/.19f));
            float fire=ImmersiveMotion.Smooth((age-.04f)/.24f)*
                (1-ImmersiveMotion.Smooth((age-.59f)/.97f));
            float wave=ImmersiveMotion.Smooth((age-.11f)/.28f)*
                (1-ImmersiveMotion.Smooth((age-.75f)/1.35f));
            return new EnergyRelease(age,core,fire,wave);
        }
    }


    public readonly struct DrawTuning
    {
        public readonly float Light, Sparks, Kick;
        public DrawTuning(bool reduced, bool battery)
        {
            Light = reduced ? 0 : battery ? .75f : 1;
            Sparks = reduced ? 0 : battery ? .4f : 1;
            Kick = reduced ? 0 : 1;
        }
    }
}
