using System;
using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;

#if UNITY_EDITOR
using UnityEditor;
#endif

public enum CardColor
{
    Blue,
    Brown,
    Copper,
    Gold,
    Gray,
    Green,
    Obsidian,
    Orange,
    Pink,
    Red,
    Silver,
    Violet,
    White,
    Yellow
}

public enum CardReferenceMode
{
    None,
    Color,
    SpecificCard
}

public enum SynergyZone
{
    AnyLocation,   // all locations
    Hand,       // cards in your hand
    Banished,   // cards in banished
    Mars,
    Luna,
    Jupiter,
    Institute
}

public enum SynergyMatchMode
{
    Any,
    ExactlyOneType
}

public enum SynergyScoreMode
{
    FlatIfSatisfied,
    PerMatch
}

public enum SynergyConditionKind
{
    CardTargets,
    UnlessWithTargets,
    PlayerResource,
    IgnoreNegativeFromTargets,
    AnyGroup,
    DistinctColors
}

public enum PlayerResourceType
{
    FleetTrack,
    Institute,
    Helium,
    SovereignToken
}

public enum PlayerResourceCheckKind
{
    MostOrTied,
    LeastOrTied,
    OpponentAhead,
    PositionRange,
    EqualToAnyOpponent,
    PerUnit
}

public enum SovereignCheckKind
{
    HasToken,
    DoesNotHaveToken
}

[CreateAssetMenu(
    fileName = "CardDefinition",
    menuName = "Red Rising/Card"
)]
public class CardDefinition : ScriptableObject
{
    [Title("Identity")]
    [LabelText("Name")]
    [TextArea(2, 4)]
    public string cardName;

    [LabelText("Color")]
    public CardColor color;

    [LabelText("Artwork"), AssetsOnly]
    public Sprite frontArtwork;
    public Sprite backArtwork;

    [Title("Core value")]
    [LabelText("End game core points")]
    public int coreValue;

    [Title("Synergies (wants and dislikes)")]
    [ListViewSettings(ShowFoldoutHeader = false)]
    [LabelText("All synergies")]
    public List<SynergyEntry> synergies = new();

    // ======================================================================
    // SYNERGY ENTRY
    // ======================================================================
    [Serializable]
    public class SynergyEntry
    {

        private string ZoneSuffix()
        {
            return zone switch
            {
                SynergyZone.AnyLocation => " on all locations",
                SynergyZone.Hand => " in your hand",
                SynergyZone.Banished => " in banished",
                SynergyZone.Mars => " on Mars",
                SynergyZone.Luna => " on Luna",
                SynergyZone.Jupiter => " on Jupiter",
                SynergyZone.Institute => " on the Institute",
                _ => ""
            };
        }

        private static string FormatListAmp(List<string> items)
        {
            if (items == null || items.Count == 0)
                return "(none)";
            if (items.Count == 1)
                return items[0];
            if (items.Count == 2)
                return $"{items[0]} & {items[1]}";

            string s = "";
            for (int i = 0; i < items.Count; i++)
            {
                if (i == items.Count - 1) s += "& " + items[i];
                else s += items[i] + ", ";
            }
            return s;
        }

        [ReadOnly]
        [LabelText("Summary")]
        [TextArea(3, 6)]
        public string summary;

        [LabelText("Condition")]
        public SynergyConditionKind conditionKind = SynergyConditionKind.CardTargets;

        // -------------------- CARD TARGET AND ANY GROUP TYPE --------------------
        [HorizontalGroup("Row1")]
        [ShowIf(nameof(IsCardTargetsOrAnyGroup))]
        [LabelText("Zone")]
        public SynergyZone zone = SynergyZone.AnyLocation;

        [HorizontalGroup("Row1")]
        [ShowIf(nameof(IsCardTargetsOrAnyGroup))]
        [LabelText("Match")]
        public SynergyMatchMode matchMode = SynergyMatchMode.Any;

        [HorizontalGroup("Row1")]
        [ShowIf(nameof(IsCardTargetsOrAnyGroup))]
        [LabelText("Score Mode")]
        public SynergyScoreMode scoreMode = SynergyScoreMode.FlatIfSatisfied;

        [ShowIf(nameof(ShowFlatPoints))]
        [HorizontalGroup("Row2")]
        [LabelText("Flat Pts")]
        public int flatPoints;

        [ShowIf(nameof(ShowPerMatchFields))]
        [HorizontalGroup("Row2")]
        [LabelText("Pts/Match")]
        public int pointsPerMatch;

