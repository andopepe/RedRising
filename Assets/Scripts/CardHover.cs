using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;
using UnityEngine.UI;

public class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [HideInInspector] public Vector3 originalLocalPosition;
    [HideInInspector] public Quaternion originalLocalRotation;

    [Header("Hover Settings")]
    public float hoverHeight = 175f;
    public float hoverScale = 1.3f;
    public float hoverDuration = 0.2f;

    private int originalSiblingIndex;
    private Vector3 originalLocalScale;
    private Sequence hoverSequence;
    private bool isHovering = false;

    private void Start()
    {
        originalLocalScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isHovering) return;
        isHovering = true;

        hoverSequence?.Kill();

        // Store the current sibling index
        originalSiblingIndex = transform.GetSiblingIndex();

        // Move to front (last sibling = rendered on top)
        transform.SetAsLastSibling();

        // Calculate hover position in LOCAL space
        Vector3 hoverPos = originalLocalPosition + new Vector3(0, hoverHeight, 0);

        hoverSequence = DOTween.Sequence();
        hoverSequence.Append(transform.DOLocalMove(hoverPos, hoverDuration).SetEase(Ease.OutBack));
        hoverSequence.Join(transform.DOScale(originalLocalScale * hoverScale, hoverDuration).SetEase(Ease.OutBack));
        hoverSequence.Join(transform.DOLocalRotateQuaternion(Quaternion.identity, hoverDuration).SetEase(Ease.OutBack));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHovering) return;
        isHovering = false;

        hoverSequence?.Kill();

        // Return to original sibling index
        transform.SetSiblingIndex(originalSiblingIndex);

        hoverSequence = DOTween.Sequence();
        hoverSequence.Append(transform.DOLocalMove(originalLocalPosition, hoverDuration).SetEase(Ease.OutBack));
        hoverSequence.Join(transform.DOLocalRotateQuaternion(originalLocalRotation, hoverDuration).SetEase(Ease.OutBack));
        hoverSequence.Join(transform.DOScale(originalLocalScale, hoverDuration).SetEase(Ease.OutBack));
    }

    // Call this to reset the hover state (useful when cards are rearranged)
    public void ResetHoverState()
    {
        isHovering = false;
        hoverSequence?.Kill();
    }
}