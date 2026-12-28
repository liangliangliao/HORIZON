// Post-impact renderer extracted from HORIZON c283f7f. See docs/GOAL_STUDIO.md.
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private static float PracticeGainSpan(int count) =>
            count<=1?0:count==2?.26f:count==3?.36f:count==4?.445f:.49f;

        private static float PracticeGainScale(int count) =>
            count<=2?1:count==3?.82f:count==4?.66f:.52f;

        private void SamplePracticeGain(int axis, float age, bool reduced)
        {
            const float landingAge=PracticeRewardCinematic.LandingTime-PracticeRewardCinematic.PrizeTime;
            float lift=reduced?1:Smooth(0,.62f,age);
            float drift=reduced?1:.36f*Smooth(.18f,.74f,age)+.64f*Smooth(.82f,landingAge,age);
            float drop=reduced?1:Smooth(.91f,landingAge,age);
            float bounce=reduced?0:.09f*ImmersiveMotion.Punch(age-landingAge,.29f);
            Transform item=prizePieces[axis];
            item.gameObject.SetActive(age>=0);
            float spread=Smooth(0,.29f,age);
            float lane=prizeLandings[axis].x;
            float width=PracticeGainScale(caseGainCount);
            item.localPosition=Vector3.Lerp(new Vector3(lane*spread,.35f,-.22f),prizeLandings[axis],drift)+
                Vector3.up*(lift*.49f*(1-drop)+bounce);
            item.localScale=Vector3.one*(width*spread*(.52f+.20f*lift*(1-drop)));
            float pitch=prizeAxes[axis]==2 || prizeAxes[axis]==4?-48f*lift+19f*drop:0;
            item.localRotation=Quaternion.Euler(pitch-13*(1-drift),Mathf.Lerp(-86,21,lift)-21*drop,9*Mathf.Sin(Mathf.PI*drift));
            prizeSockets[axis].gameObject.SetActive(age >= (reduced?0:.85f));
            prizeBeams[axis].gameObject.SetActive(!reduced && age>=landingAge && age<landingAge+.18f);
        }

        private sealed class EchoAperture
        {
            public Transform Body, Shutter;
            public Renderer Rim, Inlay;
            public LineRenderer Conduit;
        }

        private static readonly Color EchoGold=new Color(1.46f,.72f,.20f);
        private static readonly Color EchoCyan=new Color(.12f,.86f,1.22f);
        private static readonly Color EchoViolet=new Color(.93f,.35f,1.48f);
        private static readonly Vector3 EchoArrival=new Vector3(.22f,1.412f,2.22f);


        private void BuildEchoApertures(Material enamel,Material bronze,Material indicator)
        {
            Mesh bezel=goalRim;
            Mesh filament=goalInlay;
            for(int i=0;i<echoApertures.Length;i++)
            {
                Transform body=Group("Archive aperture "+(i+1),echoTrace);
                Sculpt(body,"Bronze aperture housing",bezel,Vector3.zero,Vector3.one,bronze);
                Renderer rim=Sculpt(body,"Glass aperture rim",filament,new Vector3(0,0,-.052f),Vector3.one,indicator)
                    .GetComponent<Renderer>();
                Transform shutter=Group("Archive shutter",body);
                shutter.localPosition=new Vector3(0,0,-.012f);
                Shape(shutter,"Enamel optical seal",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.77f,.046f,.77f),enamel)
                    .localRotation=Quaternion.Euler(90,0,0);
                Renderer inlay=Sculpt(shutter,"Engraved seal boundary",filament,Vector3.back*.061f,Vector3.one*.83f,indicator)
                    .GetComponent<Renderer>();
                for(int j=0;j<6;j++)
                {
                    float angle=j*60;
                    Vector3 at=Quaternion.Euler(0,0,angle)*new Vector3(0,.168f,-.059f);
                    Soft(shutter,"Seal radial engraving",at,new Vector3(.028f,.245f,.013f),bronze)
                        .localRotation=Quaternion.Euler(0,0,angle+16);
                }
                LineRenderer conduit=CausalLine(echoTrace,"Echo conduit "+(i+1),Vector3.zero,Vector3.zero,caseEffectMaterial,.037f);
                echoApertures[i]=new EchoAperture {Body=body,Shutter=shutter,Rim=rim,Inlay=inlay,Conduit=conduit};
            }
        }

        private void EchoIndicator(Renderer indicator,Color color,float intensity)
        {
            effectProperties.Clear();
            effectProperties.SetColor("_Emission",color*intensity);
            indicator.SetPropertyBlock(effectProperties);
        }

        private static float EchoGateSize(int count) => count>3?.38f:count==3?.55f:count==2?.78f:.94f;

        private static Vector3 EchoGateCenter(int index,int count)
        {
            float gap=count>3?.285f:count==3?.57f:.91f;
            float side=index-(count-1)*.5f;
            return new Vector3(.03f+side*gap,1.98f+(count>3?(index%2)*.33f:Mathf.Abs(side)*.10f),2.36f);
        }

        private static Color EchoSlotColor(int slot,int count) => Color.Lerp(EchoCyan,EchoViolet,slot/(float)Mathf.Max(1,count-1));

        private static float EchoLocalIntensity(float age,int slot,int count)
        {
            float strength=Mathf.Lerp(.62f,.84f,slot/(float)Mathf.Max(1,count-1));
            return Smooth(.06f,.41f,age)*(1-Smooth(1.71f,2.47f,age))*strength;
        }

        private void PoseEchoSubjects(RecordedEchoStory story,bool still)
        {
            int count=echoActiveObjects.Count;
            float pose=story.PoseTime;
            float size=EchoGateSize(count);
            echoResult.gameObject.SetActive(still || pose>=RecordedEchoStory.PrizeAt+RecordedEchoStory.MaterializeAfter);
            for(int i=0;i<count;i++)
            {
                float slot=i-(count-1)*.5f;
                Vector3 gate=EchoGateCenter(i,count);
                float age=pose-RecordedEchoStory.ResultTurnAt(i,count);
                float contactAt=RecordedEchoStory.ResultContactAt(i,count);
                float face=still?1:Smooth(0,.27f,age);
                float land=still?1:Smooth(contactAt-.50f,contactAt,pose);
                float compression=still?0:ImmersiveMotion.Punch(pose-contactAt,.22f);
                float rise=still?0:Smooth(RecordedEchoStory.PrizeAt-.49f+i*.06f,RecordedEchoStory.PrizeAt+.10f+i*.06f,pose);
                float presence=rise*(1-Smooth(RecordedEchoStory.SettleFor(count)-.12f,RecordedEchoStory.SettleFor(count)+.58f,pose));
                EchoAperture aperture=echoApertures[i];
                aperture.Body.gameObject.SetActive(!still && presence>.008f);
                aperture.Body.localPosition=gate+Vector3.down*(.34f*(1-rise));
                // Keep the mechanism behind the object, retract its rim on contact.
                float retract=Smooth(.14f,.66f,age);
                aperture.Body.localPosition+=Vector3.forward*(.18f+.22f*retract);
                aperture.Body.localScale=Vector3.one*size*Mathf.Lerp(.39f,.75f,presence)*(1-.58f*retract);
                aperture.Body.localRotation=Quaternion.Euler(-9,-slot*8,0);
                aperture.Shutter.localRotation=Quaternion.Euler(-103*face,14*face,slot*7);
                aperture.Shutter.localPosition=new Vector3(0,.51f*face,-.013f+.14f*face);
                aperture.Shutter.gameObject.SetActive(face<.995f);
                Color color=EchoSlotColor(i,count);
                float flare=still?0:EchoLocalIntensity(age,i,count);
                float linked=Smooth(RecordedEchoStory.ConduitAt(i,count),RecordedEchoStory.ConvergenceAt(count),pose);
                EchoIndicator(aperture.Rim,Color.Lerp(color,EchoGold,linked),.11f+.64f*flare+.12f*face);
                EchoIndicator(aperture.Inlay,color,.07f+.31f*flare);
                FrameEchoConduit(aperture.Conduit,gate,i,count,pose,still);

                Transform socket=echoSockets[i];
                socket.gameObject.SetActive(still || rise>.08f);
                socket.localPosition=new Vector3(gate.x,1.24f+.10f*rise+.10f*(still?1:story.Rest)-.015f*compression,gate.z+.08f);
                EchoIndicator(echoSocketInsets[i],Color.Lerp(color,EchoGold,linked),land*(.24f+.77f*compression));
                Transform part=echoActiveObjects[i];
                float entrance=still?1:Smooth(RecordedEchoStory.MaterializeAfter,.68f,age);
                part.gameObject.SetActive(still || age>=RecordedEchoStory.MaterializeAfter);
                float scale=size*1.15f/echoObjectScales[i]*Mathf.Lerp(.62f,1,entrance);
                Vector3 airborne=gate+new Vector3(.035f*slot,.035f+.15f*entrance,-.30f*entrance);
                Vector3 settled=socket.localPosition+Vector3.up*(.065f+echoObjectHeights[i]*scale);
                Vector3 at=Vector3.Lerp(airborne,settled,land)+Vector3.up*(.048f*compression);
                float tilt=still?0:16f*Mathf.Sin(entrance*Mathf.PI)*(1-land);
                part.localScale=Vector3.one*scale;
                part.localRotation=Quaternion.Euler(tilt,slot*12-36*(1-entrance),tilt*.37f);
                part.localPosition=at-part.localRotation*(echoObjectCenters[i]*scale);
                if(usesDevice[i]) PoseResourceMechanism(part,(RewardObjectKind)prizeAxes[i],Mathf.Max(land,entrance*.85f));
            }
        }

        private void FrameEchoConduit(LineRenderer conduit,Vector3 gate,int slot,int count,float time,bool still)
        {
            float age=time-RecordedEchoStory.ConduitAt(slot,count);
            float travel=Smooth(0,RecordedEchoStory.ConvergenceAt(count)-RecordedEchoStory.ConduitAt(slot,count),age);
            float tail=Mathf.Max(0,travel-.44f);
            float fade=1-Smooth(.08f,.38f,time-RecordedEchoStory.ConvergenceAt(count));
            for(int i=0;i<conduit.positionCount;i++)
            {
                float t=Mathf.Lerp(tail,travel,i/(float)(conduit.positionCount-1));
                Vector3 point=Vector3.Lerp(gate+new Vector3(0,-.26f,-.10f),EchoArrival+Vector3.up*.04f,t);
                point.z-=.36f*Mathf.Sin(t*Mathf.PI);
                point.y+=.10f*Mathf.Sin(t*Mathf.PI*2);
                conduit.SetPosition(i,point);
            }
            CaseEffect(conduit,3,Color.Lerp(EchoSlotColor(slot,count),EchoGold,travel),still?0:Smooth(0,.10f,age)*fade,0,age,drawSeed);
        }

        private sealed class ScenicEnergy
        {
            public readonly Renderer Rays, Floor;
            public readonly Light Bounce;

            public ScenicEnergy(Renderer rays, Renderer floor, Light bounce)
            { Rays = rays; Floor = floor; Bounce = bounce; }
        }

        private ScenicEnergy CreateScenicEnergy(Transform parent)
        {
            Renderer rays = CaseQuad(parent, "Scenic reveal rays");
            Renderer floor = CaseQuad(parent, "Travelling floor light");
            floor.transform.rotation = Quaternion.Euler(90, 0, 0);
            Light bounce = Group("Scenic bounce light", parent).gameObject.AddComponent<Light>();
            bounce.type = LightType.Point;
            bounce.shadows = LightShadows.None;
            bounce.range = 6.2f;
            bounce.intensity = 0;
            return new ScenicEnergy(rays, floor, bounce);
        }

        // This goes through scene transparency on GLES. The direct glow and
        // spill use a fixed draw budget in normal and battery quality.
        private void SampleScenicEnergy(ScenicEnergy track, Vector3 center, float floorHeight, Color tint,
            float charge, EnergyRelease release, float seed)
        {
            Camera camera = WorldCamera;
            Transform rays = track.Rays.transform;
            Vector3 far = center + camera.transform.forward * 1.15f + Vector3.up * .32f;
            rays.SetPositionAndRotation(far, camera.transform.rotation * Quaternion.Euler(0, 0, release.Age * 21f));
            float depth = Mathf.Max(1, Vector3.Dot(far - camera.transform.position, camera.transform.forward));
            float height = 2 * depth * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            rays.localScale = new Vector3(height * camera.aspect * 1.58f, height * .93f, 1);
            float after = Mathf.Max(release.Fire, release.Wave * .77f);
            float glow = Mathf.Max(charge * .46f, Mathf.Max(after, release.Flash * .84f));
            CaseEffect(track.Rays, 4, Color.Lerp(tint * 1.52f, new Color(1.72f, 1.49f, 1.10f), release.Flash * .45f),
                glow * .96f, 0, release.Age, seed);

            Transform floor = track.Floor.transform;
            floor.position = new Vector3(center.x, floorHeight, center.z);
            float reach = Mathf.Lerp(.40f, 8.1f, EnergyRelease.WaveTravel(release.Age));
            floor.localScale = new Vector3(reach, reach * .81f, 1);
            CaseEffect(track.Floor, 5, tint * 1.7f, release.Wave * .93f, 0, release.Age, seed);
            track.Bounce.transform.position = center + camera.transform.forward * .67f + Vector3.up * .82f;
            track.Bounce.color = tint;
            track.Bounce.intensity = (release.Flash * 2.05f + after * 1.8f)*VisualPreferences.Draw.Light;
        }

        private Renderer CaseQuad(Transform parent, string name) =>
            Shape(parent, name, PrimitiveType.Quad, Vector3.zero, Vector3.one, caseEffectMaterial).GetComponent<Renderer>();

        private void CaseEffect(Renderer effect, int layer, Color tint, float opacity, float image, float age, float seed)
        {
            opacity = Mathf.Clamp01(opacity * (layer == 3 ? VisualPreferences.Draw.Sparks : VisualPreferences.Draw.Light));
            bool visible = opacity > .004f;
            effect.gameObject.SetActive(visible);
            if (!visible) return;
            effectProperties.Clear();
            effectProperties.SetFloat("_Layer", layer);
            effectProperties.SetColor("_Color", tint);
            effectProperties.SetVector("_Cue", new Vector4(image, opacity, age, seed));
            if(effect==caseWave)
            {
                var pos=effect.transform.localPosition;
                var span=effect.transform.localScale;
                effectProperties.SetVector("_Surface",new Vector4(pos.x-.12f,pos.z,span.x*.5f,span.y*.5f));
            }
            effect.SetPropertyBlock(effectProperties);
        }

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

    }
}
