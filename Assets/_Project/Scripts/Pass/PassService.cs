using System;
using System.Collections.Generic;

namespace Dustline.Pass
{
    public enum PassPhase
    {
        // before the start: a teaser, no SP
        Upcoming,
        Active,
        // after the end: no SP, claiming still works
        Grace,
        // grace is over: everything reached was paid out automatically
        Over
    }

    public enum PassResult
    {
        Ok,
        NotReached,
        AlreadyClaimed,
        NeedsPremium,
        NotEnoughCrystals,
        StorageFull,
        Closed,
        AlreadyPremium,
        SkipLimit,
        Nothing,
        // the premium reward waits for a higher player level
        NeedsLevel
    }

    // Where rewards go and crystals come from. The game passes GameState, tests a plain fake.
    public interface IPassRewards
    {
        int Crystals { get; }
        // level of the player
        int Level { get; }
        bool TrySpendCrystals(int amount);
        // true if every item fits into the storage
        bool CanFit(IEnumerable<PassReward> rewards);
        void Grant(PassReward reward);
    }

    // How premium is bought (spec section 15). Crystals today, a store later, a grant for tests and support.
    public interface IPassPurchase
    {
        string Source { get; }
        string Price { get; }
        bool CanBuy(PassService pass);
        bool Buy(PassService pass);
    }

    public class CrystalPurchase : IPassPurchase
    {
        public string Source => "crystals";
        public string Price => "";
        public bool CanBuy(PassService pass) => pass.Rewards.Crystals >= pass.PremiumPrice;
        public bool Buy(PassService pass) => pass.Rewards.TrySpendCrystals(pass.PremiumPrice);
    }

    public class GrantPurchase : IPassPurchase
    {
        public string Source => "grant";
        public string Price => "free";
        public bool CanBuy(PassService pass) => true;
        public bool Buy(PassService pass) => true;
    }

    // The season pass for one pack and one save (spec P7): SP, daily cap, challenges, claiming, premium, skip, season end.
    public class PassService
    {
        public PassPack Pack { get; }
        public SavedPass Save { get; }
        public LiveClock Clock { get; }
        public IPassRewards Rewards { get; }

        readonly List<SavedPassResult> history;
        readonly Func<string, bool> mapAvailable;
        readonly Action changed;

        // Rewards paid by the automatic settlement after the grace period, for a summary on screen.
        public List<PassReward> LastSettlement { get; } = new List<PassReward>();

        public PassService(PassPack pack, SavedPass save, List<SavedPassResult> history, LiveClock clock, IPassRewards rewards,
            Func<string, bool> mapAvailable = null, Action changed = null)
        {
            Pack = pack;
            Save = save;
            Clock = clock;
            Rewards = rewards;
            this.history = history ?? new List<SavedPassResult>();
            this.mapAvailable = mapAvailable ?? (_ => true);
            this.changed = changed;
            Save.Heal();
            Refresh();
        }

        SeasonPassData P => Pack.season_pass;

        public int PremiumPrice => P.premium.price.crystals;
        public int SkipPrice => P.skip.price_crystals + P.skip.price_step * Save.skipped.Count;
        public int SkipsLeft => Math.Max(0, P.skip.max_per_season - Save.skipped.Count);
        public int DailyCap => (int)Math.Round(P.sp.daily_cap * CatchUpMult);

        public PassPhase Phase
        {
            get
            {
                DateTime now = Clock.NowLocal;
                if (now < Pack.Start)
                    return PassPhase.Upcoming;
                if (now < Pack.End)
                    return PassPhase.Active;
                return now < Pack.GraceEnd ? PassPhase.Grace : PassPhase.Over;
            }
        }

        public int DayIndex => Math.Max(0, (int)Math.Floor((Clock.NowLocal - Pack.Start).TotalDays));
        public int Week => Math.Min(Pack.Weeks, DayIndex / 7 + 1);
        public TimeSpan TimeLeft => (Phase == PassPhase.Grace ? Pack.GraceEnd : Pack.End) - Clock.NowLocal;
        public TimeSpan UntilStart => Pack.Start - Clock.NowLocal;
        public TimeSpan UntilNextDay => LiveClock.DayStart(Clock.DayKey + 1) - Clock.NowLocal;

