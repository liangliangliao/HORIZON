using System;
using System.Collections.Generic;
using System.Linq;

namespace Horizon.Game
{
    public enum RewardObjectKind { EnergyCell, FocusLens, WarmLamp, MoneyWallet, ConnectionRing, ToolKit,
        InsightPrism, HorizonLens, PredictionPanel, Projector, RouteLock, TriggerObject, RepairKit,
        MemoryFilm, BrokenLink, RealityMilestone, ConvergencePrism, CausalChain, OrbitNode, ReservoirCore }
    public enum RewardObjectClass { Resource, System, Milestone }
    public enum RewardObjectForm { Default, Cell, ParallelCells, CellPack, BatteryPack, StorageUnit, EnergyCore,
        SingleLens, DoubleLens, OpticalDevice, Coin, Wallet, CashBundle, Vault, Tool, ToolBox }
    public enum TriggerAppearance { Alarm, Key, Appointment, Ticket, Countdown, Reminder, Commitment, Deposit }
    public enum CinematicPhase { Anticipation, Charge, Escalation, HeroMoment, HitStop, Impact,
        Multiplication, SecondReveal, Jackpot, Settlement, ReturnToGame }

    // Persisted with the domain event, before observers run. Never read mutable game
    // state during a movie, and never manufacture historical failures or resource gains.
    [Serializable]
    public sealed class RewardEvidence
    {
        public string id, label;
        public int day;
        public CausalNodeKind kind;
        // Older receipts have no recorded edges. Never infer causal links from
        // their chronological order; new movies retain the observed graph.
        public List<string> parentIds = new List<string>();
        public RewardEvidence Copy()
        {
            var copy = (RewardEvidence)MemberwiseClone();
            copy.parentIds = new List<string>(parentIds ?? new List<string>()); return copy;
        }
    }
    [Serializable]
    public sealed class RewardReceipt
    {
        public bool resourcesRecorded;
        public bool predictionRecorded, predictionResolved;
        public ResourceDelta predicted = new ResourceDelta(), actual = new ResourceDelta();
        public ResourceDelta resources = new ResourceDelta();
        public string action, triggerId, sourceCardId;
        public int sourceDay, destinationDay, orbitBits, orbitIndex = -1, horizonLevel;
        public string futureMeaning;
        public List<RewardEvidence> causes = new List<RewardEvidence>();
        public List<RewardEvidence> pastFailures = new List<RewardEvidence>();
        public List<MemoryFrame> frames = new List<MemoryFrame>();
        public RewardReceipt Copy()
        {
            var copy = (RewardReceipt)MemberwiseClone(); copy.resources = ResourceMath.Copy(resources);
            copy.predicted = ResourceMath.Copy(predicted); copy.actual = ResourceMath.Copy(actual);
            copy.causes = (causes ?? new List<RewardEvidence>()).Select(x => x.Copy()).ToList();
            copy.frames = MemoryFrame.CopyFrames(frames);
            copy.pastFailures = (pastFailures ?? new List<RewardEvidence>()).Select(x => x.Copy()).ToList(); return copy;
        }
        public static RewardReceipt Capture(DomainEventKind kind, CausalNode node, IList<CausalNode> graph,
            int orbitBits, int horizon, string trigger)
        {
            var receipt = new RewardReceipt { orbitBits = orbitBits, horizonLevel = horizon, triggerId = trigger };
            if (node == null) return receipt;
            if (node.effectRecorded && (kind == DomainEventKind.ActionTaken || kind == DomainEventKind.TimeEcho || kind == DomainEventKind.Breakthrough))
            { receipt.resourcesRecorded = true; receipt.resources = ResourceMath.Copy(node.effect); }
            var observed = CausalGraph.ObservedGraph(graph.ToList());
            var causes = CausalGraph.Ancestors(observed, node.id).OrderBy(n => n.day).ThenBy(n => n.depth).ToList();
            foreach (CausalNode n in causes)
            {
                var evidence = new RewardEvidence { id = n.id, day = n.day, kind = n.type, label = n.label,
                    parentIds = CausalGraph.ObservedParents(n) };
                if (n.type == CausalNodeKind.Memory && kind == DomainEventKind.PatternBroken) receipt.pastFailures.Add(evidence);
                else receipt.causes.Add(evidence);
            }
            CausalNode action = node.type == CausalNodeKind.Action ? node : causes.LastOrDefault(n => n.type == CausalNodeKind.Action);
            receipt.action = action?.label ?? node.label; receipt.sourceDay = action?.day ?? node.day;
            if (!node.originHidden) receipt.sourceCardId = action?.cardId;
            if (node.originHidden) { receipt.sourceDay = 0; receipt.action = "暂未显现的来路"; }
            return receipt;
        }
    }

