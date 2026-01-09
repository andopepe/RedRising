using System;
using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;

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

    [LabelText("Color (caste)")]
    public CardColor color;

    [LabelText("Artwork"), AssetsOnly]
    public Sprite artwork;

    [LabelText("Role")]
    [TextArea(2, 4)]
    public string role;

    [Title("Core value")]
    [LabelText("End game core points")]
    public int coreValue;

    [Title("Synergies (wants and dislikes)")]
    [LabelText("All synergies")]
    public List<SynergyEntry> synergies = new();

    [Serializable]
    public class SynergyEntry
    {
        [LabelText("Use color target")]
        public bool useTargetColor;

        [ShowIf(nameof(useTargetColor))]
        [LabelText("Target color")]
        public CardColor targetColor;

        [LabelText("Use specific card")]
        public bool useSpecificCard;

        [ShowIf(nameof(useSpecificCard))]
        [LabelText("Specific card")]
        public CardDefinition specificCard;

        [LabelText("Text summary (for your reference)")]
        [TextArea(1, 3)]
        public string description;

        [LabelText("Points (bonus or penalty)")]
        public int points;

        [LabelText("Show as stripe")]
        public bool showAsStripe = true;

        [LabelText("Is dislike (draw red X over stripe)")]
        public bool isDislike = false;

        [LabelText("Use stripe color override")]
        public bool useStripeColorOverride;

        [ShowIf(nameof(useStripeColorOverride))]
        [LabelText("Stripe color override")]
        public CardColor stripeColorOverride;
    }

    [Title("Ability")]
    [LabelText("Has ability")]
    public bool hasAbility;

    [ShowIf(nameof(hasAbility))]
    [LabelText("Ability type")]
    public string abilityType;
    [LabelText("Ability description")]
    [TextArea(3, 6)]
    public string abilityDescription;

    [Title("End game bonus")]
    [LabelText("Has end game bonus")]
    public bool hasEndGameBonus;

    [ShowIf(nameof(hasEndGameBonus))]
    [LabelText("End game text")]
    [TextArea(3, 6)]
    public string endGameText;

    
    [Title("End of game ability")]
    [LabelText("Has end of game ability")]
    public bool hasEndOfGameAbility;

    [ShowIf(nameof(hasEndOfGameAbility))]
    [LabelText("End of game text")]
    [TextArea(3, 6)]
    public string endOfGameText;

    [Title("Meta")]
    [ReadOnly]
    [LabelText("Internal ID")]
    public string internalId;

    [LabelText("Generate internal ID")]
    [Button]
    private void GenerateInternalId()
    {
        if (string.IsNullOrWhiteSpace(internalId))
        {
            internalId = Guid.NewGuid().ToString();
        }
    }

#if UNITY_EDITOR
    [HideInInspector]
    public int editorVersion;

    private void OnValidate()
    {
        editorVersion++;
    }
#endif
}
