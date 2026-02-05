using UnityEngine;
using TMPro;
using System.Drawing;

[ExecuteAlways]
public class CardView : MonoBehaviour
{
    [Header("Data")]
    public CardDefinition definition;

    [Header("Renderer")]
    public SpriteRenderer frontArt;
    public SpriteRenderer backArt;

    // cache to avoid rebinding every frame in edit mode
    #if UNITY_EDITOR
        CardDefinition _lastDefinition;
        int _lastDefinitionVersion = -1;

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

        bool defChanged =
            definition != _lastDefinition ||
            currentDefVersion != _lastDefinitionVersion;


        if (defChanged)
        {
            UpdatePreview();

            _lastDefinition = definition;
            _lastDefinitionVersion = currentDefVersion;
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

        if (frontArt != null) frontArt.sprite = definition.frontArtwork;
        
        if (backArt != null) backArt.sprite  = definition.backArtwork;
    }
}
