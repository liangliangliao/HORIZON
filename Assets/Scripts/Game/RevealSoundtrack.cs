// HORIZON c283f7f PrizeAudio.GatherSounds and ShortCueTone.
// Bake a common lead-in once per camera track. No frame timing or result data
// can move an acceleration sound into the silence before impact.
using System;

namespace Horizon.Game
{
    public static class RevealSoundtrack
    {
        public const int Rate=22050;

        public static int SampleAt(float seconds) => (int)Math.Round(seconds*Rate);

        public static float[] Decode(byte[] bytes)
        {
            var samples=new float[bytes.Length/2];
            for(int i=0;i<samples.Length;i++)
                samples[i]=unchecked((short)(bytes[2*i]|bytes[2*i+1]<<8))/32768f;
            return samples;
        }

        public static void Mix(float[] track,int at,float[] samples,float gain)
        {
            int end=Math.Min(samples.Length,track.Length-at);
            for(int i=Math.Max(-at,0);i<end;i++)
                track[at+i]+=samples[i]*gain;
        }

        public static float[] Gather(bool echo,float[] rise)
        {
            int hold=SampleAt(RevealRhythm.Hold(echo));
            var track=new float[SampleAt(RevealRhythm.Impact(echo))];
            var air=DrawTransient(true);
            var thump=DrawTransient(false);
            float[][] bolts={Contact(332,.126f),Contact(495,.126f),Contact(658,.126f)};
            Mix(track,hold-rise.Length,rise,1.38f);
            for(int i=0;i<RevealRhythm.Count;i++)
            {
                float at=RevealRhythm.At(i,echo);
                if(i<6) Mix(track,SampleAt(at-.33f),air,.43f+.10f*i);
                Mix(track,SampleAt(at),thump,.28f+.092f*i);
                if(i>=3) Mix(track,SampleAt(at),bolts[(i-3)/2],.30f+.07f*(i-3));
            }
            // The eighth contact is only about 100 ms before the held shot.
            for(int i=0;i<hold;i++)
                track[i]=Math.Clamp(track[i],-.96f,.96f)*ImmersiveMotion.Smooth((hold-i)/220f);
            Array.Clear(track,hold,track.Length-hold);
            return track;
        }

        // A short, falling pressure transient and filtered air, synthesised once.
        // Its second harmonic keeps the contact audible on small phone speakers.
        private static float[] DrawTransient(bool air)
        {
            const int rate=Rate;
            float duration=air?.37f:.20f;
            var data=new float[(int)MathF.Round(duration*rate)];
            uint state=71229;
            float low=0,body=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,p=t/duration;
                state=unchecked(state*1664525u+1013904223u);
                float noise=(state>>8)/8388608f-1;
                low+=(noise-low)*(.08f+.30f*p);
                body+=(noise-body)*.044f;
                if(air)
                    data[i]=(low-body)*p*(1-ImmersiveMotion.Smooth((p-.84f)/.16f))*.66f;
                else
                {
                    float phase=2*MathF.PI*(79*t+1.9f*(1-MathF.Exp(-39*t)));
                    float env=ImmersiveMotion.Smooth(t/.004f)*MathF.Exp(-21*t)*(1-ImmersiveMotion.Smooth((p-.74f)/.26f));
                    data[i]=env*(.51f*MathF.Sin(phase)+.32f*MathF.Sin(phase*2.05f)+.11f*low);
                }
            }
            return data;
        }

        public static float[] Contact(float frequency,float duration)
        {
            const int rate=Rate; var samples=new float[(int)(duration*rate)];
            bool low=frequency<90;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,progress=t/duration;
                float attack=MathF.Min(1,t/.004f),release=MathF.Min(1,(duration-t)/.025f);
                float envelope=attack*release*MathF.Exp(-t*(low?9:15));
                float phase=2*MathF.PI*frequency*(t-(low?.38f:.08f)*t*t/duration);
                float fundamental=MathF.Sin(phase),harmonic=MathF.Sin(phase*(low?2:2.76f));
                float shimmer=MathF.Sin(phase*4.17f)*MathF.Exp(-t*35);
                samples[i]=Math.Clamp((fundamental*.56f+harmonic*.17f+shimmer*.1f)*envelope,-.85f,.85f);
            }
            return samples;
        }
    }
}