        [ShowIf(nameof(ShowPerMatchFields))]
        [HorizontalGroup("Row2")]
        [LabelText("Max (0=None)")]
        public int maxPoints;

        // Simple target list for normal card target, unless, ignore negative
        [ShowIf(nameof(UsesTargets))]
        [ListViewSettings(ShowFoldoutHeader = false)]
        [LabelText("Targets")]
        public List<SynergyTarget> targets = new();

        // Additional flag for UnlessWithTargets: Sovereign token satisfies the “unless”
        [ShowIf(nameof(IsUnless))]
        [LabelText("Ignore penalty if you have the Sovereign token")]
        public bool unlessHasSovereignToken;

        // Groups for AnyGroup condition (logical OR between groups)
        [ShowIf(nameof(IsAnyGroup))]
        [ListViewSettings(ShowFoldoutHeader = false)]
        [LabelText("Groups (OR)")]
        public List<SynergyTargetGroup> anyGroups = new();

        // -------------------- DISTINCT COLORS TYPE --------------------
        [ShowIf(nameof(IsDistinctColors))]
        [LabelText("Pts per distinct color")]
        public int distinctColorPoints;

        [ShowIf(nameof(IsDistinctColors))]
        [LabelText("Max total (0=None)")]
        public int distinctColorMaxPoints;

        // -------------------- PLAYER RESOURCE TYPE --------------------
        [ShowIf(nameof(IsPlayerResource))]
        [HorizontalGroup("PR1")]
        [LabelText("Resource")]
        public PlayerResourceType playerResourceType;

        // Check for non token resources
        [ShowIf(nameof(ShowNonTokenCheck))]
        [HorizontalGroup("PR1")]
        [LabelText("Check")]
        public PlayerResourceCheckKind resourceCheck;

        // Check for Sovereign token
        [ShowIf(nameof(ShowTokenCheck))]
        [HorizontalGroup("PR1")]
        [LabelText("Token Check")]
        public SovereignCheckKind sovereignCheck;

        // Per unit fields for PerUnit checks
        [ShowIf(nameof(ShowPerUnitFields))]
        [HorizontalGroup("PR2")]
        [LabelText("Pts/unit")]
        public int resourcePointsPerUnit;

        [ShowIf(nameof(ShowPerUnitFields))]
        [HorizontalGroup("PR2")]
        [LabelText("Max total (0=None)")]
        public int resourceMaxPoints;

        // Range (used for PositionRange and when PerUnit is range limited)
        [ShowIf(nameof(ShowResourceRangeFields))]
        [HorizontalGroup("PR3")]
        [LabelText("Min")]
        [Min(0)]
        public int resourceMin;

        [ShowIf(nameof(ShowResourceRangeFields))]
        [HorizontalGroup("PR3")]
        [LabelText("Max")]
        [Min(0)]
        public int resourceMax;

        // ==============================================================

        private bool IsCardTargets =>
            conditionKind == SynergyConditionKind.CardTargets;

        private bool IsAnyGroup =>
            conditionKind == SynergyConditionKind.AnyGroup;

        private bool IsCardTargetsOrAnyGroup =>
            IsCardTargets || IsAnyGroup;

        private bool IsDistinctColors =>
            conditionKind == SynergyConditionKind.DistinctColors;

        private bool IsUnless =>
            conditionKind == SynergyConditionKind.UnlessWithTargets;

        private bool IsIgnoreNegative =>
            conditionKind == SynergyConditionKind.IgnoreNegativeFromTargets;

        private bool IsPlayerResource =>
            conditionKind == SynergyConditionKind.PlayerResource;

        private bool IsToken =>
            IsPlayerResource && playerResourceType == PlayerResourceType.SovereignToken;

        private bool ShowTokenCheck =>
            IsToken;

        private bool ShowNonTokenCheck =>
            IsPlayerResource && !IsToken;

        private bool ShowPerUnitFields =>
            IsPlayerResource &&
            !IsToken &&
            resourceCheck == PlayerResourceCheckKind.PerUnit;

        private bool ShowResourceRangeFields =>
            IsPlayerResource &&
            !IsToken &&
            (resourceCheck == PlayerResourceCheckKind.PositionRange ||
             resourceCheck == PlayerResourceCheckKind.PerUnit);

        private bool UsesTargets =>
            conditionKind == SynergyConditionKind.CardTargets ||
            conditionKind == SynergyConditionKind.UnlessWithTargets ||
            conditionKind == SynergyConditionKind.IgnoreNegativeFromTargets;

