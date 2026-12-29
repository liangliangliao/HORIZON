// Adapted from c283f7f PrizeAudio, RevealSound and Tension. Non-musical effects only.
using System.Collections.Generic;
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private AudioSource goalAudio;
        private AudioClip drawToday,drawReturn,drawStrike,drawChime,drawClick,drawSeat;
        private bool drawPlaying;
        private readonly List<(float time,AudioClip clip,float gain)> drawCues=
            new List<(float,AudioClip,float)>();

        private AudioClip DrawClip(string name,float[] samples)
        {
            var clip=AudioClip.Create(name,samples.Length,1,RevealSoundtrack.Rate,false);
            clip.SetData(samples,0);
            sounds.Add(clip);
            return clip;
        }

        private static float[] Recording(string name) =>
            RevealSoundtrack.Decode(Resources.Load<TextAsset>(name).bytes);

        private void PrepareDrawSounds()
        {
            goalAudio=gameObject.AddComponent<AudioSource>();
            goalAudio.playOnAwake=false;
            drawToday=DrawClip("Practice tension",RevealSoundtrack.Gather(false,Recording("RevealToday")));
            drawReturn=DrawClip("Echo tension",RevealSoundtrack.Gather(true,Recording("RevealReturn")));
            drawStrike=DrawClip("RevealStrike",Recording("RevealStrike"));
            drawChime=DrawClip("RevealChime",Recording("RevealChime"));
            drawClick=DrawClip("Focus detent",RevealSoundtrack.Contact(332,.126f));
            drawSeat=DrawClip("Receipt contact",RevealSoundtrack.Contact(523.25f,.27f));
        }

        private void SetDrawCues(RevealReceipt draw)
        {
            drawCues.Clear();
            goalAudio.clip=draw.Echo?drawReturn:drawToday;
            if(draw.Items==0) return;
            drawCues.Add((draw.Impact,drawStrike,.84f));
            for(int i=0;i<draw.Items;i++)
            {
                // The glass chime peaks 580 ms into the recording. Immediate
                // objects share this cue, while the reader opens one at a time.
                if(draw.Echo || i==0) drawCues.Add((draw.Impact+draw.Shown(i)-.58f,drawChime,i==0?.83f:.66f));
                drawCues.Add((draw.Impact+draw.Contact(i),drawSeat,.45f));
            }
        }

        public void FocusRewardCharge()
        {
            if(!drawPlaying || paused || preferences.reducedMotion || !drawMoment.CanFocus(-10)) return;
            if(preferences.sound) goalAudio.PlayOneShot(drawClick,.27f);
            MasterHaptics.Cue(15,42,preferences);
        }

        private void SampleDrawSound(RevealReceipt draw,RevealMoment m,bool still,bool replay)
        {
            if(still) { goalAudio.Stop();return; }
            float previous=previousDrawTime;
            if(previous<0 && preferences.sound) goalAudio.Play();
            if(m.Gathering && !m.Held)
            {
                if(preferences.sound && goalAudio.isPlaying && Mathf.Abs(m.Time-goalAudio.time)>.13f)
                    goalAudio.time=m.Time;
                if(!replay)
                    for(int i=3;i<RevealRhythm.Count;i+=2)
                    {
                        float at=RevealRhythm.At(i,m.Echo);
                        if(previous<at && m.Time>=at) MasterHaptics.Cue(12,47+7*(i-3),preferences);
                    }
                return;
            }
            // Also cut short any live tap. A slow frame may cross hold and impact together.
            if(previous<RevealRhythm.Hold(m.Echo)) goalAudio.Stop();
            if(m.Held) return;
            if(!replay && previous<draw.Impact && draw.Items>0)
                MasterHaptics.Cue(42,148,preferences);
            if(!preferences.sound) return;
            foreach(var cue in drawCues)
                if(previous<cue.time && m.Time>=cue.time) goalAudio.PlayOneShot(cue.clip,cue.gain);
        }

#if UNITY_EDITOR
        // The software GPU renders slower than real time. Mix the very same
        // device cues at their sample offsets instead of recording wall time.
        public float[] CaptureDrawSound(int samples)
        {
            var pcm=new float[samples];
            void Add(AudioClip clip,float time,float gain)
            {
                var data=new float[clip.samples];
                clip.GetData(data,0);
                RevealSoundtrack.Mix(pcm,RevealSoundtrack.SampleAt(time),data,gain);
            }
            Add(goalAudio.clip,0,1);
            foreach(var cue in drawCues) Add(cue.clip,cue.time,cue.gain);
            return pcm;
        }
#endif
    }
}
