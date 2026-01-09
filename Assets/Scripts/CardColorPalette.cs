using UnityEngine;
using Alchemy.Inspector;

[CreateAssetMenu(menuName = "Red Rising/Card Color Palette")]
public class CardColorPalette : ScriptableObject
{
    [Title("Card Colors")]

    [LabelText("Blue")]
    public Color blue = Color.white;

    [LabelText("Brown")]
    public Color brown = Color.white;

    [LabelText("Copper")]
    public Color copper = Color.white;

    [LabelText("Gold")]
    public Color gold = Color.white;

    [LabelText("Gray")]
    public Color gray = Color.white;

    [LabelText("Green")]
    public Color green = Color.white;

    [LabelText("Obsidian")]
    public Color obsidian = Color.white;

    [LabelText("Orange")]
    public Color orange = Color.white;

    [LabelText("Pink")]
    public Color pink = Color.white;

    [LabelText("Red")]
    public Color red = Color.white;

    [LabelText("Silver")]
    public Color silver = Color.white;

    [LabelText("Violet")]
    public Color violet = Color.white;

    [LabelText("White")]
    public Color white = Color.white;

    [LabelText("Yellow")]
    public Color yellow = Color.white;

    public Color GetColor(CardColor color)
    {
        switch (color)
        {
            case CardColor.Blue:     return blue;
            case CardColor.Brown:    return brown;
            case CardColor.Copper:   return copper;
            case CardColor.Gold:     return gold;
            case CardColor.Gray:     return gray;
            case CardColor.Green:    return green;
            case CardColor.Obsidian: return obsidian;
            case CardColor.Orange:   return orange;
            case CardColor.Pink:     return pink;
            case CardColor.Red:      return red;
            case CardColor.Silver:   return silver;
            case CardColor.Violet:   return violet;
            case CardColor.White:    return white;
            case CardColor.Yellow:   return yellow;
            default:                 return Color.magenta;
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
