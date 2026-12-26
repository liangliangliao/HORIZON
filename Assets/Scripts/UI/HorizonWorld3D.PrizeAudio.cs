using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private AudioClip actionRise,returnRise,themeStrike,scoreChime,drawThump,drawAir;

        // A short, falling pressure transient and filtered air, synthesised once.
        // Its second harmonic keeps the contact audible on small phone speakers.
        private AudioClip DrawTransient(bool air)
        {
            const int rate=22050;
            float duration=air?.37f:.20f;
            var data=new float[Mathf.RoundToInt(duration*rate)];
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
                    data[i]=(low-body)*p*(1-Smooth(.84f,1,p))*.66f;
                else
                {
                    float phase=2*Mathf.PI*(79*t+1.9f*(1-Mathf.Exp(-39*t)));
                    float env=Smooth(0,.004f,t)*Mathf.Exp(-21*t)*(1-Smooth(.74f,1,p));
                    data[i]=env*(.51f*Mathf.Sin(phase)+.32f*Mathf.Sin(phase*2.05f)+.11f*low);
                }
            }
            var clip=AudioClip.Create(air?"Air drawn in":"Contact pressure",data.Length,1,rate,false);
            clip.SetData(data,0);
            sounds.Add(clip);
            return clip;
        }

        // The glass transient peaks 0.58 s into the recording. It belongs to the
        // counter opening, distinct from the earlier low hit on the prop.
        private void ScoreChime(float previous,float time,float shown,int slot)
        {
            float at=shown-.58f;
            if(!CrossedRevealCue(previous,time,at)) return;
            SetPracticeAudioTime(at);
            CueSound(scoreChime,slot==0?.96f:.71f);
        }

        // The same mono PCM is used for device playback and the frame-accurate editor capture.
        private AudioClip LoadRevealRecording(string name)
        {
            TextAsset data=Resources.Load<TextAsset>(name);
            if(data==null) return null;
            byte[] bytes=data.bytes;
            var pcm=new float[bytes.Length/2];
            for(int i=0;i<pcm.Length;i++)
                pcm[i]=unchecked((short)(bytes[i*2]|bytes[i*2+1]<<8))/32768f;
            var clip=AudioClip.Create(name,pcm.Length,1,22050,false);
            clip.SetData(pcm,0);
            sounds.Add(clip);
            return clip;
        }

        private void GatherSounds(float previous,float now,bool echo)
        {
            float hold=RevealRhythm.Hold(echo);
            if(now>=hold) return;
            AudioClip layer=echo?returnRise:actionRise;
            float riseAt=hold-(layer!=null?layer.length:3.6f);
            if(CrossedRevealCue(previous,now,riseAt))
            {
                SetPracticeAudioTime(riseAt);
                if(layer!=null) CueSound(layer,1.38f);
                else PlayTensionCharge(hold-riseAt);
            }
            for(int i=0;i<RevealRhythm.Count;i++)
            {
                float at=RevealRhythm.At(i,echo);
                if(i<6 && CrossedRevealCue(previous,now,at-.33f))
                {
                    SetPracticeAudioTime(at-.33f);
                    CueSound(drawAir,.43f+.10f*i);
                }
                if(!CrossedRevealCue(previous,now,at)) continue;
                SetPracticeAudioTime(at);
                CueSound(drawThump,.28f+.092f*i);
                if(i<3) continue;
                CueSound(revealBolts[(i-3)/2],.30f+.07f*(i-3));
                if((i&1)==1) MasterHaptics.Cue(12,47+7*(i-3),preferences);
            }
        }

        private void PlayActionContact(float previous,float now,bool echo,RevealMotif motif)
        {
            // Reuse the authored contacts at the actual rim touch / stamp /
            // final footfall, before the brighter sound of crediting.
            float at=RevealRhythm.Impact(echo)+(motif==RevealMotif.Toast?.105f:.30f);
            if(!CrossedRevealCue(previous,now,at)) return;
            SetPracticeAudioTime(at);
            switch(motif)
            {
                case RevealMotif.Toast:
                    CueSound(revealContacts[5],.74f);
                    CueSound(revealContacts[1],.43f);
                    break;
                case RevealMotif.Dispatch:
                case RevealMotif.Finish:
                    CueSound(revealImpact,.59f);
                    break;
                case RevealMotif.Room: CueSound(revealBolts[0],.47f); break;
                case RevealMotif.Pages: CueSound(revealContacts[3],.54f); break;
            }
        }

    }
}
