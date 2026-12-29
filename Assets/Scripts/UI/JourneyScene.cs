using System;
using Horizon.Game;
using V = System.Numerics.Vector2;

namespace Horizon.UI
{
    public enum JourneyBeat { Idle, Cast, Cross, Turn }

    // One deterministic scene for the mobile canvas and the offline preview.
    // Coordinates use a 1000-unit square, measured from the top of the valley.
    public interface IJourneySurface
    {
        void Stamp(int cell, V centre, float width, float height, float radians, uint rgb, float alpha);
    }

    public static class JourneyScene
    {
        public const float Lift = 0.29f, CastDuration = 1.32f;
        public const float Brace = 0.24f, CrossDuration = 1.68f;
        public const float IdleDuration = 1.6f;
        // Five full strides and three breathing cycles share a loop boundary.
        public const float StrideDuration = .96f, LoopDuration = 4.8f;
        public const float StepDuration = .74f, ArrivalDuration = .44f;
        private const float Landing = 1.30f;
        private const int Silhouette = 59, Line = 60, Glow = 61, Star = 62, Disc = 63;
        private const uint White = 0xffffff, Sun = 0xffcd68;
        private static readonly V Origin = new V(490, 805);
        private static float Sin(float v) => (float)Math.Sin(v);
        private static float Cos(float v) => (float)Math.Cos(v);
        private static float Limit(float t) => Math.Min(1, Math.Max(0, t));
        private static float Ease(float t)
        {
            t = Limit(t);
            return t * t * (3 - 2 * t);
        }

