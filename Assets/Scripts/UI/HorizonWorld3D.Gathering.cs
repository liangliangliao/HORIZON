// Three-dimensional gathering tracks from c283f7f ThemeStage, ScenicEnergy and PracticeRewardCinematic.
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private RevealMoment drawMoment;
        private readonly LineRenderer[] inwardBeams=new LineRenderer[12];
        private Color GatherTint => Color.Lerp(new Color(.25f,.58f,1.14f),EchoGold,
            Smooth(.32f,.91f,drawMoment.Pose/RevealRhythm.Hold(drawMoment.Echo)));

        // The same wind-up applies to every object. There is no action-specific
        // lead-in or outcome-dependent motion. Three contacts load the object,
        // which springs back before the five faster contacts begin.
        private void GatherSubject(Transform subject)
        {
            var m=drawMoment;
            float t=m.Pose;
            float first=ImmersiveMotion.Crest(t,.77f,1.25f,1.93f);
            float second=ImmersiveMotion.Crest(t,2.02f,2.51f,3.11f);
            float third=ImmersiveMotion.Crest(t,3.16f,3.67f,4.19f);
            float brace=Smooth(RevealRhythm.At(3,m.Echo)-.38f,RevealRhythm.Hold(m.Echo),t);
            float load=m.Echo?.12f*m.Load:.045f*first+.072f*second+.10f*third+.13f*brace;
            float tilt=m.Echo?4*m.Load:-3.5f*first+6*second-8.5f*third;
            float beat=m.Beat*VisualPreferences.Draw.Kick;
            float settle=1-m.Close;
            float compress=(load*settle+.044f*beat)*VisualPreferences.Draw.Kick;
            subject.localPosition+=new Vector3(.012f*beat*Mathf.Sin(76*t),
                .022f*beat+.032f*m.Focus-.038f*m.Breath,0);
            subject.localRotation=Quaternion.Euler(0,8*(1-Smooth(0,1.36f,t))-9*m.Breath,
                tilt*settle+beat*1.3f*Mathf.Sin(62*t));
            subject.localScale=Vector3.Scale(subject.localScale,
                new Vector3(1+.48f*compress,1-compress,1+.18f*compress))*(1+.055f*beat+.055f*m.Focus);
        }

        private void GatherCamera(ref Vector3 camera,ref float lens)
        {
            var m=drawMoment;
            float beat=m.Beat*VisualPreferences.Draw.Kick;
            camera+=new Vector3(.012f*beat*Mathf.Sin(74*m.Pose),.009f*beat*Mathf.Cos(83*m.Pose),
                .125f*beat+.18f*m.Focus-.24f*m.Breath);
            lens-=1.70f*beat+2.20f*m.Focus-2*m.Breath;
        }

        // Two tapered 3D arcs pass behind and in front of the action. Each return
        // tightens their radius, then the subject is alone for the silent beat.
        private void FrameTrails(ThemeStage stage,float time,bool echo,bool still,float pulse)
        {
            float hold=RevealRhythm.Hold(echo);
            float end=Smooth(hold-.36f,hold,time);
            float level=still || time>=hold?0:drawMoment.Charge*(1-end);
            float t=Mathf.Clamp01(time/hold);
            float angle=2.4f*time+11*t*t*t-.86f*RevealRhythm.Breath(time,echo);
            Color tint=Color.Lerp(new Color(.24f,.77f,1.63f),new Color(1.72f,.95f,.26f),Smooth(.37f,.88f,t));
            for(int i=0;i<stage.Trails.Length;i++)
            {
                var trail=stage.Trails[i];
                CaseEffect(trail,3,tint,level*1.44f,0,time,0);
                if(!trail.gameObject.activeSelf) continue;
                trail.widthMultiplier=.037f+.044f*level+.035f*pulse;
                for(int j=0;j<trail.positionCount;j++)
                {
                    float lag=1-j/(float)(trail.positionCount-1);
                    float a=angle+i*Mathf.PI-lag*(1.19f+level*2.03f);
                    float r=(.54f+.106f*lag-.066f*pulse)*(1-.60f*end);
                    float x=r*Mathf.Cos(a), z=r*Mathf.Sin(a);
                    trail.SetPosition(j,new Vector3(x,.321f+(i==0?.43f:-.43f)*x+.18f*z,z));
                }
            }
        }

        private void SampleRewardChargeBeams(LineRenderer[] beams,Vector3 origin,Color tint,float charge,float time,float seed)
        {
            bool low=preferences.batterySaver || SystemInfo.graphicsShaderLevel<35;
            float reach=Mathf.Lerp(.14f,1.65f,Smooth(.07f,.83f,charge));
            float speed=Mathf.Lerp(1.35f,3.7f,charge);
            int count=charge>.018f?Mathf.Min(low?6:beams.Length,2+Mathf.FloorToInt(charge*beams.Length)):0;
            for(int i=0;i<beams.Length;i++)
            {
                LineRenderer beam=beams[i];
                if(i>=count)
                {
                    beam.gameObject.SetActive(false);
                    continue;
                }
                float angle=i*2.39996f+seed*5.2f+time*.26f;
                Vector3 direction=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle)*.75f+.27f,(i%5-2)*.22f);
                float travel=1-Mathf.Repeat(time*speed+i*.173f,1);
                float intensity=charge*Smooth(0,.23f,travel)*(1-Smooth(.71f,1,travel));
                beam.widthMultiplier=(i%3==0?.067f:.021f)*(.30f+charge);
                beam.SetPosition(0,origin+direction*(.04f+reach*travel*.73f));
                beam.SetPosition(1,origin+direction*(.11f+reach*travel));
                CaseEffect(beam,3,tint*1.52f,intensity,0,time,seed);
            }
        }

    }
}
