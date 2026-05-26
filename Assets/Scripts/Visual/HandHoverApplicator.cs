using UnityEngine;

[ExecuteAlways]
public class HandHoverApplicator : MonoBehaviour
{
    public CardHoverMode mode = CardHoverMode.Player;

    [Header("Enemy Only")]
    public Transform previewAnchor;
    public Transform lookAtTarget;

    [Header("Apply Settings")]
    public bool applyInEditor = true;
    public bool includeInactiveChildren = false;

    void OnEnable()
    {
        ApplyToChildren();
    }

    void Update()
    {
        if (Application.isPlaying) return;
        if (!applyInEditor) return;

        ApplyToChildren();
    }

    public void ApplyToChildren()
    {
        var children = GetComponentsInChildren<Transform>(includeInactiveChildren);

        for (int i = 0; i < children.Length; i++)
        {
            var t = children[i];
            if (t == transform) continue;

            var go = t.gameObject;

            // Only apply to actual cards: must have CardView
            var view = go.GetComponent<CardView>();
            if (!view) continue;

            var target = go.GetComponent<CardHoverTarget>();
            if (!target) target = go.AddComponent<CardHoverTarget>();

            var behaviour = go.GetComponent<CardHoverBehaviour>();
            if (!behaviour) behaviour = go.AddComponent<CardHoverBehaviour>();

            behaviour.mode = mode;

            if (mode == CardHoverMode.Enemy)
            {
                if (previewAnchor) behaviour.previewAnchor = previewAnchor;
                if (lookAtTarget) behaviour.lookAtTarget = lookAtTarget;
            }
        }
    }
}