        // Tiers reached: by SP plus skipped tiers.
        public int Tier => Math.Min(Pack.TierCount, PassMath.TierFor(Pack, Save.sp) + Save.skipped.Count);
        public int Overflow => PassMath.OverflowFor(Pack, Save.sp);
        public int TodaySp => Save.dayKey == Clock.DayKey ? Save.daySp : 0;
        public bool CatchingUp => Phase == PassPhase.Active && PassMath.IsBehind(Pack, Tier, DayIndex);
        float CatchUpMult => CatchingUp ? P.sp.catchup.mult : 1f;

        // SP into the current tier and the size of the tier (for the bar). After the last tier: the overflow step.
        public (int into, int size) TierProgress
        {
            get
            {
                int spTier = PassMath.TierFor(Pack, Save.sp);
                if (spTier >= Pack.TierCount)
                {
                    int every = Math.Max(1, P.overflow.every_sp);
                    if (Overflow >= P.overflow.max)
                        return (every, every);
                    return ((Save.sp - Pack.SpToFinish) % every, every);
                }
                return (Save.sp - PassMath.SpAtTierStart(Pack, spTier + 1), P.tiers[spTier].sp);
            }
        }

        // ----- time -----

        // Season switch, new day and week (draws), settlement after grace. Safe to call often.
        public void Refresh()
        {
            bool dirty = false;
            if (Save.seasonId != Pack.id)
            {
                if (!string.IsNullOrEmpty(Save.seasonId))
                    history.Add(new SavedPassResult { id = Save.seasonId, tier = Save.lastSeenTier, premium = Save.premium });
                Save.Reset(Pack.id, Pack.version);
                dirty = true;
            }
            else if (Save.packVersion != Pack.version)
            {
                // a new version of the running season: tiers, SP and premium stay
                if (Version.TryParse(P.premium.reopens_before, out Version since) && (!Version.TryParse(Save.packVersion, out Version had) || had < since))
                    Save.claimedPremium.Clear();
                Save.packVersion = Pack.version;
                dirty = true;
            }

            dirty |= PayInstant();

            PassPhase phase = Phase;
            if (phase == PassPhase.Active)
                dirty |= DrawTasks();
            else if (phase == PassPhase.Over && !Save.settled)
            {
                Settle();
                dirty = true;
            }

            if (dirty)
                changed?.Invoke();
        }

        // What premium gives at once. Also for passes bought before there was such a thing, on the next load.
        bool PayInstant()
        {
            if (!Save.premium || Save.instantPaid)
                return false;
            // marked before it is paid: paying tells the windows, and they come back here
            Save.instantPaid = true;
            Pay(P.premium.instant, null);
            return true;
        }

        bool DrawTasks()
        {
            bool dirty = false;
            int day = Clock.DayKey;
            int week = Clock.WeekKey;

            if (!Save.tasks.Exists(t => t.scope == "daily" && t.periodKey == day))
            {
                var yesterday = new HashSet<string>();
                foreach (PassTask t in Save.tasks)
                    if (t.scope == "daily" && t.periodKey == day - 1)
                        yesterday.Add(t.id);
                CloseTasks("daily");
                foreach (string diff in new[] { "easy", "medium", "hard" })
                {
                    int n = diff == "easy" ? P.sp.daily_draw.easy : diff == "medium" ? P.sp.daily_draw.medium : P.sp.daily_draw.hard;
                    List<PassChallenge> pool = P.challenges.FindAll(c => c.scope == "daily" && c.diff == diff && NeedsMet(c));
                    foreach (PassChallenge c in PassMath.Draw(pool, n, $"{Pack.id}:d:{day}:{diff}", yesterday))
                        Save.tasks.Add(new PassTask { id = c.id, scope = "daily", periodKey = day });
                }
                dirty = true;
            }

            if (!Save.tasks.Exists(t => t.scope == "weekly" && t.periodKey == week))
            {
                var lastWeek = new HashSet<string>();
                foreach (PassTask t in Save.tasks)
                    if (t.scope == "weekly" && t.periodKey == week - 1)
                        lastWeek.Add(t.id);
                CloseTasks("weekly");
                List<PassChallenge> pool = P.challenges.FindAll(c => c.scope == "weekly" && NeedsMet(c));
                foreach (PassChallenge c in PassMath.Draw(pool, P.sp.weekly_draw, $"{Pack.id}:w:{week}", lastWeek))
                    Save.tasks.Add(new PassTask { id = c.id, scope = "weekly", periodKey = week });
                dirty = true;
            }

            foreach (PassChallenge c in P.challenges)
                if (c.scope == "season" && !Save.tasks.Exists(t => t.id == c.id))
                {
                    Save.tasks.Add(new PassTask { id = c.id, scope = "season", periodKey = 0 });
                    dirty = true;
                }

            return dirty;
        }

