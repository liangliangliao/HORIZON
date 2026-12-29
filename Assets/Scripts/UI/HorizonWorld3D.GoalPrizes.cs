// Restored from HORIZON c283f7f. See docs/REVEAL_RESTORATION.md.
using System.Collections.Generic;
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private Transform[] prizePieces,prizeSockets,prizeBeams,echoSockets;
        private Vector3[] prizeLandings;
        private int caseGainCount;
        private MaterialPropertyBlock effectProperties;
        private Renderer[] echoSocketInsets;
        private EchoAperture[] echoApertures;
        private readonly List<Transform> echoActiveObjects=new List<Transform>();
        private readonly List<float> echoObjectScales=new List<float>(), echoObjectHeights=new List<float>();
        private readonly List<Vector3> echoObjectCenters=new List<Vector3>();
        private Transform echoTrace,echoResult;
        private Material caseEffectMaterial;
        private ScenicEnergy energy;
        private float drawSeed,previousDrawTime;
        private Material rayMaterial;
        private int[] prizeAxes;

        // Both modes play the recorded result. Only the data and optional art overrides differ.
        internal RevealTheme BeginRewardDraw(RevealReceipt draw,GoalFilms films)
        {
            BeginGoalStage(false);
            caseGainCount=draw.Items;
            prizeAxes=draw.Axes;
            drawSeed=draw.Seed;
            previousDrawTime=-1;
            if(caseEffectMaterial==null)
            {
                effectProperties=new MaterialPropertyBlock();
                caseEffectMaterial=new Material(Resources.Load<Shader>("HorizonCaseEnergy"));
                caseEffectMaterial.mainTexture=Resources.Load<Texture2D>("HorizonCaseFlame");
                materials.Add(caseEffectMaterial);
                rayMaterial=new Material(Resources.Load<Shader>("HorizonPracticeRays"));
                materials.Add(rayMaterial);
                PrepareDrawSounds();
            }
            SetDrawCues(draw);
            drawPlaying=true;
            UpdateAudio();
            var theme=RevealTheme.From(draw);
            if(draw.Echo) BuildArchive(draw,films,theme);
            else BuildDay(draw,films,theme);
            PreparePrizeFrame(draw);
            for(int i=0;i<inwardBeams.Length;i++)
                inwardBeams[i]=CaseRibbon(goalStage,"Inward light "+i);
            return theme;
        }

        private Transform CustomPrize(Transform parent,RevealReceipt draw,GoalFilms films,int index)
        {
            if(draw.Life) return null;
            var film=films.Find(draw.Relics[index]);
            if(string.IsNullOrEmpty(film.asset)) return null;
            var prefab=Resources.Load<GameObject>("GoalArt/"+film.asset+"-relic");
            return prefab==null?null:Instantiate(prefab,parent,false).transform;
        }

        private LineRenderer CaseRibbon(Transform parent, string name)
        {
            LineRenderer ribbon = CausalLine(parent, name, Vector3.zero, Vector3.zero, caseEffectMaterial, 1);
            ribbon.positionCount = 2;
            ribbon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ribbon.receiveShadows = false;
            return ribbon;
        }

        public Vector2 SampleRewardDraw(RevealReceipt draw,RevealMoment moment,EnergyRelease release,bool still,bool replay)
        {
            drawMoment=moment;
            Vector3 seam=draw.Echo?SampleArchive(draw,moment.Age,release,still):SampleDay(moment.Age,release,still);
            SampleRewardChargeBeams(inwardBeams,goalStage.InverseTransformPoint(seam),GatherTint,
                still || moment.Held?0:moment.Charge,moment.Pose,drawSeed);
            SampleDrawSound(draw,moment,still,replay);
            previousDrawTime=moment.Time;
            return WorldCamera.WorldToViewportPoint(seam);
        }
    }
}
