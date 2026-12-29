// Recovered from HORIZON c283f7f, PrizeDraw and RecordedEchoStory.
using System;

namespace Horizon.Game
{
    // Three action beats, a recoil, then five tightening beats. The clock never sees the outcome.
    public static class RevealRhythm
    {
        private static readonly float[] LatchBeats={1.25f,2.51f,3.67f};
        public const int Count=8;
        public const float Silence=.40f;
        // The last five beats fit the remaining time in both stories.
        private static readonly float[] Returns={.325f,.576f,.771f,.899f,.969f};
        public static float Impact(bool echo) => echo?8f:7.20f;
        public static float Hold(bool echo) => Impact(echo)-Silence;
        public static float At(int index,bool echo)
        {
            if(index<3) return echo?1.81f+index*1.17f:LatchBeats[index];
            float start=At(2,echo);
            return start+(Hold(echo)-start)*Returns[index-3];
        }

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

        private static float Ease(float start,float end,float time) => ImmersiveMotion.Smooth((time-start)/(end-start));

        internal static (float Load, float Charge) ReaderAt(float time)
        {
            const float braced = .76f;
            if(time>=Impact(true)) return (braced*(1-Ease(Impact(true),Impact(true)+.15f,time)),0);

            float pose=Math.Min(time,Hold(true));
            float brace=Ease(At(2,true)+.59f,Hold(true),pose);
            float load=braced*brace;
            float charge=.025f*Ease(.54f,1.14f,pose)+.29f*brace;
            for(int i=0;i<3;i++)
            {
                float contact=At(i,true);
                load+=(.28f+.265f*i)*Ease(contact-.30f,contact+.09f,pose)*
                    (1-Ease(contact+.27f,contact+.59f,pose));
                // The rim responds after the reader takes the load. Each contact
                // leaves a small amount of light after the leaf springs back.
                charge+=(.062f+.025f*i)*Ease(contact,contact+.54f,pose)+(.105f+.185f*i)*
                    Ease(contact-.05f,contact+.17f,pose)*(1-Ease(contact+.37f,contact+.71f,pose));
            }
            return (load,Math.Min(1,.64f*charge+.54f*Charge(pose,true)));
        }

    }

    // Wall time advances through the silence. Pose, lighting, projected trails and
    // the camera stop together. All receipt offsets are still relative to impact.
    public readonly struct RevealMoment
    {
        public readonly float Time, Pose, Age, Charge, Beat, Breath, Focus, Close, Load;
        public readonly bool Echo, Held;
        public bool Gathering => Age<0;
        public bool CanFocus(float last) => Time>=.7f && Time<RevealRhythm.Hold(Echo)-.14f && Time-last>=.60f;

        public RevealMoment(float time,bool echo,float lastFocus=-10)
        {
            Echo=echo;
            Time=Math.Max(0,time);
            float hold=RevealRhythm.Hold(echo), impact=RevealRhythm.Impact(echo);
            Held=Time>=hold && Time<impact;
            Pose=Held?hold:Time;
            Age=Held?-RevealRhythm.Silence:Time-impact;
            Beat=RevealRhythm.Peak(Pose,echo);
            Breath=RevealRhythm.Breath(Pose,echo);
            Close=RevealRhythm.CloseUp(Pose,echo);
            float since=Pose-lastFocus;
            Focus=Time>=hold?0:ImmersiveMotion.Smooth(since/.11f)*
                (1-ImmersiveMotion.Smooth((since-.20f)/.46f))*ImmersiveMotion.Smooth((hold-Time)/.14f);
            var reader=echo?RevealRhythm.ReaderAt(Pose):default;
            Load=reader.Load;
            Charge=Age>=0?0:ImmersiveMotion.Unit((echo?reader.Charge:RevealRhythm.Charge(Pose,false))+.16f*Focus);
        }
    }
}