        private bool ShowFlatPoints =>
            IsUnless ||
            (IsPlayerResource && (IsToken || resourceCheck != PlayerResourceCheckKind.PerUnit)) ||
            (IsCardTargetsOrAnyGroup && scoreMode == SynergyScoreMode.FlatIfSatisfied);

        private bool ShowPerMatchFields =>
            IsCardTargetsOrAnyGroup && scoreMode == SynergyScoreMode.PerMatch;

        // ==============================================================

        public void UpdateSummary()
        {
            // Token clamp
            if (IsToken)
            {
                if (sovereignCheck != SovereignCheckKind.HasToken &&
                    sovereignCheck != SovereignCheckKind.DoesNotHaveToken)
                {
                    sovereignCheck = SovereignCheckKind.HasToken;
                }
            }
            else
            {
                // Range clamp for non token resource use
                if (ShowResourceRangeFields)
                {
                    if (playerResourceType == PlayerResourceType.FleetTrack ||
                        playerResourceType == PlayerResourceType.Institute)
                    {
                        resourceMin = Mathf.Clamp(resourceMin, 0, 10);
                        resourceMax = Mathf.Clamp(resourceMax, 0, 10);
                    }
                    else
                    {
                        resourceMin = Mathf.Max(0, resourceMin);
                        resourceMax = Mathf.Max(0, resourceMax);
                    }

                    if (resourceMax < resourceMin)
                    {
                        int t = resourceMin;
                        resourceMin = resourceMax;
                        resourceMax = t;
                    }
                }
            }

            summary = BuildSummary();
        }

        private string BuildSummary()
        {
            if (IsPlayerResource)
                return BuildPlayerResourceSummary();

            if (IsDistinctColors)
                return BuildDistinctColorsSummary();

            if (IsUnless)
                return BuildUnlessSummary();

            if (IsIgnoreNegative)
                return BuildIgnoreNegativeSummary();

            if (IsAnyGroup)
                return BuildAnyGroupSummary();

            return BuildCardTargetsSummary();
        }

        // ----------------------- CARD TARGET SUMMARY -----------------------
        private string BuildCardTargetsSummary()
        {
            if (!UsesTargets || targets == null || targets.Count == 0)
                return "(No targets)";

            var names = new List<string>();
            bool allColors = true;

            foreach (var t in targets)
            {
                if (t == null) continue;

                if (t.referenceMode == CardReferenceMode.Color)
                {
                    names.Add(t.targetColor.ToString());
                }
                else
                {
                    names.Add(t.specificCard ? t.specificCard.cardName : "(Missing)");
                    allColors = false;
                }
            }

            if (names.Count == 0)
                return "(No valid targets)";

            string targetList = FormatListAmp(names);
            string zoneSuffix = ZoneSuffix();

            if (ShowFlatPoints)
            {
                if (flatPoints == 0) return "No points.";

                string sign = flatPoints < 0 ? "-" : "+";
                string amount = $"{sign}{Mathf.Abs(flatPoints)}";

                if (matchMode == SynergyMatchMode.ExactlyOneType && names.Count > 1)
                    return $"{amount} if with exactly one of {targetList}{zoneSuffix}.";

                bool single = names.Count == 1;
                string article = single && allColors ? "a " : "";
                return $"{amount} if with {article}{targetList}{zoneSuffix}.";
            }
            else
            {
                if (pointsPerMatch == 0) return "No points.";

                string sign = pointsPerMatch < 0 ? "-" : "+";
                string amount = $"{sign}{Mathf.Abs(pointsPerMatch)}";
                string cap = maxPoints > 0 ? $" (max {maxPoints})" : "";
                string noun = allColors ? "card" : "";

                return $"{amount} for each {targetList} {noun}{zoneSuffix}{cap}.";
            }
        }