    public sealed class MaterialReward
    {
        public readonly RewardObjectKind Kind;
        public readonly RewardObjectClass Class;
        public readonly decimal Amount;
        public readonly int VisualCount, Scale;
        public readonly RewardObjectForm Form;
        public readonly string Copy;
        public MaterialReward(RewardObjectKind kind, RewardObjectClass category, string copy, decimal amount = 0)
        {
            Kind = kind; Class = category; Copy = copy; Amount = amount;
            long magnitude = (long)Math.Ceiling(Math.Abs(amount));
            Form = FormFor(kind, magnitude);
            // Large receipts become a device, rather than hundreds of meshes.
            VisualCount = category == RewardObjectClass.Resource ? magnitude <= 5 ? (int)magnitude : magnitude < 20 ? 3 : 1 : 1;
            Scale = magnitude >= 100 ? 4 : magnitude >= 50 ? 3 : magnitude >= 20 ? 2 : magnitude >= 5 ? 1 : 0;
            if (kind == RewardObjectKind.EnergyCell && magnitude >= 10 ||
                kind == RewardObjectKind.FocusLens && magnitude >= 5 || kind == RewardObjectKind.MoneyWallet ||
                kind == RewardObjectKind.ToolKit) VisualCount = magnitude == 0 && category == RewardObjectClass.Resource ? 0 : 1;
            if (kind == RewardObjectKind.WarmLamp && magnitude >= 5) VisualCount = 5;
        }
        private static RewardObjectForm FormFor(RewardObjectKind kind, long magnitude)
        {
            if (kind == RewardObjectKind.EnergyCell) return magnitude >= 100 ? RewardObjectForm.EnergyCore : magnitude >= 20 ? RewardObjectForm.StorageUnit :
                magnitude >= 10 ? RewardObjectForm.BatteryPack : magnitude >= 5 ? RewardObjectForm.CellPack : magnitude >= 2 ? RewardObjectForm.ParallelCells : RewardObjectForm.Cell;
            if (kind == RewardObjectKind.FocusLens) return magnitude >= 5 ? RewardObjectForm.OpticalDevice : magnitude >= 2 ? RewardObjectForm.DoubleLens : RewardObjectForm.SingleLens;
            if (kind == RewardObjectKind.MoneyWallet) return magnitude >= 20 ? RewardObjectForm.Vault : magnitude >= 5 ? RewardObjectForm.CashBundle : magnitude >= 2 ? RewardObjectForm.Wallet : RewardObjectForm.Coin;
            if (kind == RewardObjectKind.ToolKit) return magnitude >= 5 ? RewardObjectForm.ToolBox : RewardObjectForm.Tool;
            return RewardObjectForm.Default;
        }
    }
    public sealed class PresentationBeat
    {
        public readonly float Time;
        public readonly int Multiplier;
        public string Copy { get { return "光场强度档 " + Multiplier; } }
        public PresentationBeat(float time, int multiplier) { Time = time; Multiplier = multiplier; }
    }
    public sealed class CinematicCue
    {
        public readonly float Time;
        public readonly CinematicPhase Phase;
        public readonly string Copy;
        public readonly int NodeIndex;
        public readonly bool NodeHit;
        public CinematicCue(float time, CinematicPhase phase, string copy = "", int nodeIndex = -1)
        { Time = time; Phase = phase; Copy = copy; NodeIndex = nodeIndex; NodeHit = nodeIndex >= 0; }
    }
    public sealed class RewardPlan
    {
        public readonly DomainEvent Event;
        public readonly IReadOnlyList<MaterialReward> Objects;
        public readonly IReadOnlyList<CinematicCue> Cues;
        public readonly float Duration;
        public readonly int PresentationMultiplier;
        public readonly IReadOnlyList<PresentationBeat> PresentationBeats;
        public readonly CinematicOutcome Outcome;
        public readonly OrbitCinematic Orbit;
        public readonly bool RecordedEcho;
        public RewardPlan(DomainEvent e, List<MaterialReward> objects, List<CinematicCue> cues, float duration, int multiplier,
            List<PresentationBeat> beats = null, OrbitCinematic orbit = null)
        { Event = e.Copy(); Objects = objects.AsReadOnly(); Cues = cues.OrderBy(c => c.Time).ToList().AsReadOnly(); Duration = duration; PresentationMultiplier = multiplier;
            PresentationBeats = (beats ?? new List<PresentationBeat> { new PresentationBeat(0, multiplier) }).AsReadOnly(); Outcome=new CinematicOutcome(Event);
            Orbit = orbit; RecordedEcho = RewardDirector.HasRecordedEcho(Event, objects); }
        public int PresentationMultiplierAt(float time)
        { int value = 1; foreach (PresentationBeat beat in PresentationBeats) { if (beat.Time > time) break; value = beat.Multiplier; } return value; }
        public string ResourceCopy { get { return string.Join(" · ", Objects.Where(o => o.Class == RewardObjectClass.Resource).Select(o => o.Copy)); } }
    }