        // Old tasks go when new ones are drawn. A finished one that was never claimed is paid first: nothing reached is lost.
        void CloseTasks(string scope)
        {
            foreach (PassTask t in Save.tasks)
                if (t.scope == scope && t.done && !t.claimed)
                    PayTask(t, oldDay: true);
            Save.tasks.RemoveAll(t => t.scope == scope);
        }

        bool NeedsMet(PassChallenge c)
        {
            if (c.needs == null)
                return true;
            foreach (string need in c.needs)
                if (need.StartsWith("map:", StringComparison.Ordinal) && !mapAvailable(need.Substring(4)))
                    return false;
            return true;
        }

        public bool Unlocked(PassChallenge c) => c.scope != "season" || c.weeks == null || c.weeks.Count < 2 || Week >= c.weeks[0];

        // ----- SP -----

        public void OnEvent(ProgressEvent e)
        {
            Refresh();
            if (Phase != PassPhase.Active || string.IsNullOrEmpty(e.Name))
                return;

            bool dirty = false;
            foreach (PassSource s in P.sp.sources)
                if (s.@event == e.Name && e.Count > 0)
                {
                    AddSp(s.sp * e.Count, s.capped);
                    dirty = true;
                }

            if (e.Name == "raid_extract")
                Save.extractStreak++;
            else if (e.Name == "raid_death")
                Save.extractStreak = 0;

            foreach (PassTask t in Save.tasks)
            {
                if (t.done)
                    continue;
                PassChallenge c = Pack.Challenge(t.id);
                if (c == null || !Unlocked(c))
                    continue;
                dirty |= ChallengeCount.Apply(c, t, e, Save.extractStreak);
            }

            if (dirty)
                changed?.Invoke();
        }

        // Adds SP. Capped SP respect the daily cap (with catch-up), the total never passes the last overflow level.
        public int AddSp(int amount, bool capped)
        {
            if (amount <= 0)
                return 0;

            int gain = amount;
            if (capped)
            {
                int day = Clock.DayKey;
                if (Save.dayKey != day)
                {
                    Save.dayKey = day;
                    Save.daySp = 0;
                }
                float mult = CatchUpMult;
                gain = PassMath.CappedGain(amount, Save.daySp, P.sp.daily_cap, mult);
                Save.daySp += gain;
            }

            gain = Math.Max(0, Math.Min(gain, PassMath.MaxSp(Pack) - Save.sp));
            Save.sp += gain;
            return gain;
        }

        // ----- claiming -----

        public bool Reached(int tier) => tier >= 1 && tier <= Tier;
        public bool Claimed(int tier, bool premium) => (premium ? Save.claimedPremium : Save.claimedFree).Contains(tier);
        public bool CanClaimPhase => Phase == PassPhase.Active || Phase == PassPhase.Grace;

        public bool Claimable(int tier, bool premium) =>
            CanClaimPhase && Reached(tier) && !Claimed(tier, premium) && (!premium || (Save.premium && LevelMet(tier)));

        // The level the premium reward of a tier waits for, 0 = none.
        public int PremiumLevel(int tier) => P.tiers[tier - 1].premium_level;
        public bool LevelMet(int tier) => Rewards.Level >= PremiumLevel(tier);

