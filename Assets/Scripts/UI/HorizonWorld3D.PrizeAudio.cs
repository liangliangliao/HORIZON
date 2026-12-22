using UnityEngine;

namespace Horizon.UI
{
    // Short mono stems, generated once and owned by the same pool as the 3D cues.
    public sealed partial class HorizonWorld3D
    {
        public enum PrizeSound { Wind, Latch, Hit, Chime, Double, Rest, Finale }
        private readonly AudioClip[] prizeStems = new AudioClip[7];

        public AudioClip PrizeClip(PrizeSound sound)
        {
            int index = (int)sound;
            if (prizeStems[index] != null) return prizeStems[index];
            const int rate = 22050;
            float length = sound == PrizeSound.Finale ? 1.2f : sound == PrizeSound.Wind ? .79f :
                sound == PrizeSound.Latch ? .082f : sound == PrizeSound.Chime ? .29f : .58f;
            var pcm = new float[(int)(length*rate)];
            uint bits = 872614u;
            float prev = 0;
            for (int i = 0; i < pcm.Length; i++)
            {
                float t = i/(float)rate, u = t/length;
                bits = unchecked(1664525u*bits + 1013904223u);
                float rnd = (bits>>16)/32768f-1;
                float edge = rnd-prev;
                prev = rnd;
                const float tau = 2*Mathf.PI;
                float value;
                switch (sound)
                {
                    case PrizeSound.Wind:
                        value = u*(.26f*Mathf.Sin(tau*(113*t+390*t*t)) + .08f*edge +
                            .14f*Mathf.Sin(tau*(228*t+810*t*t)));
                        break;
                    case PrizeSound.Latch:
                        value = (.39f*Mathf.Sin(tau*807*t)+.31f*edge)*Mathf.Exp(-50*t);
                        break;
                    case PrizeSound.Hit:
                        value = .68f*Mathf.Sin(tau*(159*t-116*t*t))*Mathf.Exp(-7*t) +
                            .27f*edge*Mathf.Exp(-42*t) + .19f*Mathf.Sin(tau*263*t)*Mathf.Exp(-16*t);
                        break;
                    case PrizeSound.Rest:
                        value = Bell(t,440) + Bell(t-.15f,329.63f);
                        break;
                    case PrizeSound.Finale:
                        value = Bell(t,392)+Bell(t-.09f,493.88f)+Bell(t-.16f,587.33f)+
                            Bell(t-.23f,783.99f)+Bell(t-.34f,1174.66f)+.53f*Bell(t-.46f,1568);
                        break;
                    case PrizeSound.Double:
                        value = Bell(t,587.33f)+Bell(t-.08f,880)+Bell(t-.14f,1174.66f);
                        break;
                    default:
                        value = Bell(t,987.77f)+.65f*Bell(t-.056f,1318.51f);
                        break;
                }
                pcm[i] = Mathf.Clamp(value,-.94f,.94f)*Mathf.Min(1,t*480)*Mathf.Min(1,(length-t)*42);
            }
            AudioClip clip=AudioClip.Create("Horizon prize "+sound,pcm.Length,1,rate,false);
            clip.SetData(pcm,0);
            sounds.Add(clip);
            return prizeStems[index]=clip;
        }

        private static float Bell(float t,float hz)
        {
            if (t<=0) return 0;
            float phase=2*Mathf.PI*hz*t;
            return Mathf.Min(1,420*t)*Mathf.Exp(-7*t)*(.46f*Mathf.Sin(phase)+
                Mathf.Exp(-8*t)*(.16f*Mathf.Sin(phase*2.01f)+.10f*Mathf.Sin(phase*3.98f)));
        }
    }
}