        // ----------------------- ANY GROUP SUMMARY (OR logic) -----------------------
        private string BuildAnyGroupSummary()
        {
            if (anyGroups == null || anyGroups.Count == 0)
                return "(No groups)";

            // Flat case
            if (scoreMode == SynergyScoreMode.FlatIfSatisfied)
            {
                if (flatPoints == 0) return "No points.";

                string sign = flatPoints < 0 ? "-" : "+";
                string amount = $"{sign}{Mathf.Abs(flatPoints)}";
                string zoneSuffix = ZoneSuffix();

                var condParts = new List<string>();

                foreach (var group in anyGroups)
                {
                    if (group == null || group.targets == null || group.targets.Count == 0)
                        continue;

                    var names = new List<string>();
                    bool allColors = true;

                    foreach (var t in group.targets)
                    {
                        if (t == null) continue;

                        if (t.referenceMode == CardReferenceMode.Color)
                        {
                            names.Add(t.targetColor.ToString());
                        }
                        else
                        {
                            names.Add(t.specificCard ? t.specificCard.cardName : "(Missing)");
                            allColors = false;
                        }
                    }

                    if (names.Count == 0)
                        continue;

                    string baseNames = FormatList(names);

                    string phrase;
                    if (group.requireAbsence)
                    {
                        // We only really need the requiredCount == 1 case for
                        // things like “without a Blue”
                        phrase = $"without {baseNames}";
                    }
                    else if (group.requiredCount <= 1)
                    {
                        phrase = $"with {baseNames}";
                    }
                    else
                    {
                        if (names.Count == 1 && allColors)
                        {
                            phrase = $"with {group.requiredCount} {baseNames}s";
                        }
                        else
                        {
                            phrase = $"with {group.requiredCount} {baseNames}";
                        }
                    }

                    condParts.Add(phrase);
                }

                if (condParts.Count == 0)
                    return "(No valid groups)";

                string conditionText = FormatPhraseList(condParts);
                return $"{amount} if {conditionText}{zoneSuffix}.";
            }
            else
            {
                // Per match summary for AnyGroup
                if (pointsPerMatch == 0) return "No points.";

                string sign = pointsPerMatch < 0 ? "-" : "+";
                string amount = $"{sign}{Mathf.Abs(pointsPerMatch)}";
                string cap = maxPoints > 0 ? $" (max {maxPoints})" : "";

                var allNames = new List<string>();
                bool allColors = true;

                foreach (var group in anyGroups)
                {
                    if (group == null || group.targets == null) continue;

                    foreach (var t in group.targets)
                    {
                        if (t == null) continue;

                        if (t.referenceMode == CardReferenceMode.Color)
                            allNames.Add(t.targetColor.ToString());
                        else
                        {
                            allNames.Add(t.specificCard ? t.specificCard.cardName : "(Missing)");
                            allColors = false;
                        }
                    }
                }

                if (allNames.Count == 0)
                    return "(No targets)";

                string targetText = FormatList(allNames);
                string where = zone == SynergyZone.Banished ? " banished " : " ";
                string noun = allColors ? "card" : "";
                return $"{amount} for each{where}{targetText} {noun}{cap}.";
            }
        }

        // ----------------------- DISTINCT COLORS SUMMARY -----------------------
        private string BuildDistinctColorsSummary()
        {
            int abs = Mathf.Abs(distinctColorPoints);
            if (abs == 0) return "No points.";

            string sign = distinctColorPoints < 0 ? "-" : "+";
            string amount = $"{sign}{abs}";
            string cap = distinctColorMaxPoints > 0 ? $" (max {distinctColorMaxPoints})" : "";

            return $"{amount} for each different color{cap}.";
        }

        // ----------------------- UNLESS SUMMARY ------------------------
        private string BuildUnlessSummary()
        {
            int abs = Mathf.Abs(flatPoints);
            if (abs == 0) return "No points.";

            string sign = flatPoints < 0 ? "-" : "+";

            bool hasTargets = targets != null && targets.Count > 0;
            string condition;

            if (unlessHasSovereignToken && hasTargets)
            {
                condition = $"you have the Sovereign token or {FormatList(TargetNames())}";
            }
            else if (unlessHasSovereignToken)
            {
                condition = "you have the Sovereign token";
            }
            else if (hasTargets)
            {
                condition = "with " + FormatList(TargetNames());
            }
            else
            {
                condition = "a special condition";
            }

            return $"{sign}{abs} unless {condition}.";
        }

        // ----------------------- IGNORE NEGATIVE SUMMARY ----------------------
        private string BuildIgnoreNegativeSummary()
        {
            return $"Ignore any lost points from {FormatList(TargetNames())}.";
        }