        public PassResult Claim(int tier, bool premium)
        {
            if (!CanClaimPhase)
                return PassResult.Closed;
            if (!Reached(tier))
                return PassResult.NotReached;
            if (Claimed(tier, premium))
                return PassResult.AlreadyClaimed;
            if (premium && !Save.premium)
                return PassResult.NeedsPremium;
            if (premium && !LevelMet(tier))
                return PassResult.NeedsLevel;

            List<PassReward> rewards = premium ? P.tiers[tier - 1].premium : P.tiers[tier - 1].free;
            if (!Rewards.CanFit(rewards))
                return PassResult.StorageFull;

            // marked before it is paid: paying tells the windows, and nothing may claim it a second time from there
            (premium ? Save.claimedPremium : Save.claimedFree).Add(tier);
            Pay(rewards, null);
            changed?.Invoke();
            return PassResult.Ok;
        }

        public int OverflowClaimable => CanClaimPhase ? Math.Max(0, Overflow - Save.overflowClaimed) : 0;

        public PassResult ClaimOverflow()
        {
            if (OverflowClaimable <= 0)
                return PassResult.Nothing;
            if (!Rewards.CanFit(P.overflow.reward))
                return PassResult.StorageFull;

            Save.overflowClaimed++;
            Pay(P.overflow.reward, null);
            changed?.Invoke();
            return PassResult.Ok;
        }

        // Claims everything that can be claimed. Returns how many claims went through.
        public int ClaimAll()
        {
            int n = 0;
            for (int tier = 1; tier <= Tier; tier++)
            {
                if (Claimable(tier, false) && Claim(tier, false) == PassResult.Ok)
                    n++;
                if (Claimable(tier, true) && Claim(tier, true) == PassResult.Ok)
                    n++;
            }
            while (OverflowClaimable > 0 && ClaimOverflow() == PassResult.Ok)
                n++;
            foreach (PassTask t in new List<PassTask>(Save.tasks))
                if (ClaimTask(t.id) == PassResult.Ok)
                    n++;
            return n;
        }

        // Things waiting on the gift button: claimable tiers, overflow levels, finished challenges.
        public int PendingCount
        {
            get
            {
                if (!CanClaimPhase)
                    return 0;
                int n = 0;
                for (int tier = 1; tier <= Tier; tier++)
                    if (Claimable(tier, false) || Claimable(tier, true))
                        n++;
                n += OverflowClaimable;
                return n + TasksPending;
            }
        }

        public int TasksPending
        {
            get
            {
                if (!CanClaimPhase)
                    return 0;
                int n = 0;
                foreach (PassTask t in Save.tasks)
                    if (t.done && !t.claimed)
                        n++;
                return n;
            }
        }

        public PassTask Task(string id) => Save.tasks.Find(t => t.id == id);

        public PassResult ClaimTask(string id)
        {
            PassTask t = Task(id);
            if (t == null || !t.done)
                return PassResult.NotReached;
            if (t.claimed)
                return PassResult.AlreadyClaimed;
            if (!CanClaimPhase)
                return PassResult.Closed;

            PayTask(t, oldDay: false);
            changed?.Invoke();
            return PassResult.Ok;
        }

        void PayTask(PassTask t, bool oldDay)
        {
            t.claimed = true;
            PassChallenge c = Pack.Challenge(t.id);
            if (c == null)
                return;

            if (c.scope != "daily")
            {
                AddSpUnchecked(c.sp);
                return;
            }

            // a daily challenge counts toward the cap of its own day
            if (t.periodKey == Clock.DayKey)
            {
                AddSp(c.sp, true);
                return;
            }

            int done = Save.dayKey == t.periodKey ? Save.daySp : 0;
            int gain = PassMath.CappedGain(c.sp, done, P.sp.daily_cap, 1f);
            if (Save.dayKey == t.periodKey)
                Save.daySp += gain;
            AddSpUnchecked(gain);
        }

        void AddSpUnchecked(int amount) => Save.sp += Math.Max(0, Math.Min(amount, PassMath.MaxSp(Pack) - Save.sp));

        // ----- premium and skip -----

        public bool CanBuyPremium => Phase == PassPhase.Active && !Save.premium;

