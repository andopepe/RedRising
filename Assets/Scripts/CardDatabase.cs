using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;

[CreateAssetMenu(
    fileName = "CardDatabase",
    menuName = "Red Rising/Card Database"
)]
public class CardDatabase : ScriptableObject
{
    [Title("Cards")]
    [LabelText("All Cards")]
    public List<CardDefinition> cards = new List<CardDefinition>();

    [Title("Sorting")]

    [LabelText("Sort by Name (A → Z)")]
    [Button]
    private void SortByName()
    {
        cards.Sort((a, b) =>
            string.Compare(a.cardName, b.cardName, System.StringComparison.OrdinalIgnoreCase));
    }

    [LabelText("Sort by Color, then Name")]
    [Button]
    private void SortByColorThenName()
    {
        cards.Sort((a, b) =>
        {
            int colorCompare = a.color.CompareTo(b.color);
            if (colorCompare != 0)
                return colorCompare;

            return string.Compare(a.cardName, b.cardName, System.StringComparison.OrdinalIgnoreCase);
        });
    }

    [LabelText("Sort by Core Value (High → Low)")]
    [Button]
    private void SortByCoreValue()
    {
        cards.Sort((a, b) =>
        {
            int coreCompare = b.coreValue.CompareTo(a.coreValue);
            if (coreCompare != 0)
                return coreCompare;

            return string.Compare(a.cardName, b.cardName, System.StringComparison.OrdinalIgnoreCase);
        });
    }

    [Title("Utilities")]

    [LabelText("Regenerate Missing Internal IDs")]
    [Button]
    private void RegenerateMissingIds()
    {
        int changed = 0;

        foreach (var card in cards)
        {
            if (card == null) continue;

            if (string.IsNullOrWhiteSpace(card.internalId))
            {
                var method = typeof(CardDefinition).GetMethod(
                    "GenerateInternalId",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic);

                if (method != null)
                {
                    method.Invoke(card, null);
                    changed++;
                }
            }
        }

        Debug.Log($"Regenerated IDs for {changed} cards.");
    }

    // Simple synergy queries that understand the new targets list
    // and the removal of the isDislike flag

    public List<CardDefinition> GetCardsThatCareAboutColor(CardColor color, bool dislikes = false)
    {
        var result = new List<CardDefinition>();

        foreach (var card in cards)
        {
            if (card == null || card.synergies == null)
                continue;

            foreach (var s in card.synergies)
            {
                if (s == null || s.targets == null)
                    continue;

                // Check negative vs positive based on point values instead of isDislike
                bool isNegative = IsNegativeSynergy(s);
                if (isNegative != dislikes)
                    continue;

                bool cares = false;

                foreach (var target in s.targets)
                {
                    if (target == null)
                        continue;

                    if (target.referenceMode == CardReferenceMode.Color &&
                        target.targetColor == color)
                    {
                        cares = true;
                        break;
                    }
                }

                if (cares)
                {
                    result.Add(card);
                    break;
                }
            }
        }

        return result;
    }

    public List<CardDefinition> GetCardsThatCareAboutCard(CardDefinition targetCard, bool dislikes = false)
    {
        var result = new List<CardDefinition>();

        if (targetCard == null)
            return result;

        foreach (var card in cards)
        {
            if (card == null || card.synergies == null)
                continue;

            foreach (var s in card.synergies)
            {
                if (s == null || s.targets == null)
                    continue;

                bool isNegative = IsNegativeSynergy(s);
                if (isNegative != dislikes)
                    continue;

                bool cares = false;

                foreach (var target in s.targets)
                {
                    if (target == null)
                        continue;

                    if (target.referenceMode == CardReferenceMode.SpecificCard &&
                        target.specificCard == targetCard)
                    {
                        cares = true;
                        break;
                    }
                }

                if (cares)
                {
                    result.Add(card);
                    break;
                }
            }
        }

        return result;
    }

    // Helper to decide if a synergy is "negative" based on its point values and type
    private bool IsNegativeSynergy(CardDefinition.SynergyEntry s)
    {
        if (s == null)
            return false;

        switch (s.conditionKind)
        {
            case SynergyConditionKind.CardTargets:
                if (s.scoreMode == SynergyScoreMode.FlatIfSatisfied)
                    return s.flatPoints < 0;
                else
                    return s.pointsPerMatch < 0;

            case SynergyConditionKind.UnlessWithTargets:
                return s.flatPoints < 0;

            case SynergyConditionKind.PlayerResource:
                return s.flatPoints < 0;

            case SynergyConditionKind.IgnoreNegativeFromTargets:
                // This one does not itself give or remove points
                // It only modifies how negatives from other synergies apply
                return false;

            default:
                return false;
        }
    }
}