        // ----------------------- PLAYER RESOURCE SUMMARY ----------------------
        private string BuildPlayerResourceSummary()
        {
            // Sovereign token: flat only
            if (IsToken)
            {
                int absToken = Mathf.Abs(flatPoints);
                if (absToken == 0) return "No points.";

                string signToken = flatPoints < 0 ? "-" : "+";

                return sovereignCheck switch
                {
                    SovereignCheckKind.HasToken =>
                        $"{signToken}{absToken} if you have the Sovereign token.",
                    SovereignCheckKind.DoesNotHaveToken =>
                        $"{signToken}{absToken} if you do not have the Sovereign token.",
                    _ => "Invalid token check."
                };
            }

            // Per unit scoring
            if (resourceCheck == PlayerResourceCheckKind.PerUnit)
            {
                int absPer = Mathf.Abs(resourcePointsPerUnit);
                if (absPer == 0) return "No points.";

                string signPer = resourcePointsPerUnit < 0 ? "-" : "+";
                string amountPer = $"{signPer}{absPer}";
                string cap = resourceMaxPoints > 0 ? $" (max {resourceMaxPoints})" : "";

                string perPhrase = playerResourceType switch
                {
                    PlayerResourceType.Institute =>
                        "for each of your Influence tokens on the Institute",
                    PlayerResourceType.FleetTrack =>
                        "for each step of your Fleet Track position",
                    PlayerResourceType.Helium =>
                        "for each of your Helium",
                    _ =>
                        "for each of this resource"
                };

                bool hasRange = resourceMin != 0 || resourceMax != 0;

                if (!hasRange)
                {
                    return $"{amountPer} {perPhrase}{cap}.";
                }
                else
                {
                    string valuePhrase = ResourceValuePhrase();
                    if (resourceMin == resourceMax)
                    {
                        return $"{amountPer} {perPhrase} if your {valuePhrase} is {resourceMin}{cap}.";
                    }
                    else
                    {
                        return $"{amountPer} {perPhrase} if your {valuePhrase} is {resourceMin} to {resourceMax}{cap}.";
                    }
                }
            }

            // Flat resource checks
            int absFlat = Mathf.Abs(flatPoints);
            if (absFlat == 0) return "No points.";
            string flatSign = flatPoints < 0 ? "-" : "+";

            switch (resourceCheck)
            {
                case PlayerResourceCheckKind.MostOrTied:
                    return $"{flatSign}{absFlat} if you have the most {ResourcePhrase()} (or tied for the most).";

                case PlayerResourceCheckKind.LeastOrTied:
                    return $"{flatSign}{absFlat} if you have the least {ResourcePhrase()} (or tied for the least).";

                case PlayerResourceCheckKind.OpponentAhead:
                    return $"{flatSign}{absFlat} if an opponent has more {ResourcePhrase()}.";

                case PlayerResourceCheckKind.PositionRange:
                    if (resourceMin == resourceMax)
                        return $"{flatSign}{absFlat} if your {ResourceValuePhrase()} is {resourceMin}.";
                    return $"{flatSign}{absFlat} if your {ResourceValuePhrase()} is {resourceMin} to {resourceMax}.";

                case PlayerResourceCheckKind.EqualToAnyOpponent:
                    return $"{flatSign}{absFlat} if you and any opponent have the same {ResourcePhrase()}.";
            }

            return "(Invalid resource rule)";
        }

        private string ResourcePhrase()
        {
            return playerResourceType switch
            {
                PlayerResourceType.FleetTrack => "progress on the Fleet Track",
                PlayerResourceType.Institute => "Influence on the Institute",
                PlayerResourceType.Helium => "Helium",
                _ => "resource"
            };
        }

        private string ResourceValuePhrase()
        {
            return playerResourceType switch
            {
                PlayerResourceType.FleetTrack => "Fleet Track position",
                PlayerResourceType.Institute => "Influence tokens on the Institute",
                PlayerResourceType.Helium => "Helium",
                _ => "resource value"
            };
        }

        // ----------------------- HELPERS ----------------------
        private List<string> TargetNames()
        {
            var list = new List<string>();
            if (targets == null) return list;

            foreach (var t in targets)
            {
                if (t == null) continue;

                if (t.referenceMode == CardReferenceMode.Color)
                    list.Add(t.targetColor.ToString());
                else
                    list.Add(t.specificCard != null ? t.specificCard.cardName : "(Missing)");
            }
            return list;
        }

        private static string FormatList(List<string> items)
        {
            if (items == null || items.Count == 0)
                return "(none)";
            if (items.Count == 1)
                return items[0];
            if (items.Count == 2)
                return $"{items[0]} or {items[1]}";

            string s = "";
            for (int i = 0; i < items.Count; i++)
            {
                if (i == items.Count - 1) s += "or " + items[i];
                else s += items[i] + ", ";
            }
            return s;
        }

