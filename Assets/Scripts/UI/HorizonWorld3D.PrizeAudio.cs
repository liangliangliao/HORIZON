using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private AudioClip actionRise,returnRise,themeStrike;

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

        private void ThemeRise(bool echo)
        {
            AudioClip layer=echo?returnRise:actionRise;
            if(layer!=null) CueSound(layer,.96f);
            else PlayTensionCharge(RevealRhythm.Hold(echo)-(echo?RecordedEchoStory.PrepareAt:.94f));
        }

        private void FollowThrough(float previous,float now,bool echo)
        {
            if(now>=RevealRhythm.Hold(echo)) return;
            for(int i=3;i<RevealRhythm.Count;i++)
            {
                float at=RevealRhythm.At(i,echo);
                if(!CrossedRevealCue(previous,now,at)) continue;
                SetPracticeAudioTime(at);
                CueSound(revealBolts[i-3],.28f+.13f*(i-3));
                if(i!=4) MasterHaptics.Cue(12,47+11*(i-3),preferences);
            }
        }
    }
}
