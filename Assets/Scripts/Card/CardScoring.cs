using System;
using System.Collections.Generic;
using UnityEngine;

public static class CardScoringEngine
{
    // =========================================================
    // Public API
    // =========================================================

    // Context contains all card locations and player resources needed to score.
    public static int ScoreCard(CardDefinition card, ScoreContext context, bool includeCoreValue = true)
    {
        if (card == null) return 0;

        int total = includeCoreValue ? card.coreValue : 0;

        if (card.synergies == null || card.synergies.Count == 0)
            return total;

        // Collect ignore negative targets for this card
        var ignoreTargets = CollectIgnoreNegativeTargets(card, context);

        foreach (var entry in card.synergies)
        {
            if (entry == null) continue;

            int delta = ScoreEntry(card, entry, context);

            // Apply ignore negative rule
            if (delta < 0 && ignoreTargets.Count > 0)
            {
                if (EntryIsCausedByIgnoredTargets(entry, ignoreTargets))
                    delta = 0;
            }

            total += delta;
        }

        return total;
    }

    // Score all cards for a player, assuming context lists only that player cards
    public static int ScoreAllCards(IEnumerable<CardDefinition> cards, ScoreContext context, bool includeCoreValue = true)
    {
        if (cards == null) return 0;

        int total = 0;
        foreach (var c in cards)
            total += ScoreCard(c, context, includeCoreValue);

        return total;
    }

    // =========================================================
    // Context
    // =========================================================

    [Serializable]
    public class ScoreContext
    {
        // Cards the player owns in each zone
        public List<CardDefinition> hand = new();
        public List<CardDefinition> banished = new();
        public List<CardDefinition> mars = new();
        public List<CardDefinition> luna = new();
        public List<CardDefinition> jupiter = new();
        public List<CardDefinition> institute = new();

        // Player resources for comparisons
        // Index 0 is current player by default unless you set currentPlayerIndex.
        public int currentPlayerIndex = 0;

        public List<PlayerState> players = new();

        // Distinct color count set
        // Default includes hand and all four locations, excludes banished
        public bool distinctIncludesHand = true;
        public bool distinctIncludesBanished = false;
        public bool distinctIncludesLocations = true;

        public List<CardDefinition> GetCardsInZone(SynergyZone zone)
        {
            switch (zone)
            {
                case SynergyZone.Hand:
                    return hand;
                case SynergyZone.Banished:
                    return banished;
                case SynergyZone.Mars:
                    return mars;
                case SynergyZone.Luna:
                    return luna;
                case SynergyZone.Jupiter:
                    return jupiter;
                case SynergyZone.Institute:
                    return institute;
                case SynergyZone.AnyLocation:
                    return GetAllLocations();
                default:
                    return GetAllLocations();
            }
        }

        public List<CardDefinition> GetAllLocations()
        {
            var list = new List<CardDefinition>(mars.Count + luna.Count + jupiter.Count + institute.Count);
            list.AddRange(mars);
            list.AddRange(luna);
            list.AddRange(jupiter);
            list.AddRange(institute);
            return list;
        }

        public List<CardDefinition> GetDistinctColorPool()
        {
            var list = new List<CardDefinition>();

            if (distinctIncludesLocations)
                list.AddRange(GetAllLocations());

            if (distinctIncludesHand)
                list.AddRange(hand);

            if (distinctIncludesBanished)
                list.AddRange(banished);

            return list;
        }

        public PlayerState CurrentPlayer()
        {
            if (players == null || players.Count == 0)
                return new PlayerState();

            int i = Mathf.Clamp(currentPlayerIndex, 0, players.Count - 1);
            return players[i];
        }
    }

    [Serializable]
    public class PlayerState
    {
        public int fleetTrack;
        public int instituteInfluence;
        public int helium;
        public bool hasSovereignToken;
    }

    // =========================================================
    // Entry scoring dispatcher
    // =========================================================

    private static int ScoreEntry(CardDefinition ownerCard, CardDefinition.SynergyEntry entry, ScoreContext context)
    {
        switch (entry.conditionKind)
        {
            case SynergyConditionKind.CardTargets:
                return ScoreCardTargets(entry, context);

            case SynergyConditionKind.AnyGroup:
                return ScoreAnyGroup(entry, context);

            case SynergyConditionKind.DistinctColors:
                return ScoreDistinctColors(entry, context);

            case SynergyConditionKind.PlayerResource:
                return ScorePlayerResource(entry, context);

            case SynergyConditionKind.UnlessWithTargets:
                return ScoreUnless(entry, context);

            case SynergyConditionKind.IgnoreNegativeFromTargets:
                // This entry does not add points by itself in this implementation
                return 0;

            default:
                return 0;
        }
    }

