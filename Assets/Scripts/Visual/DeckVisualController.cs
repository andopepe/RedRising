using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Rendering;

public class DeckVisualController : MonoBehaviour
{
    [Header("References")]
    public Transform deckRoot;
    public Transform deckTopAnchor;
    public Transform deckBottomAnchor;
    public Transform deckBody;

    [Header("Top card visuals")]
    public CardView topCardView;
    public SpriteRenderer topBackRenderer;
    public Sprite backSprite;

    [Header("Anim card pool")]
    public GameObject animCardPrefab;
    public int poolSize = 10;

    [Header("Sorting")]
    public string sortingLayerName = "Default";
    public int deckSortingOrder = 0;
    public int animSortingOrder = 2000;

    [Header("Deck thickness")]
    public float minBodyHeight = 0.04f;
    public float maxBodyHeight = 0.35f;
    public int maxCountForHeight = 60;

    [Header("Shuffle animation")]
    public int shuffleCards = 8;
    public float shuffleDuration = 0.9f;
    public float shuffleRadius = 0.55f;
    public float shuffleLift = 0.08f;
    public int shufflePasses = 3;

    readonly List<GameObject> pool = new();
    readonly List<GameObject> inUse = new();

    Vector3 bodyBaseScale;
    Vector3 bodyBaseLocalPos;

    void Awake()
    {
        if (!deckRoot) deckRoot = transform;
        if (!deckTopAnchor) deckTopAnchor = transform;
        if (!deckBottomAnchor) deckBottomAnchor = transform;

        if (deckBody)
        {
            bodyBaseScale = deckBody.localScale;
            bodyBaseLocalPos = deckBody.localPosition;
        }

        BuildPool();
        ApplyTopBackOnly();
        ApplyDeckSorting();
    }

    void OnValidate()
    {
        ApplyTopBackOnly();
        ApplyDeckSorting();
    }

    void BuildPool()
    {
        if (!animCardPrefab) return;

        for (int i = pool.Count; i < poolSize; i++)
        {
            var go = Instantiate(animCardPrefab, deckRoot);
            go.name = $"DeckAnimCard_{i}";
            go.SetActive(false);
            ForceBackOnly(go);
            SetSorting(go, animSortingOrder);
            pool.Add(go);
        }
    }

    void ApplyTopBackOnly()
    {
        if (topCardView)
        {
            if (backSprite && topCardView.backArt) topCardView.backArt.sprite = backSprite;
            topCardView.SetFaceUpInstant(false);
        }

        if (topBackRenderer)
        {
            if (backSprite) topBackRenderer.sprite = backSprite;
            topBackRenderer.enabled = true;
        }
    }

    void ApplyDeckSorting()
    {
        if (topCardView) SetSorting(topCardView.gameObject, deckSortingOrder + 1);
        if (topBackRenderer) SetSorting(topBackRenderer.gameObject, deckSortingOrder + 1);
        if (deckBody) SetSorting(deckBody.gameObject, deckSortingOrder);
    }

    public void SetDeckCountVisual(int count)
    {
        if (!deckBody) return;

        float t = 0f;
        if (maxCountForHeight > 0) t = Mathf.Clamp01(count / (float)maxCountForHeight);

        float h = Mathf.Lerp(minBodyHeight, maxBodyHeight, t);

        var s = bodyBaseScale;
        s.y = h;
        deckBody.localScale = s;

        var p = bodyBaseLocalPos;
        p.y = bodyBaseLocalPos.y;
        deckBody.localPosition = p;
    }

