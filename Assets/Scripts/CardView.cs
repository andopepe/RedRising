using UnityEngine;
using TMPro;
using System.Drawing;

[ExecuteAlways]
public class CardView : MonoBehaviour
{
    [Header("Data")]
    public CardDefinition definition;
    public CardColorPalette colorPalette;


    [Header("Header")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI colorRoleText;

    [Header("Core Value")]
    public TextMeshProUGUI coreValueText;

    [Header("Synergies (debug text for now)")]
    public TextMeshProUGUI synergyText;

    [Header("Ability")]
    public GameObject abilityGroup;
    public TextMeshProUGUI abilityTypeLabel;
    public TextMeshProUGUI abilityDescription;

    [Header("End game bonus")]
    public GameObject endGameGroup;
    public TextMeshProUGUI endGameLabel;
    public TextMeshProUGUI endGameBody;

    // cache to avoid rebinding every frame in edit mode
    #if UNITY_EDITOR
        CardDefinition _lastDefinition;
        int _lastDefinitionVersion = -1;

        CardColorPalette _lastPalette;
        int _lastPaletteVersion = -1;
    #endif

    void Update()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            CheckForChangesInEditor();
        }
#endif
    }

    void Start()
    {
        if (Application.isPlaying)
        {
            UpdatePreview();
        }
    }

    void OnEnable()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UpdatePreview();
        }
#endif
    }

#if UNITY_EDITOR
    void CheckForChangesInEditor()
    {
        int currentDefVersion = (definition != null) ? definition.editorVersion : -1;
        int currentPaletteVersion = (colorPalette != null) ? colorPalette.editorVersion : -1;

        bool defChanged =
            definition != _lastDefinition ||
            currentDefVersion != _lastDefinitionVersion;

        bool paletteChanged =
            colorPalette != _lastPalette ||
            currentPaletteVersion != _lastPaletteVersion;

        if (defChanged || paletteChanged)
        {
            UpdatePreview();

            _lastDefinition = definition;
            _lastDefinitionVersion = currentDefVersion;

            _lastPalette = colorPalette;
            _lastPaletteVersion = currentPaletteVersion;
        }
    }
#endif

    public void UpdatePreview()
    {
        if (definition == null)
            return;

        Bind(definition);
    }

    public void Bind(CardDefinition def)
    {
        definition = def;

        // header
        if (nameText != null) nameText.text = def.cardName;

        if (colorRoleText != null){
            UnityEngine.Color c = colorPalette.GetColor(definition.color);
            string hex = ColorUtility.ToHtmlStringRGB(c);
            colorRoleText.text = $"<color=#{hex}>{def.color.ToString().ToUpper()}</color> "+ def.role;        
        }
        // core
        if (coreValueText != null)
        {
            coreValueText.text = def.coreValue.ToString();
        }


        // synergies shown as simple text for now
        if (synergyText != null)
            synergyText.text = BuildSynergyDebugText(def);

        // deploy
        if (abilityGroup != null)
            abilityGroup.SetActive(def.hasAbility);

        if (def.hasAbility)
        {
            if (abilityTypeLabel != null) abilityTypeLabel.text = def.abilityType;
            if (abilityDescription != null) abilityDescription.text = def.abilityDescription;
        }

        // end game bonus
        if (endGameGroup != null)
            endGameGroup.SetActive(def.hasEndGameBonus);

        if (def.hasEndGameBonus)
        {
            if (endGameLabel != null) endGameLabel.text = "End game";
            if (endGameBody != null) endGameBody.text = def.endGameText;
        }




    }

    string BuildSynergyDebugText(CardDefinition def)
    {
        if (def.synergies == null || def.synergies.Count == 0)
            return string.Empty;

        var sb = new System.Text.StringBuilder();

        foreach (var s in def.synergies)
        {
            if (sb.Length > 0)
                sb.AppendLine();

            string type = s.isDislike ? "DISLIKE" : "WANT";

            string target = "";
            UnityEngine.Color c = UnityEngine.Color.magenta;
            if (s.useTargetColor)
            {
                c = colorPalette.GetColor(s.targetColor);
                target = s.targetColor.ToString();
            }
            else if (s.useSpecificCard && s.specificCard != null)
            {
                target = s.specificCard.cardName.Replace("\n", " ").Replace("\r", " ").Replace("  ", " "); 
                c = colorPalette.GetColor(s.specificCard.color);
            }                                               

            
            string hex = ColorUtility.ToHtmlStringRGB(c);

            sb.Append($"<color=#{hex}>{type}: {target}</color>");

            if (!string.IsNullOrWhiteSpace(s.description))
                sb.Append($" — {s.description}");

            if (s.points != 0)
                sb.Append($" ({s.points:+0;-0;0})");
        }

        return sb.ToString();
    }
}