    // =========================================================
    // CardTargets
    // =========================================================

    private static int ScoreCardTargets(CardDefinition.SynergyEntry entry, ScoreContext context)
    {
        var zoneCards = context.GetCardsInZone(entry.zone);

        if (entry.targets == null || entry.targets.Count == 0)
            return 0;

        if (entry.scoreMode == SynergyScoreMode.FlatIfSatisfied)
        {
            bool satisfied = IsCardTargetsSatisfiedFlat(entry, zoneCards);
            return satisfied ? entry.flatPoints : 0;
        }
        else
        {
            int matches = CountMatchesPerTarget(entry.targets, zoneCards);
            int points = entry.pointsPerMatch * matches;
            points = ApplyMax(points, entry.maxPoints);
            return points;
        }
    }

    private static bool IsCardTargetsSatisfiedFlat(CardDefinition.SynergyEntry entry, List<CardDefinition> zoneCards)
    {
        if (entry.matchMode == SynergyMatchMode.Any)
        {
            // satisfied if any target is present
            foreach (var t in entry.targets)
            {
                if (t == null) continue;
                if (AnyCardMatchesTarget(zoneCards, t))
                    return true;
            }
            return false;
        }

        // ExactlyOneType
        int presentTypes = 0;

        foreach (var t in entry.targets)
        {
            if (t == null) continue;
            if (AnyCardMatchesTarget(zoneCards, t))
                presentTypes++;
        }

        return presentTypes == 1;
    }

    // =========================================================
    // AnyGroup
    // =========================================================

    private static int ScoreAnyGroup(CardDefinition.SynergyEntry entry, ScoreContext context)
    {
        var zoneCards = context.GetCardsInZone(entry.zone);

        if (entry.anyGroups == null || entry.anyGroups.Count == 0)
            return 0;

        if (entry.scoreMode == SynergyScoreMode.FlatIfSatisfied)
        {
            bool satisfied = false;

            foreach (var g in entry.anyGroups)
            {
                if (g == null) continue;

                if (IsGroupSatisfied(g, zoneCards))
                {
                    satisfied = true;
                    break;
                }
            }

            return satisfied ? entry.flatPoints : 0;
        }
        else
        {
            // Per match for AnyGroup is treated as matching any target listed in any group
            var targets = new List<CardDefinition.SynergyTarget>();

            foreach (var g in entry.anyGroups)
            {
                if (g?.targets == null) continue;
                targets.AddRange(g.targets);
            }

            if (targets.Count == 0)
                return 0;

            int matches = CountMatchesPerTarget(targets, zoneCards);
            int points = entry.pointsPerMatch * matches;
            points = ApplyMax(points, entry.maxPoints);
            return points;
        }
    }

    private static bool IsGroupSatisfied(CardDefinition.SynergyTargetGroup g, List<CardDefinition> zoneCards)
    {
        if (g.targets == null || g.targets.Count == 0)
            return false;

        int count = CountMatchesPerTarget(g.targets, zoneCards);

        if (g.requireAbsence)
            return count == 0;

        int required = Mathf.Max(1, g.requiredCount);
        return count >= required;
    }

    // =========================================================
    // Distinct colors
    // =========================================================

    private static int ScoreDistinctColors(CardDefinition.SynergyEntry entry, ScoreContext context)
    {
        int pts = entry.distinctColorPoints;
        if (pts == 0) return 0;

        var pool = context.GetDistinctColorPool();
        if (pool == null || pool.Count == 0) return 0;

        var set = new HashSet<CardColor>();
        foreach (var c in pool)
        {
            if (c == null) continue;
            set.Add(c.color);
        }

        int total = set.Count * pts;
        total = ApplyMax(total, entry.distinctColorMaxPoints);
        return total;
    }

    // =========================================================
    // Player resources
    // =========================================================