    public Sequence PlayShuffleBacksOnly(System.Action onMidpoint = null)
    {
        int useCount = Mathf.Clamp(shuffleCards, 0, poolSize);
        if (useCount == 0) return null;

        var seq = DOTween.Sequence();

        ApplyTopBackOnly();

        var cards = new List<GameObject>(useCount);
        for (int i = 0; i < useCount; i++)
        {
            var c = TakeFromPool();
            if (!c) break;
            cards.Add(c);

            c.transform.position = deckTopAnchor.position;
            c.transform.rotation = deckTopAnchor.rotation;
            c.transform.localScale = Vector3.one;
            ForceBackOnly(c);
            SetSorting(c, animSortingOrder + i);
        }

        float step = shuffleDuration / Mathf.Max(1, shufflePasses * 2);

        for (int pass = 0; pass < shufflePasses; pass++)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                Vector3 offset = Random.insideUnitSphere * shuffleRadius;
                offset.y = 0f;

                Vector3 target = deckTopAnchor.position + offset + Vector3.up * shuffleLift;
                Quaternion rot = deckTopAnchor.rotation * Quaternion.Euler(0f, 0f, Random.Range(-18f, 18f));

                seq.Join(c.transform.DOMove(target, step).SetEase(Ease.OutCubic));
                seq.Join(c.transform.DORotateQuaternion(rot, step).SetEase(Ease.OutCubic));
            }

            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];

                Vector3 target = deckTopAnchor.position + Vector3.up * (shuffleLift * 0.5f);
                Quaternion rot = deckTopAnchor.rotation;

                seq.Join(c.transform.DOMove(target, step).SetEase(Ease.InCubic));
                seq.Join(c.transform.DORotateQuaternion(rot, step).SetEase(Ease.InCubic));
            }
        }

        if (onMidpoint != null)
        {
            seq.Insert(shuffleDuration * 0.5f, DOVirtual.DelayedCall(0f, () => onMidpoint()));
        }

        seq.OnComplete(() =>
        {
            for (int i = 0; i < cards.Count; i++)
                ReturnToPool(cards[i]);

            ApplyTopBackOnly();
        });

        return seq;
    }

    public Tween PlayAddToTop(Vector3 fromWorldPos, float time = 0.25f)
    {
        var c = TakeFromPool();
        if (!c) return null;

        c.transform.position = fromWorldPos;
        c.transform.rotation = deckTopAnchor.rotation;
        c.transform.localScale = Vector3.one;

        ForceBackOnly(c);
        SetSorting(c, animSortingOrder);

        return c.transform.DOMove(deckTopAnchor.position, time)
            .SetEase(Ease.OutCubic)
            .OnComplete(() => ReturnToPool(c));
    }

    public Tween PlayAddToBottom(Vector3 fromWorldPos, float time = 0.25f)
    {
        var c = TakeFromPool();
        if (!c) return null;

        c.transform.position = fromWorldPos;
        c.transform.rotation = deckTopAnchor.rotation;
        c.transform.localScale = Vector3.one;

        ForceBackOnly(c);
        SetSorting(c, animSortingOrder);

        Vector3 target = deckBottomAnchor ? deckBottomAnchor.position : deckTopAnchor.position;
        return c.transform.DOMove(target, time)
            .SetEase(Ease.OutCubic)
            .OnComplete(() =>
            {
                c.transform.DOScale(Vector3.one * 0.98f, 0.08f).SetEase(Ease.InCubic);
                ReturnToPool(c);
            });
    }

    GameObject TakeFromPool()
    {
        if (pool.Count == 0) return null;
        var go = pool[pool.Count - 1];
        pool.RemoveAt(pool.Count - 1);
        inUse.Add(go);
        go.SetActive(true);
        go.transform.DOKill(false);
        return go;
    }

    void ReturnToPool(GameObject go)
    {
        if (!go) return;
        go.transform.DOKill(false);
        go.SetActive(false);
        inUse.Remove(go);
        pool.Add(go);
    }

    void ForceBackOnly(GameObject go)
    {
        var cv = go.GetComponent<CardView>();
        if (cv)
        {
            if (backSprite && cv.backArt) cv.backArt.sprite = backSprite;
            cv.SetFaceUpInstant(false);
        }

        var sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr && backSprite) sr.sprite = backSprite;
    }

    void SetSorting(GameObject go, int order)
    {
        if (!go) return;

        var sg = go.GetComponent<SortingGroup>();
        if (!sg) sg = go.AddComponent<SortingGroup>();
        sg.sortingLayerName = sortingLayerName;
        sg.sortingOrder = order;

        var srs = go.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < srs.Length; i++)
            srs[i].sortingLayerName = sortingLayerName;
    }
}
