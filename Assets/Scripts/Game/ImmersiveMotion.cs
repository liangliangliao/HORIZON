// Post-impact renderer extracted from HORIZON c283f7f. See docs/GOAL_STUDIO.md.
using System;

namespace Horizon.Game
{
    // Normalized, seekable curves shared by the board, receipts and movies.
    // These are presentation values: never feed them into resource settlement.
    public static class ImmersiveMotion
    {
        public static float Unit(float value) => Math.Max(0, Math.Min(1, value));
        public static float Smooth(float value) { float p=Unit(value); return p*p*(3-2*p); }
        public static float Crest(float time, float start, float peak, float end) =>
            Smooth((time-start)/(peak-start))*(1-Smooth((time-peak)/(end-peak)));
        public static float Punch(float age,float duration)
        {
            if(age<0 || age>=duration || duration<=0) return 0;
            float p=age/duration;
            return (float)(Math.Sin(p*Math.PI*2)*Math.Exp(-p*4))*(1-p);
        }
    }
}
