using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Rendering;
using Alchemy.Inspector;

[ExecuteAlways]
public class HandManager : MonoBehaviour
{
    [Header("References")]
    public Transform handRoot;
    public Transform deckRoot;
    public GameObject cardPrefab;

    [Header("Hand Feel")]
    public float cardSpacing = 1.6f;
    public float maxHandWidth = 16f;
    public float arcHeight = 1.2f;
    public float maxFanAngle = 18f;
    public float centerTilt = 0f;

    [Header("Animation")]
    public float moveTime = 0.18f;
    public float rotateTime = 0.18f;
    public float scaleTime = 0.18f;
    public float dealStagger = 0.03f;
    public Ease easeMove = Ease.OutCubic;
    public Ease easeRotate = Ease.OutCubic;
    public Ease easeScale = Ease.OutBack;

    [Header("Sorting")]
    public int sortingBase = 100;

    [Header("Editor Testing")]
    public bool editorPreviewLayout = true;
    public int editorPopulateCount = 5;

    readonly List<GameObject> cards = new();

    void OnEnable()
    {
        if (!handRoot) handRoot = transform;

        RebuildListFromChildren();

#if UNITY_EDITOR
        if (!Application.isPlaying && editorPreviewLayout)
            Layout(false);
#endif
    }

    void Update()
    {
        if (!Application.isPlaying)
        {
#if UNITY_EDITOR
            if (editorPreviewLayout)
                Layout(false);
#endif
        }
    }

    [ContextMenu("Deal One")]
    public void DealOne()
    {
        AddCard();
    }

    public GameObject AddCard()
    {
        if (!handRoot) handRoot = transform;
        if (!cardPrefab) return null;

        Vector3 spawnPos = deckRoot ? deckRoot.position : handRoot.position;

        GameObject go;

        if (Application.isPlaying)
        {
            go = Instantiate(cardPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
#if UNITY_EDITOR
            go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(cardPrefab);
            go.transform.position = spawnPos;
            go.transform.rotation = Quaternion.identity;
#else
            go = Instantiate(cardPrefab, spawnPos, Quaternion.identity);
#endif
        }

        go.transform.SetParent(handRoot, true);

        var sg = go.GetComponent<SortingGroup>();
        if (!sg) sg = go.AddComponent<SortingGroup>();

        var ht = go.GetComponent<CardHoverTarget>();
        if (!ht) ht = go.AddComponent<CardHoverTarget>();

        var hb = go.GetComponent<CardHoverBehaviour>();
        if (!hb) hb = go.AddComponent<CardHoverBehaviour>();
        hb.mode = CardHoverMode.Player;

        if (Application.isPlaying)
            go.transform.localScale = Vector3.zero;
        else
            go.transform.localScale = Vector3.one;

        cards.Add(go);

        var view = go.GetComponent<CardView>();
        if (view && Application.isPlaying)
            view.SetFaceUpInstant(true);

        Layout(Application.isPlaying);
        return go;
    }

    public void RemoveCard(GameObject card)
    {
        if (!card) return;

        cards.Remove(card);

        if (Application.isPlaying) Destroy(card);
        else DestroyImmediate(card);

        Layout(Application.isPlaying);
    }

    public void Layout(bool animated)
    {
        RebuildListFromChildrenIfNeeded();

        int n = cards.Count;
        if (n == 0) return;

        float width = Mathf.Min(maxHandWidth, Mathf.Max(0f, (n - 1) * cardSpacing));
        float half = width * 0.5f;

        for (int i = 0; i < n; i++)
        {
            GameObject go = cards[i];
            if (!go) continue;

            float t = (n == 1) ? 0.5f : (float)i / (n - 1);
            float x = Mathf.Lerp(-half, half, t);

            float u = (t - 0.5f) * 2f;
            float y = -Mathf.Abs(u) * Mathf.Abs(u) * arcHeight;

            float angle = Mathf.Lerp(-maxFanAngle, maxFanAngle, t) + centerTilt;

            Vector3 targetPos = new Vector3(x, y, 0f);
            Quaternion targetRot = Quaternion.Euler(0f, 0f, angle);

            var sg = go.GetComponent<SortingGroup>();
            int order = sortingBase + i;
            if (sg) sg.sortingOrder = order;

            var hb = go.GetComponent<CardHoverBehaviour>();
            if (hb) hb.SetBaseline(targetPos, targetRot, Vector3.one, order);

            Transform tr = go.transform;

            if (animated && Application.isPlaying)
            {
                float delay = i * dealStagger;

                tr.DOKill(false);

                tr.DOLocalMove(targetPos, moveTime).SetDelay(delay).SetEase(easeMove);
                tr.DOLocalRotateQuaternion(targetRot, rotateTime).SetDelay(delay).SetEase(easeRotate);
                tr.DOScale(Vector3.one, scaleTime).SetDelay(delay).SetEase(easeScale);
            }
            else
            {
                if (Application.isPlaying)
                    tr.DOKill(false);

                tr.localPosition = targetPos;
                tr.localRotation = targetRot;
                tr.localScale = Vector3.one;
            }
        }
    }

    void RebuildListFromChildrenIfNeeded()
    {
        for (int i = cards.Count - 1; i >= 0; i--)
        {
            if (cards[i] == null) cards.RemoveAt(i);
        }

        if (cards.Count == 0)
            RebuildListFromChildren();
    }

    void RebuildListFromChildren()
    {
        cards.Clear();
        if (!handRoot) return;

        for (int i = 0; i < handRoot.childCount; i++)
        {
            var child = handRoot.GetChild(i).gameObject;
            if (child.GetComponent<CardView>())
                cards.Add(child);

            var sg = child.GetComponent<SortingGroup>();
            if (!sg) child.AddComponent<SortingGroup>();

            if (!child.GetComponent<CardHoverTarget>()) child.AddComponent<CardHoverTarget>();

            var hb = child.GetComponent<CardHoverBehaviour>();
            if (!hb) hb = child.AddComponent<CardHoverBehaviour>();
            hb.mode = CardHoverMode.Player;
        }
    }

#if UNITY_EDITOR
    [Button]
    [LabelText("Editor Populate")]
    void EditorPopulate()
    {
        if (Application.isPlaying) return;

        EditorClear();
        for (int i = 0; i < editorPopulateCount; i++)
            AddCard();

        Layout(false);
        UnityEditor.SceneView.RepaintAll();
    }

    [Button]
    [LabelText("Editor Clear")]
    void EditorClear()
    {
        if (Application.isPlaying) return;

        if (!handRoot) handRoot = transform;

        for (int i = handRoot.childCount - 1; i >= 0; i--)
            DestroyImmediate(handRoot.GetChild(i).gameObject);

        cards.Clear();

        UnityEditor.SceneView.RepaintAll();
    }
#endif
}