    // Presentation only: no wallet, session, RNG, probability or ApplyEffect access.
    public static class RewardPlayback
    {
        // Bookkeeping emit order is not the narrative order. Sort a new view:
        // never rewrite saved events, causal edges, amounts or rarity.
        public static IReadOnlyList<DomainEvent> Pending(IEnumerable<DomainEvent> events)
        { return events.Where(e=>!e.acknowledged).OrderBy(e=>e.day)
            .ThenBy(e=>e.kind==DomainEventKind.ActionTaken || e.kind==DomainEventKind.TimeEcho?0:1).ToList(); }
        public static DomainEvent Prerequisite(IEnumerable<DomainEvent> events,DomainEvent reward)
        {
            return Pending(events).FirstOrDefault(e=>e.day==reward.day &&
                (e.kind==DomainEventKind.ActionTaken || e.kind==DomainEventKind.TimeEcho) &&
                (e.nodeId==reward.nodeId && !string.IsNullOrEmpty(e.nodeId) ||
                 !string.IsNullOrEmpty(e.receipt?.action) && e.receipt.action==reward.receipt?.action)) ?? reward;
        }
    }

    public static class RewardDirector
    {
        public const string Version = "1.1";
        public static RewardPlan Direct(DomainEvent source) => Direct(source, null);

        public static RewardPlan DirectOrbit(IReadOnlyList<DomainEvent> sources)
        {
            if (sources == null || sources.Count == 0 || !sources.All(OrbitCinematic.HasRecordedNode) ||
                sources.Any(source => source.day != sources[0].day))
                throw new ArgumentException("Orbit sequences require recorded activations on one day.", nameof(sources));
            for (int i = 1; i < sources.Count; i++)
                if (sources[i].receipt.orbitBits != (sources[i - 1].receipt.orbitBits | (1 << sources[i].receipt.orbitIndex)) ||
                    sources[i].receipt.orbitBits == sources[i - 1].receipt.orbitBits)
                    throw new ArgumentException("Orbit sequences require consecutive state changes.", nameof(sources));
            return Direct(sources[0], sources);
        }

        internal static bool HasRecordedEcho(DomainEvent source, IEnumerable<MaterialReward> objects) =>
            source.kind == DomainEventKind.TimeEcho && source.receipt?.sourceDay > 0 && source.receipt.sourceDay < source.day &&
            !string.IsNullOrWhiteSpace(source.receipt.action) &&
            (objects.Any(item => item.Class == RewardObjectClass.Resource && item.Amount > 0) ||
             source.receipt.resourcesRecorded && !string.IsNullOrEmpty(source.receipt.sourceCardId));