        private readonly struct Paint
        {
            private readonly IJourneySurface surface;
            private readonly uint light;
            private readonly int side;
            private readonly V end, horizon;
            private readonly uint road;
            private readonly int symbol;

            public Paint(IJourneySurface target, FutureAim aim, bool turn)
            {
                surface = target;
                bool together = aim == FutureAim.Connect, quiet = aim == FutureAim.Breathe;
                light = together ? 0x67ffe2u : quiet ? 0xc6a1ffu : Sun;
                horizon = together ? new V(268, 625) : quiet ? new V(355, 601) : new V(704, 625);
                end = turn ? new V(horizon.X > Origin.X ? 315 : 669, 666) : horizon;
                road = turn ? 0xffc9a3 : light;
                symbol = together ? 57 : quiet ? 58 : 56;
                side = end.X > Origin.X ? 1 : -1;
            }

            private void Sprite(int cell, V p, float w, float h, uint color, float a, float angle = 0)
            {
                if (a > 0.005f && h > 0.04f)
                    surface.Stamp(cell, p, w, h, angle, color, Math.Min(1, a));
            }

            private void Shine(V p, float size, float alpha)
            {
                Sprite(Glow, p, size * 3, size * 3, light, alpha * 0.74f);
                Sprite(Star, p, size, size, White, alpha);
            }

            private void Segment(V a, V b, float width, uint color, float alpha)
            {
                V v = b - a;
                Sprite(Line, (a + b) * 0.5f, v.Length() + 0.6f, width, color, alpha,
                    (float)Math.Atan2(v.Y, v.X));
            }

            private void Traveller(int frame, V feet, float scale, float alpha = 1)
            {
                // The pivot is at (148,234) in each 256-pixel cel. Mirror at
                // this pivot so the planted boot cannot slide when turning.
                V centre = feet - new V(20 * side, 106) * scale;
                Sprite(frame, centre, 256 * scale * side, 256 * scale,
                    frame == Silhouette ? light : White, alpha);
            }

            private V Path(float u)
            {
                // Step intervals shorten as the ground recedes.
                float z = u * (1.34f - 0.34f * u);
                return V.Lerp(Origin, end, z) + new V(17 * side * Sin(z * 6.283185f), -15 * Sin(z * 3.14159f));
            }

            private V Icon => horizon - new V(0, 157);

            private void Burst(V p, float age, float radius)
            {
                if (age < 0 || age >= 1) return;
                for (int i = 0; i < 21; i++)
                {
                    float angle = i * 2.4f, u = Limit(age * (1 + (i % 5) * 0.09f));
                    float r = radius * (0.52f + i % 7 * 0.08f) * (1 - (1 - u) * (1 - u));
                    V at = p + new V(Cos(angle) * r, Sin(angle) * r * 0.75f + 24 * u * u);
                    float d = (i % 3 == 0 ? 12 : 5) * (1 - u);
                    Sprite(i % 3 == 0 ? Star : Disc, at, d, d, i % 2 == 0 ? light : White, 1 - u);
                }
                Sprite(Glow, p, 165, 165, light, 1 - age);
                Sprite(Star, p, 128 * (1 - age), 99 * (1 - age), White, 1 - age);
            }

            private void Destination(float t, float alpha, float ghost)
            {
                if (alpha <= 0) return;
                V p = Icon;
                float pulse = Sin(3.927f * t);
                float size = 63 + 10 * (1 - alpha) + 2 * pulse;
                // An image of a possible self. Its feet coincide with the final step.
                Sprite(Glow, horizon - new V(0, 58), 174, 217, 0x161330, ghost * 0.86f);
                Sprite(Glow, horizon - new V(0, 58), 134, 183, light, ghost * 0.53f);
                // Backlight the distant figure against both mountain shadow and sunset.
                V centre = horizon - new V(20 * side, 106) * 0.49f;
                Sprite(Silhouette, centre, 132 * side, 131, 0xfffbe7, ghost);
                Sprite(Silhouette, centre, 125 * side, 125, light, ghost * 0.84f);
                Traveller(0, horizon, 0.49f, ghost * 0.20f);
                Sprite(Glow, horizon, 148, 28, light, alpha * 0.93f);
                Sprite(Disc, horizon, 65, 4, White, alpha * 0.86f);
                Sprite(Glow, p, 158, 158, 0x101334, alpha * 0.93f);
                Sprite(Glow, p, 141, 141, light, alpha * (0.51f + 0.06f * pulse));
                Sprite(symbol, p, size, size, White, alpha);
                for (int i = 0; i < 6; i++)
                {
                    float angle = 1.19f * i + 0.47f;
                    V at = p + new V(49 * Cos(angle), 38 * Sin(angle));
                    Shine(at, 7 + 4 * Sin(t * 3.927f + i), alpha);
                }
            }

            private V Arc(float progress)
            {
                V hand = Origin + new V(88 * side, -199);
                V bend = hand + new V(146 * side, -122);
                return V.Lerp(V.Lerp(hand, bend, progress), V.Lerp(bend, Icon, progress), progress);
            }

            private V Thread(float u, int index)
            {
                V core = Arc(u);
                if (symbol != 57) return core;
                // Two lights separate, braid and meet at the same point.
                float gap = Sin(u * 3.14159f) * Sin(u * 6.283185f) * (index == 0 ? 24 : -24);
                return core + new V(gap, -gap * 0.45f);
            }

            private void CastLight(float t)
            {
                float strength = Ease((t - 0.13f) / 0.16f) * (1 - Ease((t - 0.82f) / 0.26f));
                if (strength <= 0) return;
                float tip = Limit((t - Lift) / 0.55f);
                Trail(tip, strength, t, 0);
                if (symbol == 57) Trail(tip, strength, t, 1);
                if (symbol == 58)
                {
                    // A slower exhalation widens into two soft ripples.
                    for (int i = 0; i < 2; i++)
                    {
                        float age = Limit(tip * 1.5f - i * 0.44f);
                        V p = Arc(0.1f + age * 0.42f);
                        Sprite(Glow, p, age * 284, age * 260, light, Sin(age * 3.14159f) * 0.73f);
                    }
                }
            }

            private void Trail(float tip, float strength, float t, int index)
            {
                V at = Thread(tip, index);
                for (int i = 1; i <= 28; i++)
                {
                    float f = 1 - i / 29f;
                    float u = tip - i * 0.029f;
                    if (u < 0) break;
                    V next = Thread(u, index);
                    Segment(next, at, f * 13, light, f * strength * 0.42f);
                    Segment(next, at, f * 4, White, f * strength);
                    V spark = next + new V(Sin(i * 2.3f + t * 4), Cos(i * 4.3f)) * (1 - f) * 35;
                    Shine(spark, 4 + i % 5 * 1.6f, strength * f);
                    at = next;
                }
                V head = Thread(tip, index);
                Sprite(Glow, head, 144, 144, light, strength);
                Sprite(Disc, head, 15, 15, White, strength);
                Shine(head, 43, strength);
            }

            private void Bridge(float time, float run)
            {
                float front = Limit(time / 0.72f);
                float fade = 1 - Ease((time - Landing) / 0.38f) * 0.7f;
                for (int i = 0; i < 32; i++)
                {
                    float u = i / 32f;
                    if (u >= front) break;
                    V a = Path(u), b = Path(Math.Min(front, (i + 1) / 32f));
                    float intensity = fade * (1 - 0.55f * u);
                    Segment(a, b, 18 - 10 * u, road, 0.29f * intensity);
                    Segment(a, b, 3, White, 0.89f * intensity);
                    if (i % 4 != 0) continue;
                    float d = 105 - u * 55;
                    Sprite(Glow, a, d * 1.6f, 34, road, intensity);
                    Sprite(Disc, a, d, 8 - u * 3, road, intensity * 0.93f);
                    Sprite(Disc, a, d * 0.62f, 2.9f, White, intensity);
                }
                Shine(Path(front), 34, 1 - Ease((time - 0.68f) / 0.2f));
                // Landings leave a bright tread and embers that rise from the same place.
                for (int i = 0; i <= 4; i++)
                {
                    float age = (run - i / 4f) * 3;
                    if (age < 0 || age > 1) continue;
                    V foot = Path(i / 4f);
                    float alpha = fade * (1 - age);
                    Sprite(Glow, foot, 160, 74, road, alpha);
                    Shine(foot, 32, alpha);
                    for (int j = 0; j < 11; j++)
                    {
                        V p = foot + new V(60 * Sin(j * 28 + i) * age, -(28 + j * 5) * age + 29 * age * age);
                        Shine(p, 4 + j % 3 * 4, alpha);
                    }
                }
            }

            // A goal has a single destination. A new record moves the planted
            // boot one interval. Reopening the plan samples its exact endpoint.
            // A moving ground plane and alternating footprints convey the passing
            // distance. Only a ledger entry moves the anchor along Path().
            private int Pace(V ground, float scale, float t, ref V feet)
            {
                float cycles=t/StrideDuration;
                float phase=cycles%1;
                float swing=Sin(phase*6.283185f);
                feet.X+=scale*side*2.4f*swing;
                feet.Y-=scale*5.2f*swing*swing;
                for(int i=0;i<6;i++)
                {
                    float age=(cycles*2+i)%6;
                    float u=age/6, depth=1+u*.55f;
                    V trail=ground+new V((i%2==0?11:-11)*depth-59*side*u,3+64*u)*scale;
                    float a=(1-Ease(u))*.8f*Ease(age*3);
                    Sprite(Glow,trail,37*depth*scale,15*depth*scale,light,a*.75f);
                    Sprite(Disc,trail,10*depth*scale,4*depth*scale,Sun,a,-side*.31f);
                }
                return 36+(int)(phase*20)%20;
            }

            public void Plan(float completed, int total, float t, float walk,bool pace)
            {
                float stride = Ease(walk);
                float run = Limit((completed - 1 + stride) / total);
                for (int i = 0; i < 48; i++)
                {
                    float u = i / 48f, v = (i + 1) / 48f;
                    if (u < run)
                    {
                        V a = Path(u), b = Path(Math.Min(v, run));
                        Segment(a, b, 13 - u * 7, light, .42f);
                        Segment(a, b, 3, White, .96f);
                    }
                    else if (i % 2 == 0) Segment(Path(u), Path(v), 2, White, .42f);
                }
                for (int i = 0; i < total; i++)
                {
                    float u = i / (float)total;
                    if (u > run + .001f) continue;
                    V stone = Path(u);
                    Sprite(Glow, stone, 62 - u * 26, 21, light, .93f);
                    Sprite(Disc, stone, 21 - u * 9, 5 - u * 2, White, .93f);
                }
                Destination(t, 1, 1 - Ease((run - .69f) / .31f));
                V ground = Path(run);
                float scale = 1 - .51f * run;
                int frame = (int)(t * 10) % 16;
                V feet = ground;
                if (walk < 1)
                {
                    frame = 36 + (int)(walk * 20) % 20;
                    float a = walk * 2 % 1;
                    feet.Y -= 4 * a * (1 - a) * 8 * scale;
                }
                else if (pace && run < 1 && walk>=2) frame=Pace(ground,scale,t,ref feet);
                else Burst(ground - new V(0, 46 * scale), (walk - 1) * StepDuration / ArrivalDuration,
                    run == 1 ? 123 : 63);
                Sprite(Glow, ground, 162 * scale, 28 * scale, 0x080716, .89f);
                Sprite(Disc, ground, 73 * scale, 8 * scale, 0x080716, .50f);
                if (run >= 1) Sprite(Glow, ground - new V(0, 49), 183, 190, light, .64f);
                Traveller(frame, feet, scale);
            }

            public void Draw(JourneyBeat beat, float t, bool showTarget,bool pace)
            {
                bool casting = beat == JourneyBeat.Cast, walking = beat == JourneyBeat.Cross || beat == JourneyBeat.Turn;
                float run = walking ? Limit((t - Brace) / (Landing - Brace)) : 0;
                float appear = casting ? Ease((t - 0.72f) / 0.31f) : showTarget ? 1 : 0;
                if (walking) Bridge(t, run);
                Destination(t, appear, beat == JourneyBeat.Turn ? appear : appear * (1 - Ease((run - 0.65f) * 3)));
                if (casting) Burst(Icon, (t - 0.81f) / 0.48f, 98);
                if (walking) Burst(end - new V(0, 50), (t - Landing) / 0.38f, 136);

                int frame = (int)(t * 10) % 16;
                V at = Origin;
                float scale = 1;
                if (beat==JourneyBeat.Idle && pace) frame=Pace(Origin,1,t,ref at);
                if (casting)
                {
                    float reach = Ease(t / Lift) * (1 - Ease((t - 0.48f) / 0.41f));
                    if (reach > 0) frame = 16 + (int)(reach * 11 + 0.5f);
                }
                if (walking)
                {
                    at = Path(run);
                    scale = 1 - 0.51f * run;
                    if (t <= Brace) frame = 28 + (int)(7 * Ease(t / Brace) + 0.5f);
                    else if (t < Landing)
                    {
                        frame = 36 + (int)(run * 40) % 20;
                        // Ballistic foot clearance between four points of contact.
                        float a = run * 4 % 1;
                        at.Y -= 4 * a * (1 - a) * 15 * scale;
                    }
                    else frame = 28 + (int)(6 * (1 - Ease((t - Landing) / 0.27f)));
                }

                Sprite(Glow, Path(run), 160 * scale, 27 * scale, 0x080716, 0.96f);
                Sprite(Disc, Path(run), 73 * scale, 8 * scale, 0x080716, 0.48f);
                Traveller(frame, at, scale);
                if (casting) CastLight(t);
            }
        }