    private static int ScorePlayerResource(CardDefinition.SynergyEntry entry, ScoreContext context)
    {
        var me = context.CurrentPlayer();

        if (entry.playerResourceType == PlayerResourceType.SovereignToken)
        {
            bool hasToken = me.hasSovereignToken;
            bool satisfied =
                (entry.sovereignCheck == SovereignCheckKind.HasToken && hasToken) ||
                (entry.sovereignCheck == SovereignCheckKind.DoesNotHaveToken && !hasToken);

            return satisfied ? entry.flatPoints : 0;
        }

        int myValue = GetResourceValue(entry.playerResourceType, me);

        if (entry.resourceCheck == PlayerResourceCheckKind.PerUnit)
        {
            if (!IsInRangeIfSpecified(myValue, entry.resourceMin, entry.resourceMax))
                return 0;

            int total = myValue * entry.resourcePointsPerUnit;
            total = ApplyMax(total, entry.resourceMaxPoints);
            return total;
        }

        // Flat comparisons require opponents
        if (context.players == null || context.players.Count <= 1)
            return entry.flatPoints; // no opponents, treat as satisfied

        bool ok = CheckComparison(entry, context, myValue);
        return ok ? entry.flatPoints : 0;
    }

    private static int GetResourceValue(PlayerResourceType type, PlayerState s)
    {
        switch (type)
        {
            case PlayerResourceType.FleetTrack:
                return Mathf.Clamp(s.fleetTrack, 0, 10);

            case PlayerResourceType.Institute:
                return Mathf.Clamp(s.instituteInfluence, 0, 10);

            case PlayerResourceType.Helium:
                return Mathf.Max(0, s.helium);

            default:
                return 0;
        }
    }

    private static bool CheckComparison(CardDefinition.SynergyEntry entry, ScoreContext context, int myValue)
    {
        int best = int.MinValue;
        int worst = int.MaxValue;

        foreach (var p in context.players)
        {
            if (p == null) continue;
            int v = GetResourceValue(entry.playerResourceType, p);
            best = Mathf.Max(best, v);
            worst = Mathf.Min(worst, v);
        }

        switch (entry.resourceCheck)
        {
            case PlayerResourceCheckKind.MostOrTied:
                return myValue == best;

            case PlayerResourceCheckKind.LeastOrTied:
                return myValue == worst;

            case PlayerResourceCheckKind.OpponentAhead:
                // true if any opponent has more
                for (int i = 0; i < context.players.Count; i++)
                {
                    if (i == context.currentPlayerIndex) continue;
                    int v = GetResourceValue(entry.playerResourceType, context.players[i]);
                    if (v > myValue) return true;
                }
                return false;

            case PlayerResourceCheckKind.EqualToAnyOpponent:
                for (int i = 0; i < context.players.Count; i++)
                {
                    if (i == context.currentPlayerIndex) continue;
                    int v = GetResourceValue(entry.playerResourceType, context.players[i]);
                    if (v == myValue) return true;
                }
                return false;

            case PlayerResourceCheckKind.PositionRange:
                return IsInRangeIfSpecified(myValue, entry.resourceMin, entry.resourceMax);

            default:
                return false;
        }
    }

    // =========================================================
    // Unless
    // =========================================================

    private static int ScoreUnless(CardDefinition.SynergyEntry entry, ScoreContext context)
    {
        // Apply flatPoints unless condition is satisfied
        if (entry.flatPoints == 0) return 0;

        bool satisfied = false;

        if (entry.unlessHasSovereignToken)
        {
            var me = context.CurrentPlayer();
            if (me.hasSovereignToken)
                satisfied = true;
        }

        if (!satisfied)
        {
            if (entry.targets != null && entry.targets.Count > 0)
            {
                // For unless, check across hand and all locations and banished to be safe
                var pool = new List<CardDefinition>();
                pool.AddRange(context.hand);
                pool.AddRange(context.GetAllLocations());
                pool.AddRange(context.banished);

                foreach (var t in entry.targets)
                {
                    if (t == null) continue;
                    if (AnyCardMatchesTarget(pool, t))
                    {
                        satisfied = true;
                        break;
                    }
                }
            }
        }

        // Unless satisfied means no penalty or no bonus
        return satisfied ? 0 : entry.flatPoints;
    }

    // =========================================================
    // Ignore negative from targets
    // =========================================================

