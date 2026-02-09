using UnityEngine;
using UnityEngine.Rendering;
using DG.Tweening;

#if UNITY_EDITOR
using Alchemy.Inspector;
#endif

[ExecuteAlways]
public class CardView : MonoBehaviour
{
    [Header("Data")]
    public CardDefinition definition;

    [Header("Renderers")]
    public SpriteRenderer frontArt;
    public SpriteRenderer backArt;

    [Header("Face State")]
    public bool faceUp = true;

    [Header("Flip Settings")]
    public float flipDuration = 0.28f;
    public Ease flipEase = Ease.InOutCubic;

    [Header("Flip Pop")]
    public float popScaleMultiplier = 1.06f;
    public float popZOffset = -0.08f;

    Transform tr;

    bool isFlipping;
    Tween flipTween;
    Tween scaleTween;
    Tween popTween;

#if UNITY_EDITOR
    CardDefinition lastDef;
    int lastDefVersion = -1;
#endif

    void Awake()
    {
        tr = transform;
        EnsureRefs();
        UpdatePreview();
        ApplyFaceInstant();
    }

    void OnEnable()
    {
        if (!tr) tr = transform;
        EnsureRefs();
        UpdatePreview();
        ApplyFaceInstant();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!tr) tr = transform;
        EnsureRefs();
        UpdatePreview();
        ApplyFaceInstant();
    }
#endif

    void Update()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            CheckForChangesInEditor();
            return;
        }
#endif
    }

    void EnsureRefs()
    {
        if (!frontArt)
        {
            var t = transform.Find("Front");
            if (t) frontArt = t.GetComponent<SpriteRenderer>();
        }

        if (!backArt)
        {
            var t = transform.Find("Back");
            if (t) backArt = t.GetComponent<SpriteRenderer>();
        }

        var sg = GetComponent<SortingGroup>();
        if (!sg) gameObject.AddComponent<SortingGroup>();
    }

#if UNITY_EDITOR
    void CheckForChangesInEditor()
    {
        int currentVersion = (definition != null) ? definition.editorVersion : -1;

        bool changed =
            definition != lastDef ||
            currentVersion != lastDefVersion;

        if (!changed) return;

        UpdatePreview();
        ApplyFaceInstant();

        lastDef = definition;
        lastDefVersion = currentVersion;
    }
#endif

    public void UpdatePreview()
    {
        if (definition == null) return;

        EnsureRefs();

        if (frontArt != null) frontArt.sprite = definition.frontArtwork;
        if (backArt != null) backArt.sprite = definition.backArtwork;
    }

    public void Bind(CardDefinition def)
    {
        definition = def;
        UpdatePreview();
        ApplyFaceInstant();
    }

    void ApplyFaceInstant()
    {
        EnsureRefs();
        if (!frontArt || !backArt) return;

        frontArt.enabled = faceUp;
        backArt.enabled = !faceUp;
    }

    public void SetFaceUpInstant(bool value)
    {
        faceUp = value;
        ApplyFaceInstant();
    }

    public void SetFaceUp(bool value)
    {
        if (value == faceUp) return;
        FlipTo(value);
    }

    public void ToggleFace()
    {
        FlipTo(!faceUp);
    }

    public void FlipTo(bool newFaceUp)
    {
        EnsureRefs();
        if (!frontArt || !backArt) return;

        if (!Application.isPlaying)
        {
            faceUp = newFaceUp;
            ApplyFaceInstant();
            return;
        }

        if (isFlipping) return;
        isFlipping = true;

        flipTween?.Kill(false);
        scaleTween?.Kill(false);
        popTween?.Kill(false);

        Vector3 baseP = tr.localPosition;
        Quaternion baseR = tr.localRotation;
        Vector3 baseS = tr.localScale;

        float half = flipDuration * 0.5f;

        Quaternion midRot = baseR * Quaternion.Euler(0f, 90f, 0f);

        Vector3 popPos = baseP + new Vector3(0f, 0f, popZOffset);
        Vector3 popScale = baseS * popScaleMultiplier;

        flipTween = tr.DOLocalRotateQuaternion(midRot, half).SetEase(flipEase);

        popTween = tr.DOLocalMove(popPos, half).SetEase(Ease.OutCubic);
        scaleTween = tr.DOScale(popScale, half).SetEase(Ease.OutCubic);

        DOVirtual.DelayedCall(half, () =>
        {
            faceUp = newFaceUp;
            ApplyFaceInstant();
        });

        flipTween.OnComplete(() =>
        {
            tr.DOLocalRotateQuaternion(baseR, half).SetEase(flipEase);

            tr.DOLocalMove(baseP, half).SetEase(Ease.InCubic);
            tr.DOScale(baseS, half).SetEase(Ease.InCubic)
                .OnComplete(() => isFlipping = false);
        });
    }

#if UNITY_EDITOR
    [Button]
    [LabelText("Flip Card (Animated)")]
    void EditorFlip()
    {
        ToggleFace();
    }
#endif
}
