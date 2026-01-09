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

    // --- Simple synergy queries you can use later ---

    public List<CardDefinition> GetCardsThatCareAboutColor(CardColor color, bool dislikes = false)
{
    var result = new List<CardDefinition>();

    foreach (var card in cards)
    {
        if (card == null || card.synergies == null) continue;

        foreach (var s in card.synergies)
        {
            if (s.useTargetColor &&
                s.targetColor == color &&
                s.isDislike == dislikes)
            {
                result.Add(card);
                break;
            }
        }
    }

    return result;
}


    public List<CardDefinition> GetCardsThatCareAboutCard(CardDefinition target, bool dislikes = false)
    {
        var result = new List<CardDefinition>();

        if (target == null) return result;

        foreach (var card in cards)
        {
            if (card == null || card.synergies == null) continue;

            foreach (var s in card.synergies)
            {
                if (s.specificCard == target && s.isDislike == dislikes)
                {
                    result.Add(card);
                    break;
                }
            }
        }

        return result;
    }
}
