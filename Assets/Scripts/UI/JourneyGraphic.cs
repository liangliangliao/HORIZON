using Horizon.Game;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.UI
{
    // A single non-interactive mesh. Keep the static valley off the per-frame rebuild path.
    public sealed class JourneyGraphic : MaskableGraphic, IJourneySurface
    {
        private Texture2D atlas;
        private FutureAim aim, restingAim;
        private JourneyBeat beat;
        private float elapsed;
        private int lastTick = -1;
        private bool releasing, reduced;
        private int completed, total;
        private bool advancing;
        private JourneyPress owner;
        private VertexHelper mesh;
        private Vector2 offset;
        private float scale;

        public override Texture mainTexture => atlas != null ? atlas : base.mainTexture;
        public bool Arrived => reduced || elapsed >= JourneyScene.CrossDuration;
        public JourneyBeat Beat => beat;

        public void Place(FutureAim direction)
        {
            total = 0;
            advancing = false;
            atlas = Resources.Load<Texture2D>("JourneyAtlas");
            raycastTarget = false;
            reduced = VisualPreferences.ReducedMotion;
            restingAim = direction;
            Play(JourneyBeat.Idle, direction);
            SetAllDirty();
        }

        public void PlacePlan(FutureAim direction, int done, int count, bool advance)
        {
            Place(direction);
            completed = done;
            total = count;
            advancing = advance && done > 0 && !reduced;
        }

        public void Play(JourneyBeat pose, FutureAim direction, float start = 0)
        {
            owner = null;
            releasing = false;
            beat = reduced ? JourneyBeat.Idle : pose;
            aim = reduced ? restingAim : direction;
            elapsed = reduced ? 0 : start;
            lastTick = -1;
            SetVerticesDirty();
        }

        public bool Hold(JourneyPress sender, JourneyBeat pose, FutureAim direction)
        {
            if (owner != null && owner != sender) return false;
            Play(pose, direction);
            owner = sender;
            return true;
        }

        public void Release(JourneyPress sender)
        {
            if (owner != sender) return;
            owner = null;
            // Button.onClick runs after pointer-up in this frame. It can continue
            // from the held pose. An abandoned gesture simply unwinds next frame.
            releasing = true;
        }

        public float ResumeTime(JourneyBeat pose, FutureAim direction)
        {
            return (owner != null || releasing) && aim == direction && beat == pose ? elapsed : 0;
        }

        private void LateUpdate()
        {
            if (VisualPreferences.Paused) return;
            if (reduced != VisualPreferences.ReducedMotion)
            {
                reduced = VisualPreferences.ReducedMotion;
                advancing = false;
                Play(JourneyBeat.Idle, restingAim);
            }
            if (reduced) return;
            float dt = Time.unscaledDeltaTime;
            if (releasing)
            {
                elapsed -= 1.8f * dt;
                if (elapsed <= 0) { Play(JourneyBeat.Idle, restingAim); return; }
            }
            else if (owner != null)
                elapsed = Mathf.Min(elapsed + dt, beat == JourneyBeat.Cast ? JourneyScene.Lift : JourneyScene.Brace);
            else if (advancing)
            {
                elapsed += dt;
                if (elapsed >= JourneyScene.StepDuration + JourneyScene.ArrivalDuration) { advancing = false; elapsed=0; }
            }
            else if (beat == JourneyBeat.Idle)
                elapsed = (elapsed + dt) % JourneyScene.LoopDuration;
            else if (beat == JourneyBeat.Cast)
            {
                elapsed += dt;
                if (elapsed >= JourneyScene.CastDuration) { Play(JourneyBeat.Idle, restingAim); return; }
            }
            else elapsed = Mathf.Min(JourneyScene.CrossDuration, elapsed + dt);

            int tick = (int)(elapsed * (beat == JourneyBeat.Idle && !advancing ? 24 : 60));
            if (tick == lastTick) return;
            lastTick = tick;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            if (atlas == null) return;
            Rect r = rectTransform.rect;
            // Fit the path, including both destinations. Keep the rock under the
            // boots at the same height as the UV anchor in ValleyGraphic.
            scale = Mathf.Min(r.height, r.width/.79f) / 1000;
            offset = new Vector2(r.center.x-500*scale,r.yMin+r.height*ValleyGraphic.Ledge+805*scale);
            mesh = helper;
            if (total > 0) JourneyScene.DrawPlan(this, aim, completed, total, elapsed, advancing,!reduced);
            else JourneyScene.Draw(this, aim, beat, elapsed,!reduced);
            mesh = null;
        }

        public void Stamp(int cell, System.Numerics.Vector2 centre, float width, float height,
            float radians, uint rgb, float alpha)
        {
            float x = Mathf.Cos(radians), y = Mathf.Sin(radians);
            Vector2 p = offset + new Vector2(centre.X, -centre.Y) * scale;
            Vector2 right = new Vector2(x, -y) * (Mathf.Abs(width) * scale * 0.5f);
            Vector2 down = new Vector2(-y, -x) * (height * scale * 0.5f);
            Color32 tint = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(255 * alpha));

            // Inset by half a texel to avoid sampling a neighbouring cel on mobile.
            const float edge = 0.5f / 2048;
            float u = (cell % 8) / 8f, v = 1 - (cell / 8) / 8f;
            float left = u + (width < 0 ? 0.125f - edge : edge);
            float rightUV = u + (width < 0 ? edge : 0.125f - edge);
            int n = mesh.currentVertCount;
            mesh.AddVert(p - right - down, tint, new Vector2(left, v - edge));
            mesh.AddVert(p + right - down, tint, new Vector2(rightUV, v - edge));
            mesh.AddVert(p + right + down, tint, new Vector2(rightUV, v - 0.125f + edge));
            mesh.AddVert(p - right + down, tint, new Vector2(left, v - 0.125f + edge));
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