        private static RewardPlan Direct(DomainEvent source, IReadOnlyList<DomainEvent> orbitSources)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            DomainEvent e = source.Copy(); RewardReceipt r = e.receipt ?? new RewardReceipt();
            var objects = new List<MaterialReward>();
            if (r.resourcesRecorded)
            {
                bool fractional = r.resources?.ticks?.Length == 6;
                int[] axes = fractional ? r.resources.ticks : ResourceMath.Axes(r.resources);
                string[] names = { "精力", "心情", "专注", "金钱", "关系", "能力" };
                RewardObjectKind[] kinds = { RewardObjectKind.EnergyCell, RewardObjectKind.WarmLamp, RewardObjectKind.FocusLens,
                    RewardObjectKind.MoneyWallet, RewardObjectKind.ConnectionRing, RewardObjectKind.ToolKit };
                for (int i = 0; i < axes.Length; i++)
                {
                    if (axes[i] == 0) continue;
                    string value = fractional ? PracticeReward.Format(axes[i]) : axes[i].ToString();
                    decimal amount = fractional ? axes[i] / (decimal)PracticeReward.Unit : axes[i];
                    objects.Add(new MaterialReward(kinds[i], RewardObjectClass.Resource,
                        names[i] + " " + (amount > 0 ? "+" : "") + value, amount));
                }
            }
            RewardObjectKind? system = ObjectFor(e.kind);
            if (system.HasValue) objects.Add(new MaterialReward(system.Value, IsMilestone(e.kind) ? RewardObjectClass.Milestone : RewardObjectClass.System, e.title));
            if (r.predictionRecorded && (e.kind == DomainEventKind.Synchronized || e.kind == DomainEventKind.Surprise))
                objects.Add(new MaterialReward(RewardObjectKind.PredictionPanel, RewardObjectClass.System, e.detail));
            float duration = Duration(e.tier);
            bool causalMovie=e.kind==DomainEventKind.Cascade || e.kind==DomainEventKind.CausalSingularity;
            // A node is a readable event, not a 150ms decorative flash. Reserve
            // its full sentence before constructing the common sensory clock.
            var orderedCauses=CausalRelayPlan.OrderedEvidence(r.causes);
            if(causalMovie && orderedCauses.Count>0)
                duration=Math.Max(duration,5f+orderedCauses.Sum(c=>CausalNodeSeconds(c.label))+12f);
            int multiplier = PresentationStrength(e);
            var cues = new List<CinematicCue>();
            bool recordedEcho = HasRecordedEcho(e, objects);
            if (recordedEcho)
            {
                int results=objects.Count(item=>item.Class==RewardObjectClass.Resource && item.Amount>0);
                float settle=RecordedEchoStory.SettleFor(results);
                duration = RecordedEchoStory.DurationFor(results);
                string origin = "第 " + r.sourceDay + " 天 · 「" + PresentationCopy.Chinese(r.action) + "」";
                cues.Add(new CinematicCue(0, CinematicPhase.Anticipation, origin));
                cues.Add(new CinematicCue(RecordedEchoStory.PrepareAt, CinematicPhase.Charge, origin));
                cues.Add(new CinematicCue(RecordedEchoStory.DevelopAt, CinematicPhase.Escalation, origin));
                cues.Add(new CinematicCue(RecordedEchoStory.DockAt, CinematicPhase.HeroMoment, origin));
                cues.Add(new CinematicCue(RecordedEchoStory.HoldAt, CinematicPhase.HitStop, origin));
                cues.Add(new CinematicCue(RecordedEchoStory.ImpactAt, CinematicPhase.Impact, "回声抵达"));
                cues.Add(new CinematicCue(RecordedEchoStory.RevealAt, CinematicPhase.Multiplication, "本次实际变化"));
                cues.Add(new CinematicCue(settle, CinematicPhase.SecondReveal, origin));
                if(results>0) cues.Add(new CinematicCue(settle+.04f, CinematicPhase.Jackpot, origin));
                cues.Add(new CinematicCue(settle+.15f, CinematicPhase.Settlement, e.detail));
                cues.Add(new CinematicCue(duration, CinematicPhase.ReturnToGame));
            }
            else if (e.tier >= RewardTier.Epic)
            {
                string[] copy = Story(e, r);
                // Give the viewer time to identify the subject before light and
                // multiplier compete for attention. The multiplier now follows
                // impact instead of sharing its first frame.
                float[] fractions = { 0, .10f, .23f, .36f, .47f, .50f, .64f, .74f, .84f, .92f, 1 };
                for (int i = 0; i < fractions.Length; i++)
                    cues.Add(new CinematicCue(fractions[i] * duration,(CinematicPhase)i,SafeCopy(copy[i],(CinematicPhase)i)));
                cues.RemoveAll(c => c.Phase == CinematicPhase.HitStop);
                cues.Add(new CinematicCue(duration*.50f-HoldDuration(e.tier),CinematicPhase.HitStop,copy[4]));
                // One cue fires all senses on the same frame. Hit-stop ends at Impact.
                if (e.kind == DomainEventKind.Cascade || e.kind == DomainEventKind.CausalSingularity)
                {
                    cues.RemoveAll(c=>c.Phase==CinematicPhase.Charge);
                    cues.Add(new CinematicCue(1.2f,CinematicPhase.Charge,SafeCopy(copy[1],CinematicPhase.Charge)));
                    int count = orderedCauses.Count;
                    float time = 3.2f;
                    for (int i = 0; i < count; i++)
                    { cues.Add(new CinematicCue(time, CinematicPhase.Escalation, orderedCauses[i].label, i)); time += CausalNodeSeconds(orderedCauses[i].label); }
                    // Final network impact follows the final node and a visible
                    // breath-hold. This used to be 150ms and read as a dropped
                    // frame on a phone rather than intentional suspense.
                    cues.RemoveAll(c => !c.NodeHit && c.Phase >= CinematicPhase.Escalation);
                    float hit = count == 0 ? duration * .45f : time;
                    cues.Add(new CinematicCue(Math.Max(0,Math.Min(hit-.001f,3.1f)),CinematicPhase.Escalation,
                        SafeCopy(copy[2],CinematicPhase.Escalation)));
                    cues.Add(new CinematicCue(Math.Max(0, hit - .0005f), CinematicPhase.HeroMoment,SafeCopy(e.title,CinematicPhase.HeroMoment)));
                    cues.Add(new CinematicCue(hit, CinematicPhase.HitStop, "每一条光，都有真实的来路。"));
                    float release=hit+HoldDuration(e.tier);
                    cues.Add(new CinematicCue(release,CinematicPhase.Impact,SafeCopy(e.detail,CinematicPhase.Impact)));
                    float remaining = duration - release;
                    cues.Add(new CinematicCue(release + remaining * .18f, CinematicPhase.Multiplication, "每条来路，都留下了变化。"));
                    cues.Add(new CinematicCue(release + remaining * .40f, CinematicPhase.SecondReveal, "整个时间网络被点亮。"));
                    cues.Add(new CinematicCue(release + remaining * .64f,CinematicPhase.Jackpot,SafeCopy(e.title,CinematicPhase.Jackpot)));
                    cues.Add(new CinematicCue(release + remaining * .84f,CinematicPhase.Settlement,SafeCopy(e.detail,CinematicPhase.Settlement)));
                    cues.Add(new CinematicCue(duration, CinematicPhase.ReturnToGame));
                }
            }
            else if (e.kind == DomainEventKind.TimeEcho)
            {
                string origin=r.sourceDay>0?"D"+r.sourceDay+" · "+r.action:e.detail;
                string provenance=r.sourceDay>0?"这个结果来自 D"+r.sourceDay+" 的行动。":e.detail;
                string[] copy={"过去的一次行动，正在向你靠近。","沿时间线，回到原来的行动。",origin,origin,provenance,
                    e.detail,"逐一看清这次回来的变化。",
                    string.Join(" · ",objects.Select(o=>o.Copy)),e.title,
                    r.sourceDay>0?"这个结果来自 Day "+r.sourceDay+" 的行动。\n"+e.detail:e.detail,""};
                AddCues(cues,duration,copy,e.tier);
            }
            else
            {
                AddCues(cues,duration,Story(e,r),e.tier);
            }
            if(!recordedEcho) duration=CinematicReading.Retime(e,cues,duration);
            float impact = cues.Single(cue => !cue.NodeHit && cue.Phase == CinematicPhase.Impact).Time;
            if (OrbitCinematic.HasRecordedNode(e))
            {
                int reveal = cues.FindIndex(cue => !cue.NodeHit && cue.Phase == CinematicPhase.Multiplication);
                cues[reveal] = new CinematicCue(impact + .23f, CinematicPhase.Multiplication, cues[reveal].Copy);
            }
            OrbitCinematic orbit = null;
            if (OrbitCinematic.HasRecordedNode(e))
            {
                float overview = cues.Single(cue => cue.Phase == CinematicPhase.SecondReveal).Time;
                orbit = new OrbitCinematic(orbitSources ?? new[] { e }, impact, overview);
            }
            var beats = new List<PresentationBeat>();
            if (e.kind == DomainEventKind.PatternBroken && e.tier == RewardTier.Mythic)
            {
                beats.Add(new PresentationBeat(duration * .09f, 2)); beats.Add(new PresentationBeat(duration * .20f, 5));
                beats.Add(new PresentationBeat(duration * .40f, 20)); beats.Add(new PresentationBeat(duration * .54f, 100));
                if (multiplier > 100) beats.Add(new PresentationBeat(duration * .75f, multiplier));
            }
            else { beats.Add(new PresentationBeat(0, 1)); beats.Add(new PresentationBeat(cues.First(c => c.Phase == CinematicPhase.Impact).Time, multiplier)); }
            return new RewardPlan(e, objects, cues, duration, multiplier, beats, orbit);
        }
        public static float CausalNodeSeconds(string copy)
        { return Math.Max(2.6f,CinematicReading.ReadSeconds(copy)+.5f); }
        // These values control sensory intensity only. Never reuse them as causal
        // depth, resilience, resource amounts, or an input to the rule engine.
        public static int PresentationStrength(DomainEvent e)
        {
            if (e.tier == RewardTier.Mythic)
            {
                if (e.kind == DomainEventKind.CausalSingularity && e.chainSize >= 9) return e.chainSize >= 16 ? 500 : 300;
                if (e.kind == DomainEventKind.PatternBroken && e.chainSize >= 9 && (e.receipt?.pastFailures?.Count ?? 0) >= 5)
                    return e.chainSize >= 16 && e.receipt.pastFailures.Count >= 8 ? 500 : 300;
                if (e.kind == DomainEventKind.RealityConvergence && (e.receipt?.causes?.Select(x => x.kind).Distinct().Count() ?? 0) >= 3) return 300;
                return 100;
            }
            return e.tier == RewardTier.Epic ? 50 : e.tier == RewardTier.Major ? 20 : e.tier == RewardTier.Combo ? 5 : e.tier == RewardTier.Local ? 2 : 1;
        }
        public static TriggerAppearance TriggerForm(string id)
        {
            switch (id)
            {
                case "appointment": return TriggerAppearance.Appointment;
                case "ticket": return TriggerAppearance.Ticket;
                case "route": case "place": case "environment": return TriggerAppearance.Key;
                case "deadline": return TriggerAppearance.Countdown;
                case "friend": return TriggerAppearance.Reminder;
                case "promise": return TriggerAppearance.Commitment;
                case "deposit": return TriggerAppearance.Deposit;
                default: return TriggerAppearance.Alarm;
            }
        }
        public static float Duration(RewardTier tier)
        { switch (tier) { case RewardTier.Micro: return 2.6f; case RewardTier.Local: return 3.4f; case RewardTier.Combo: return 4.6f; case RewardTier.Major: return 6.2f; case RewardTier.Epic: return 9.2f; default: return 14.2f; } }