        public static JourneyBeat ForAction(FutureAim aim, CardSpec action)
        {
            if (aim == FutureAim.Unset || FutureProject.Opens(aim, action) != null)
                return JourneyBeat.Cross;
            // Reading each other's work is also an act of support even though
            // a one-day follow-up never creates a further invitation.
            bool continuation = aim == FutureAim.Create && action.Id == "swapdraft" ||
                aim == FutureAim.Connect && action.GivesSupport ||
                aim == FutureAim.Breathe && action.Id == "quietmorning";
            return continuation ? JourneyBeat.Cross : JourneyBeat.Turn;
        }

        public static void DrawPlan(IJourneySurface target, FutureAim aim, int completed, int total,
            float seconds, bool advance, bool pace=true)
        {
            if (total < 1 || completed < 0 || completed > total) throw new ArgumentOutOfRangeException();
            float t = Math.Max(0, seconds);
            new Paint(target, aim, false).Plan(completed, total, t,
                advance && completed > 0 ? t / StepDuration : 2,pace);
        }

        public static void Draw(IJourneySurface target, FutureAim aim, JourneyBeat beat, float seconds,bool pace=true)
        {
            new Paint(target, aim, beat == JourneyBeat.Turn).Draw(beat, Math.Max(0, seconds), aim != FutureAim.Unset,pace);
        }
    }
}