        // Premium for the season. Retroactive: every premium tier reached so far is paid right away, except gear that still
        // waits for a higher level (claimed later like any other tier).
        public PassResult BuyPremium(IPassPurchase purchase)
        {
            if (Phase != PassPhase.Active)
                return PassResult.Closed;
            if (Save.premium)
                return PassResult.AlreadyPremium;
            if (!purchase.CanBuy(this) || !purchase.Buy(this))
                return PassResult.NotEnoughCrystals;

            Save.premium = true;
            Save.premiumSource = purchase.Source;
            PayInstant();
            if (P.premium.retroactive)
                for (int tier = 1; tier <= Tier; tier++)
                    if (!Claimed(tier, true) && LevelMet(tier))
                    {
                        Pay(P.tiers[tier - 1].premium, null);
                        Save.claimedPremium.Add(tier);
                    }
            changed?.Invoke();
            return PassResult.Ok;
        }

        // Premium crystals of the tiers already reached: what a buyer gets back at once.
        public int RetroactiveCrystals
        {
            get
            {
                int n = 0;
                for (int tier = 1; tier <= Tier; tier++)
                    if (!Claimed(tier, true) && LevelMet(tier))
                        foreach (PassReward r in P.tiers[tier - 1].premium)
                            if (r.kind == "CRYSTALS")
                                n += r.count;
                return n;
            }
        }

        public PassResult CheckSkip()
        {
            if (Phase != PassPhase.Active)
                return PassResult.Closed;
            if (SkipsLeft <= 0 || Tier >= P.skip.max_tier)
                return PassResult.SkipLimit;
            if (Rewards.Crystals < SkipPrice)
                return PassResult.NotEnoughCrystals;
            return PassResult.Ok;
        }

        // Buys the next tier (not the SP). Its rewards are paid right away, gear only with the level for it. Few per season and
        // each dearer than the last one: help for the end of a season, no way around it.
        public PassResult Skip()
        {
            PassResult check = CheckSkip();
            if (check != PassResult.Ok)
                return check;
            if (!Rewards.TrySpendCrystals(SkipPrice))
                return PassResult.NotEnoughCrystals;

            int tier = Tier + 1;
            Save.skipped.Add(tier);
            foreach (bool premium in new[] { false, true })
                if (Claimable(tier, premium))
                {
                    Pay(premium ? P.tiers[tier - 1].premium : P.tiers[tier - 1].free, null);
                    (premium ? Save.claimedPremium : Save.claimedFree).Add(tier);
                }
            changed?.Invoke();
            return PassResult.Ok;
        }

        // ----- season end -----

        // After the grace period: everything reached and not claimed is paid once, whatever the level (spec section 10).
        void Settle()
        {
            LastSettlement.Clear();
            foreach (PassTask t in Save.tasks)
                if (t.done && !t.claimed)
                {
                    t.claimed = true;
                    PassChallenge c = Pack.Challenge(t.id);
                    if (c != null)
                        AddSpUnchecked(c.sp);
                }

            for (int tier = 1; tier <= Tier; tier++)
            {
                if (!Claimed(tier, false))
                {
                    Pay(P.tiers[tier - 1].free, LastSettlement);
                    Save.claimedFree.Add(tier);
                }
                if (Save.premium && !Claimed(tier, true))
                {
                    Pay(P.tiers[tier - 1].premium, LastSettlement);
                    Save.claimedPremium.Add(tier);
                }
            }
            while (Save.overflowClaimed < Overflow)
            {
                Pay(P.overflow.reward, LastSettlement);
                Save.overflowClaimed++;
            }

            Save.settled = true;
            Save.lastSeenTier = Tier;
            history.Add(new SavedPassResult { id = Pack.id, tier = Tier, premium = Save.premium });
        }

        void Pay(List<PassReward> rewards, List<PassReward> log)
        {
            foreach (PassReward r in rewards)
            {
                Rewards.Grant(r);
                log?.Add(r);
            }
        }

        public static string Describe(PassResult result)
        {
            switch (result)
            {
                case PassResult.NotReached: return "Not reached yet";
                case PassResult.AlreadyClaimed: return "Already claimed";
                case PassResult.NeedsPremium: return "Unlock Premium for this reward";
                case PassResult.NotEnoughCrystals: return "Not enough crystals";
                case PassResult.StorageFull: return "Your storage is full";
                case PassResult.Closed: return "The season is closed";
                case PassResult.AlreadyPremium: return "Premium is already unlocked";
                case PassResult.NeedsLevel: return "Your level is too low for this reward";
                case PassResult.SkipLimit: return "No more skips this season";
                default: return string.Empty;
            }
        }
    }
}