        private static void AddCues(List<CinematicCue> cues,float duration,string[] copy,RewardTier tier)
        {
            float[] fractions={0,.10f,.23f,.36f,.47f,.50f,.64f,.74f,.84f,.92f,1};
            for(int i=0;i<fractions.Length;i++)
            {
                float time=fractions[i]*duration;
                if((CinematicPhase)i==CinematicPhase.HitStop) time=duration*.50f-HoldDuration(tier);
                CinematicPhase phase=(CinematicPhase)i;
                cues.Add(new CinematicCue(Math.Max(0,time),phase,SafeCopy(i<copy.Length?copy[i]:"",phase)));
            }
        }

        private static string SafeCopy(string copy,CinematicPhase phase)
        {
            if(!string.IsNullOrWhiteSpace(copy) || phase==CinematicPhase.ReturnToGame) return copy??"";
            switch(phase)
            {
                case CinematicPhase.Anticipation:return "一个新的变化即将发生。";
                case CinematicPhase.Charge:return "光正在聚向这次变化。";
                case CinematicPhase.Escalation:return "它的来路逐渐清晰。";
                case CinematicPhase.HeroMoment:return "把注意力留在这里。";
                case CinematicPhase.HitStop:return "屏息 · 即将揭晓。";
                case CinematicPhase.Impact:return "结果抵达。";
                case CinematicPhase.Multiplication:return "这次变化，正在逐一显现。";
                case CinematicPhase.SecondReveal:return "第二重变化展开。";
                case CinematicPhase.Jackpot:return "完整结果已经出现。";
                default:return "这次变化已经被记录。";
            }
        }