    private static HashSet<TargetKey> CollectIgnoreNegativeTargets(CardDefinition card, ScoreContext context)
    {
        var set = new HashSet<TargetKey>();

        if (card.synergies == null) return set;

        foreach (var entry in card.synergies)
        {
            if (entry == null) continue;
            if (entry.conditionKind != SynergyConditionKind.IgnoreNegativeFromTargets) continue;
            if (entry.targets == null) continue;

            foreach (var t in entry.targets)
            {
                if (t == null) continue;
                set.Add(TargetKey.From(t));
            }
        }

        return set;
    }

    private static bool EntryIsCausedByIgnoredTargets(CardDefinition.SynergyEntry entry, HashSet<TargetKey> ignored)
    {
        // Only entries that have targets can be considered "caused" by a target
        if (entry.targets == null || entry.targets.Count == 0)
            return false;

        foreach (var t in entry.targets)
        {
            if (t == null) continue;
            if (ignored.Contains(TargetKey.From(t)))
                return true;
        }

        return false;
    }

    private readonly struct TargetKey : IEquatable<TargetKey>
    {
        private readonly CardReferenceMode mode;
        private readonly CardColor color;
        private readonly string cardId;
        private readonly bool excludeSpecific;
        private readonly string excludedCardId;

        private TargetKey(
            CardReferenceMode mode,
            CardColor color,
            string cardId,
            bool excludeSpecific,
            string excludedCardId)
        {
            this.mode = mode;
            this.color = color;
            this.cardId = cardId ?? "";
            this.excludeSpecific = excludeSpecific;
            this.excludedCardId = excludedCardId ?? "";
        }

        public static TargetKey From(CardDefinition.SynergyTarget t)
        {
            string id = t.specificCard != null ? t.specificCard.internalId : "";
            string ex = t.excludedCard != null ? t.excludedCard.internalId : "";
            return new TargetKey(t.referenceMode, t.targetColor, id, t.excludeSpecificCard, ex);
        }

        public bool Equals(TargetKey other)
        {
            return mode == other.mode &&
                   color == other.color &&
                   cardId == other.cardId &&
                   excludeSpecific == other.excludeSpecific &&
                   excludedCardId == other.excludedCardId;
        }

        public override bool Equals(object obj)
        {
            return obj is TargetKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + (int)mode;
                h = h * 31 + (int)color;
                h = h * 31 + cardId.GetHashCode();
                h = h * 31 + excludeSpecific.GetHashCode();
                h = h * 31 + excludedCardId.GetHashCode();
                return h;
            }
        }
    }

    // =========================================================
    // Matching helpers
    // =========================================================

    private static bool AnyCardMatchesTarget(List<CardDefinition> cards, CardDefinition.SynergyTarget t)
    {
        if (cards == null || t == null) return false;

        foreach (var c in cards)
        {
            if (c == null) continue;
            if (CardMatchesTarget(c, t))
                return true;
        }

        return false;
    }

    private static int CountMatchesPerTarget(List<CardDefinition.SynergyTarget> targets, List<CardDefinition> cards)
    {
        if (targets == null || cards == null) return 0;

        int total = 0;

        foreach (var t in targets)
        {
            if (t == null) continue;

            foreach (var c in cards)
            {
                if (c == null) continue;
                if (CardMatchesTarget(c, t))
                    total++;
            }
        }

        return total;
    }

    private static bool CardMatchesTarget(CardDefinition c, CardDefinition.SynergyTarget t)
    {
        if (c == null || t == null) return false;

        if (t.referenceMode == CardReferenceMode.Color)
        {
            if (c.color != t.targetColor)
                return false;

            if (t.excludeSpecificCard && t.excludedCard != null)
            {
                if (c == t.excludedCard)
                    return false;
            }

            return true;
        }

        if (t.referenceMode == CardReferenceMode.SpecificCard)
        {
            return t.specificCard != null && c == t.specificCard;
        }

        return false;
    }

    private static int ApplyMax(int totalPoints, int maxPoints)
    {
        if (maxPoints <= 0) return totalPoints;

        int abs = Mathf.Abs(totalPoints);
        int cappedAbs = Mathf.Min(abs, maxPoints);
        return totalPoints < 0 ? -cappedAbs : cappedAbs;
    }

    private static bool IsInRangeIfSpecified(int value, int min, int max)
    {
        // No range specified if both are zero
        if (min == 0 && max == 0) return true;

        if (max < min)
        {
            int t = min;
            min = max;
            max = t;
        }

        return value >= min && value <= max;
    }
}
