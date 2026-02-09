using UnityEngine;
using UnityEngine.Rendering;
using DG.Tweening;

public enum CardHoverMode
{
    Player,
    Enemy
}

[DisallowMultipleComponent]
public class CardHoverBehaviour : MonoBehaviour
{
    [Header("Mode")]
    public CardHoverMode mode = CardHoverMode.Player;

    [Header("Player Hover Feel")]
    public float playerLift = 1.6f;
    public float playerScale = 1.18f;
    public float playerHoverRotateTo = 0f;

    [Header("Enemy Hover Preview")]
    public Transform previewAnchor;
    public Transform lookAtTarget;
    public float enemyPreviewScale = 1.22f;

    [Header("Timing")]
    public float hoverTime = 0.12f;
    public Ease hoverEase = Ease.OutCubic;

    [Header("Sorting")]
    public int hoverSortingBoost = 1000;

    public bool IsHovered { get; private set; }

    Transform tr;
    SortingGroup sg;

    Vector3 baseLocalPos;
    Quaternion baseLocalRot;
    Vector3 baseLocalScale;
    int baseSortingOrder;

    Sequence seq;

    void Awake()
    {
        tr = transform;

        sg = GetComponent<SortingGroup>();
        if (!sg) sg = gameObject.AddComponent<SortingGroup>();

        baseLocalPos = tr.localPosition;
        baseLocalRot = tr.localRotation;
        baseLocalScale = tr.localScale;
        baseSortingOrder = sg.sortingOrder;
    }

    public void SetBaseline(Vector3 localPos, Quaternion localRot, Vector3 localScale, int sortingOrder)
    {
        baseLocalPos = localPos;
        baseLocalRot = localRot;
        baseLocalScale = localScale;
        baseSortingOrder = sortingOrder;

        if (!IsHovered && sg)
            sg.sortingOrder = baseSortingOrder;
    }

    public void BeginHover()
    {
        if (!Application.isPlaying) return;
        if (IsHovered) return;

        IsHovered = true;

        if (sg) sg.sortingOrder = baseSortingOrder + hoverSortingBoost;

        seq?.Kill();
        seq = DOTween.Sequence();

        tr.DOKill(false);

        if (mode == CardHoverMode.Player)
        {
            Vector3 hoverPos = baseLocalPos + new Vector3(0f, playerLift, 0f);
            Quaternion hoverRot = Quaternion.Euler(0f, 0f, playerHoverRotateTo);
            Vector3 hoverScale = baseLocalScale * playerScale;

            seq.Append(tr.DOLocalMove(hoverPos, hoverTime).SetEase(hoverEase));
            seq.Join(tr.DOLocalRotateQuaternion(hoverRot, hoverTime).SetEase(hoverEase));
            seq.Join(tr.DOScale(hoverScale, hoverTime).SetEase(hoverEase));
        }
        else
        {
            Vector3 worldTargetPos = previewAnchor ? previewAnchor.position : tr.position;

            Quaternion worldTargetRot = tr.rotation;

            if (lookAtTarget)
            {
                Vector3 dir = (lookAtTarget.position - worldTargetPos);
                if (dir.sqrMagnitude > 0.0001f)
                    worldTargetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            seq.Append(tr.DOMove(worldTargetPos, hoverTime).SetEase(hoverEase));
            seq.Join(tr.DORotateQuaternion(worldTargetRot, hoverTime).SetEase(hoverEase));
            seq.Join(tr.DOScale(baseLocalScale * enemyPreviewScale, hoverTime).SetEase(hoverEase));
        }
    }

    public void EndHover()
    {
        if (!Application.isPlaying) return;
        if (!IsHovered) return;

        IsHovered = false;

        seq?.Kill();
        seq = DOTween.Sequence();

        tr.DOKill(false);

        seq.Append(tr.DOLocalMove(baseLocalPos, hoverTime).SetEase(hoverEase));
        seq.Join(tr.DOLocalRotateQuaternion(baseLocalRot, hoverTime).SetEase(hoverEase));
        seq.Join(tr.DOScale(baseLocalScale, hoverTime).SetEase(hoverEase))
            .OnComplete(() =>
            {
                if (sg) sg.sortingOrder = baseSortingOrder;
            });
    }

    void OnDisable()
    {
        if (!Application.isPlaying) return;

        seq?.Kill();

        IsHovered = false;

        if (sg) sg.sortingOrder = baseSortingOrder;
    }
}