        private static float HoldDuration(RewardTier tier)
        { switch(tier) { case RewardTier.Micro:return .12f; case RewardTier.Local:return .16f; case RewardTier.Combo:return .22f;
            case RewardTier.Major:return .32f; case RewardTier.Epic:return .42f; default:return .55f; } }
        public static RewardObjectKind? ObjectFor(DomainEventKind kind)
        {
            switch (kind)
            {
                case DomainEventKind.PredictionLocked: return RewardObjectKind.PredictionPanel;
                case DomainEventKind.Synchronized: case DomainEventKind.Surprise: return RewardObjectKind.InsightPrism;
                case DomainEventKind.DecisionLocked: case DomainEventKind.DecisionReopened: return RewardObjectKind.RouteLock;
                case DomainEventKind.TriggerEquipped: return RewardObjectKind.TriggerObject;
                case DomainEventKind.FailAndAgain: case DomainEventKind.Comeback: return RewardObjectKind.RepairKit;
                case DomainEventKind.VictoryAnchor: return RewardObjectKind.Projector;
                case DomainEventKind.FutureMemory: case DomainEventKind.DejaVu: return RewardObjectKind.MemoryFilm;
                case DomainEventKind.PatternBroken: return RewardObjectKind.BrokenLink;
                case DomainEventKind.RealityNode: case DomainEventKind.Victory: return RewardObjectKind.RealityMilestone;
                case DomainEventKind.RealityConvergence: return RewardObjectKind.ConvergencePrism;
                case DomainEventKind.Overdrive: case DomainEventKind.HorizonChanged: return RewardObjectKind.HorizonLens;
                case DomainEventKind.Cascade: case DomainEventKind.CausalSingularity: return RewardObjectKind.CausalChain;
                case DomainEventKind.OrbitActivated: case DomainEventKind.AllLinked: return RewardObjectKind.OrbitNode;
                case DomainEventKind.Breakthrough: return RewardObjectKind.ReservoirCore;
                default: return null;
            }
        }
        public static bool IsMilestone(DomainEventKind kind)
        { return kind == DomainEventKind.PatternBroken || kind == DomainEventKind.RealityConvergence || kind == DomainEventKind.RealityNode ||
            kind == DomainEventKind.FutureMemory || kind == DomainEventKind.HorizonChanged || kind == DomainEventKind.AllLinked ||
            kind == DomainEventKind.OrbitActivated || kind == DomainEventKind.Cascade || kind == DomainEventKind.CausalSingularity ||
            kind == DomainEventKind.Victory; }
        private static string[] Story(DomainEvent e, RewardReceipt r)
        {
            if(e.kind==DomainEventKind.ActionTaken)
            {
                string future=r.destinationDay>e.day?"回声已送往第 "+r.destinationDay+" 天。":r.futureMeaning??"今天的变化已留下。";
                return new[] {"你选择了「"+(r.action??e.title)+"」。","这次行动，正在进入时间线。",
                    "先看见今天的付出与变化。",r.action??e.title,"变化即将逐一显现。","今天，这些变化已经发生。",
                    "每一项，都按实际记录揭晓。",future,r.futureMeaning??e.title,future+"\n"+(r.futureMeaning??""),""};
            }
            if(e.kind==DomainEventKind.OrbitActivated)
                return new[] {"你的一次行动，改变了未来方向。","这次行动的来路正在显现。",r.action??e.title,
                    r.action??e.title,"一个方向，正在被点亮。",CinematicOutcome.EventTitle(e),
                    CinematicOutcome.EventTitle(e),e.detail,e.title,e.detail,""};
            if (e.kind == DomainEventKind.PatternBroken) return new[] {
                "你又一次来到了这里。", "过去的时间线，从身后浮现。", "过去，你多次在这里中断。", r.action ?? e.detail,
                "这一刻，时间停住。", "这一次，你穿过了旧中断点。", "你在挫折之后重新开始了。",
                "旧路线碎裂，当前路线继续生成。", "过去多次在这里停下。这一次，你没有。", "模式突破纪念物已留下。", "" };
            if (e.kind == DomainEventKind.RealityConvergence) return new[] {
                "IMAGINATION · SIMULATION · REALITY", "你曾经想象。", "你曾经预演。", "现在，它真实发生了。", "三条路径锁定同一个事件。",
                "想象、模拟与现实，真正重合。", e.detail, "三条已有路径，汇聚成一个纪念体。", "REALITY CONVERGENCE", "现实节点将永久留在你的星座。", "" };
            if (e.kind == DomainEventKind.Overdrive) return new[] {
                "远处的未来，开始清晰。", "噪点减少，因果线浮现。", "你能看见更多隐藏的来路。", "短时间，看得极清楚。", "视野展开。", e.title, e.detail,
                "过去与未来，第一次同时清晰。", e.title, e.detail, "" };
            if(e.kind==DomainEventKind.PredictionLocked || e.kind==DomainEventKind.DecisionLocked ||
                e.kind==DomainEventKind.DecisionReopened || e.kind==DomainEventKind.TriggerEquipped ||
                e.kind==DomainEventKind.VictoryAnchor)
                return new[] { e.title, "这一步正在被记录。", e.detail, "把注意力放在这一次选择。", "动作暂时停住。",
                    e.detail, "结果即将确认。", "它将进入之后的时间线。", e.title, e.detail, "" };
            if(e.kind==DomainEventKind.FailAndAgain || e.kind==DomainEventKind.OpportunityExpired || e.kind==DomainEventKind.MomentumExpired)
                return new[] { e.title, "时间线正在收紧。", e.detail, "看清这一次发生了什么。", "这一刻，先停住。",
                    e.detail, "影响正在落下。", "这次变化会被如实保留。", e.title, e.detail, "" };
            if(e.kind==DomainEventKind.Synchronized || e.kind==DomainEventKind.Surprise)
                return new[] { "预测与现实，即将相遇。", "两条记录开始靠近。", "原预测正在显现。", e.title,
                    "屏息 · 对照即将完成。", e.detail, "差异已经可以看见。", "来源逐一展开。", e.title, e.detail, "" };
            if(e.kind==DomainEventKind.PatternReinforced)
                return new[] { e.title, "熟悉的路线再次出现。", e.detail, "重复正在形成形状。", "这一刻，先看清它。",
                    e.detail, "重复次数正在显现。", "这条模式被留下记录。", e.title, e.detail, "" };
            return new[] { e.title, "积累的因果，开始回应。", e.detail, e.title, "每一次改变，都有来路。", e.detail,
                e.chainSize > 0 ? e.chainSize+" 条真实来路，在这里连接。" : e.detail, "整个时间网络被点亮。", e.title, e.detail, "" };
        }
    }

    // Pure, pauseable clock. Drains crossed cues once even after a slow frame.
    // Skipping discards sensory cues; it does not replay impact or grant a reward.
    public sealed class CinematicClock
    {
        public readonly RewardPlan Plan;
        public float Elapsed { get; private set; }
        public bool Paused { get; private set; }
        public bool Finished { get; private set; }
        private int next;
        public CinematicClock(RewardPlan plan) { Plan = plan ?? throw new ArgumentNullException(nameof(plan)); }
        public void Pause(bool value) { Paused = value; }
        public void Advance(float delta, Action<CinematicCue> deliver)
        {
            if (Paused || Finished) return;
            if (float.IsNaN(delta) || float.IsInfinity(delta) || delta < 0) throw new ArgumentOutOfRangeException(nameof(delta));
            Elapsed = Math.Min(Plan.Duration, Elapsed + delta);
            while (next < Plan.Cues.Count && Plan.Cues[next].Time <= Elapsed) deliver(Plan.Cues[next++]);
            Finished = Elapsed >= Plan.Duration;
        }
        public void Skip() { next = Plan.Cues.Count; Elapsed = Plan.Duration; Finished = true; }
    }
}