        private static string FormatPhraseList(List<string> items)
        {
            if (items == null || items.Count == 0)
                return "(none)";
            if (items.Count == 1)
                return items[0];
            if (items.Count == 2)
                return $"{items[0]} or {items[1]}";

            string s = "";
            for (int i = 0; i < items.Count; i++)
            {
                if (i == items.Count - 1) s += "or " + items[i];
                else s += items[i] + ", ";
            }
            return s;
        }
    }

    // ======================================================================
    // SYNERGY TARGET GROUP (for AnyGroup condition)
    // ======================================================================
    [Serializable]
    public class SynergyTargetGroup
    {
        [ListViewSettings(ShowFoldoutHeader = false)]
        [LabelText("Targets in group")]
        public List<SynergyTarget> targets = new();

        [Min(1)]
        [LabelText("Required count")]
        public int requiredCount = 1;

        [LabelText("Require absence?")]
        public bool requireAbsence;
    }

    // ======================================================================
    // SYNERGY TARGET
    // ======================================================================
    [Serializable]
    public class SynergyTarget
    {
        // Mode always visible, fixed width so it never collapses
        [HorizontalGroup("TargetRow")]
        [LabelWidth(45)]
        [LabelText("Mode")]
        public CardReferenceMode referenceMode;

        // Color or card, each gets its own width so the layout is stable
        [HorizontalGroup("TargetRow")]
        [ShowIf(nameof(IsColor))]
        [LabelWidth(45)]
        [LabelText("Color")]
        public CardColor targetColor;

        [HorizontalGroup("TargetRow")]
        [ShowIf(nameof(IsCard))]
        [LabelWidth(45)]
        [LabelText("Card")]
        public CardDefinition specificCard;

        // Exclude toggle and except card
        [HorizontalGroup("TargetRow")]
        [ShowIf(nameof(IsColor))]
        [LabelWidth(70)]
        [LabelText("Exclude")]
        public bool excludeSpecificCard;

        [HorizontalGroup("TargetRow")]
        [ShowIf(nameof(ShowExcludedCard))]
        [LabelWidth(55)]
        [LabelText("Except")]
        public CardDefinition excludedCard;

        private bool IsColor => referenceMode == CardReferenceMode.Color;
        private bool IsCard => referenceMode == CardReferenceMode.SpecificCard;
        private bool ShowExcludedCard => IsColor && excludeSpecificCard;
    }


    // ======================================================================
    // META
    // ======================================================================
    [Title("Meta")]
    [ReadOnly]
    [LabelText("Internal ID")]
    public string internalId;

    [Button]
    [LabelText("Generate internal ID")]
    private void GenerateInternalId()
    {
        if (string.IsNullOrWhiteSpace(internalId))
            internalId = Guid.NewGuid().ToString();
    }

#if UNITY_EDITOR
    private const string CharactersRoot = "Assets/Materials/Characters";
    private const string CardBackPath = "Assets/Materials/CardBack/CardBack.png";

    [Button]
    [LabelText("Auto assign artwork")]
    private void AutoAssignArtworkButton()
    {
        AutoAssignArtwork(overwriteExisting: false);
    }

    [Button]
    [LabelText("Auto assign artwork (overwrite)")]
    private void AutoAssignArtworkOverwriteButton()
    {
        AutoAssignArtwork(overwriteExisting: true);
    }

    private void AutoAssignArtwork(bool overwriteExisting)
    {
        if (string.IsNullOrWhiteSpace(cardName))
        {
            Debug.LogWarning("CardDefinition: cardName is empty. Cannot auto assign artwork.");
            return;
        }

        // Front
        if (overwriteExisting || frontArtwork == null)
        {
            string colorFolder = color.ToString();
            string expectedFrontPath = $"{CharactersRoot}/{colorFolder}/{cardName.Replace(' ', '_')}.png";

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(expectedFrontPath);
            if (sprite != null)
            {
                frontArtwork = sprite;
            }
            else
            {
                Debug.LogWarning($"CardDefinition: Could not find front artwork at {expectedFrontPath}");
            }
        }

        // Back
        if (overwriteExisting || backArtwork == null)
        {
            var backSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardBackPath);
            if (backSprite != null)
            {
                backArtwork = backSprite;
            }
            else
            {
                Debug.LogWarning($"CardDefinition: Could not find back artwork at {CardBackPath}");
            }
        }

        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
    }
#endif

#if UNITY_EDITOR
    [HideInInspector]
    public int editorVersion;

    private void OnValidate()
    {
        editorVersion++;

        if (synergies != null)
        {
            foreach (var s in synergies)
            {
                s?.UpdateSummary();
            }
        }
    }
#endif
}
