using System;

namespace Horizon.Game
{
    // Offsets keep missing fields in old JsonUtility saves at 100%.
    public readonly struct DrawTuning
    {
        public readonly float Light, Sparks, Kick, CueLevel, Volume;
        public static int Percent(int bias) => 100 + Math.Max(-100, Math.Min(60, bias));
        public DrawTuning(PlayerPreferences p)
        {
            float master = p.reducedMotion ? 0 : Percent(p.drawPower) * .01f;
            Light = Math.Min(p.batterySaver ? .75f : 1.65f, master * Percent(p.drawGlow) * .01f);
            Sparks = Math.Min(p.batterySaver ? .4f : 1.6f, master * Percent(p.drawSparks) * .01f);
            Kick = Math.Min(1.5f, master * Percent(p.drawKick) * .01f);
            CueLevel = Math.Min(1, Percent(p.drawVolume) * .01f);
            Volume = p.sound ? CueLevel : 0;
        }
    }

    public enum PrizeFace { Small, Medium, Large, Double, Triple, Cascade, Stop }
    public enum DrawPhase { Select, Decide, Complete }

    public readonly struct PrizeStep
    {
        public readonly PrizeFace Face;
        public readonly int Before, After, Slot;
        public bool Multiplier => Face == PrizeFace.Double || Face == PrizeFace.Triple;
        public string Label => Face == PrizeFace.Stop ? "停牌" : Multiplier ? (Face == PrizeFace.Double ? "×2" : "×3") :
            "+" + (After - Before);
        public PrizeStep(int slot, PrizeFace face, int before)
        {
            Slot = slot; Face = face; Before = before;
            switch (face)
            {
                case PrizeFace.Small: After = before + 100; break;
                case PrizeFace.Medium: After = before + 250; break;
                case PrizeFace.Large: After = before + 500; break;
                case PrizeFace.Double: After = before * 2; break;
                case PrizeFace.Triple: After = before * 3; break;
                case PrizeFace.Cascade: After = before + 150 + 300 + 600; break;
                default: After = before; break;
            }
        }
    }

    // Persist choices, never an editable subtotal or a second resource payout.
    // 3 bits per pick, least significant first. Zero is the end marker.
    [Serializable]
    public sealed class DrawTicket
    {
        public int picks;
        public bool continued, banked;
    }

    public sealed class PrizeDraw
    {
        public const int Slots = 7;
        public readonly int Limit, Initial;
        public int Count { get; private set; }
        public int Score { get; private set; }
        public DrawPhase Phase { get; private set; }
        public PrizeStep Last => history[Math.Max(0, Count - 1)];
        public PrizeStep Step(int i) => history[i];
        private readonly PrizeFace[] deck = new PrizeFace[Slots];
        private readonly PrizeStep[] history = new PrizeStep[Slots];
        private readonly DrawTicket ticket;
        private int mask;
        public bool Opened(int slot) => (mask & (1 << slot)) != 0;
        public int NextSlot
        {
            get
            {
                for (int i = 0; i < Slots; i++) if (!Opened(i)) return i;
                return -1;
            }
        }

        public PrizeDraw(FeedbackRecord receipt)
        {
            Limit = receipt.kind == FeedbackKind.Choice ? 3 : receipt.kind == FeedbackKind.Echoes ? 4 : 5;
            Initial = Score = Math.Min(100, Math.Max(1, receipt.stardust)) * 100;
            uint state = unchecked(0x934a731du ^ (uint)receipt.runNumber * 747796405u ^
                (uint)receipt.day * 2891336453u ^ (uint)receipt.kind * 277803737u);
            for (int i = 0; i < Slots; i++) deck[i] = (PrizeFace)i;
            for (int i = Slots - 1; i > 0; i--)
            {
                state = unchecked(state * 1664525u + 1013904223u);
                int j = (int)(((ulong)state * (uint)(i + 1)) >> 32);
                PrizeFace tmp = deck[j]; deck[j] = deck[i]; deck[i] = tmp;
            }
            if (receipt.draw == null) receipt.draw = new DrawTicket();
            ticket = receipt.draw;
            int code = ticket.picks;
            bool resume = ticket.continued, bank = ticket.banked;
            ticket.picks = 0; ticket.banked = ticket.continued = false;
            for (int i = 0; i < Limit && code > 0; i++, code >>= 3)
            {
                if (!Pick((code & 7) - 1)) break;
                if (Phase == DrawPhase.Decide && resume) Continue();
            }
            if (bank) Bank();
        }

        public bool Pick(int slot)
        {
            if (Phase != DrawPhase.Select || slot < 0 || slot >= Slots || Opened(slot)) return false;
            var step = new PrizeStep(slot, deck[slot], Score);
            mask |= 1 << slot;
            ticket.picks |= (slot + 1) << (3 * Count);
            history[Count++] = step;
            Score = step.After;
            if (Count == Limit) Bank();
            else if (step.Face == PrizeFace.Stop) Phase = DrawPhase.Decide;
            return true;
        }

        public bool Continue()
        {
            // Exactly one stop face exists. Only the live phase can consume it.
            // The persisted flag is a replay input, possibly already set by another reader.
            if (Phase != DrawPhase.Decide) return false;
            ticket.continued = true; Phase = DrawPhase.Select;
            return true;
        }

        public void Bank() { ticket.banked = true; Phase = DrawPhase.Complete; }

        public void FastFinish()
        {
            // At most one pick and one decision per remaining position.
            for (int i = Count; i < Limit && Phase != DrawPhase.Complete; i++)
            {
                if (Phase == DrawPhase.Decide && !Continue()) break;
                if (!Pick(NextSlot)) break;
            }
            if (Phase != DrawPhase.Complete) Bank();
        }

        public bool Credit(FeedbackRecord receipt, RewardWallet wallet)
        {
            if (Phase != DrawPhase.Complete || receipt.stardust <= 0 || ticket != receipt.draw) return false;
            string key = "shine:" + receipt.runNumber + ":" + receipt.day + ":" + (int)receipt.kind;
            wallet.Repair();
            if (wallet.claimed.Contains(key)) return false;
            wallet.claimed.Add(key);
            wallet.shine = (int)Math.Min(int.MaxValue, (long)Math.Max(0, wallet.shine) + Score);
            wallet.bestShine = Math.Max(wallet.bestShine, Score);
            return true;
        }
    }

    // The same contact grid drives the readout, particle endpoints and sound.
    public readonly struct DrawTiming
    {
        public readonly float Impact, Landing, End;
        public readonly int Hits;
        public readonly PrizeStep Step;
        public DrawTiming(PrizeStep step)
        {
            Step = step;
            Hits = step.Face == PrizeFace.Cascade ? 3 : step.Face == PrizeFace.Stop ? 0 : 1;
            Impact = step.Multiplier || Hits == 3 ? 1.34f : .99f;
            Landing = Impact + .58f;
            End = Hits == 0 ? Impact + .62f : Contact(Hits - 1, Landing) + .52f;
        }
        private static float Contact(int index, float landing) => landing + index * .32f;
        public float Contact(int index) => Contact(index, Landing);
        public int Counter(float time)
        {
            int total = Step.Before;
            for (int i = 0; i < Hits; i++)
            {
                float p = Math.Max(0, Math.Min(1, (time - Contact(i)) / .24f));
                int amount = Hits == 3 ? 150 << i : Step.After - Step.Before;
                total += (int)Math.Round(amount * (1 - (1 - p) * (1 - p)));
            }
            return total;
        }
    }
}
