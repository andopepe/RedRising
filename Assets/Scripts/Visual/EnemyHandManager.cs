using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Rendering;
using Alchemy.Inspector;

[ExecuteAlways]
public class EnemyHandManager : MonoBehaviour
{
    [Header("References")]
    public Transform handRoot;
    public GameObject cardPrefab;

    [Header("Enemy Hover Preview")]
    public Transform previewAnchor;
    public Transform lookAtTarget;

    [Header("Hand Feel")]
    public float cardSpacing = 1.3f;
    public float maxHandWidth = 14f;
    public float arcHeight = 0.9f;
    public float maxFanAngle = 12f;
    public float centerTilt = 0f;

    [Header("Enemy Orientation")]
    public float zRotationOffset = 180f;
    public bool arcBendsUp = true;

    [Header("Animation")]
    public float moveTime = 0.18f;
    public float rotateTime = 0.18f;
    public float scaleTime = 0.18f;
    public float dealStagger = 0.03f;
    public Ease easeMove = Ease.OutCubic;
    public Ease easeRotate = Ease.OutCubic;
    public Ease easeScale = Ease.OutBack;

    [Header("Sorting")]
    public int sortingBase = 200;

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

    void Start()
    {
        if (!lookAtTarget && Camera.main) lookAtTarget = Camera.main.transform;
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

    public GameObject AddEnemyCard(CardDefinition def)
    {
        return AddEnemyCard(def, false);
    }

    public GameObject AddEnemyCard(CardDefinition def, bool revealed)
    {
        if (!handRoot) handRoot = transform;
        if (!cardPrefab) return null;

        GameObject go;

        if (Application.isPlaying)
        {
            go = Instantiate(cardPrefab, handRoot.position, Quaternion.identity);
        }
        else
        {
#if UNITY_EDITOR
            go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(cardPrefab);
            go.transform.position = handRoot.position;
            go.transform.rotation = Quaternion.identity;
#else
            go = Instantiate(cardPrefab, handRoot.position, Quaternion.identity);
#endif
        }

        go.transform.SetParent(handRoot, true);

        var sg = go.GetComponent<SortingGroup>();
        if (!sg) sg = go.AddComponent<SortingGroup>();

        if (!go.GetComponent<CardHoverTarget>()) go.AddComponent<CardHoverTarget>();

        var hb = go.GetComponent<CardHoverBehaviour>();
        if (!hb) hb = go.AddComponent<CardHoverBehaviour>();
        hb.mode = CardHoverMode.Enemy;
        hb.previewAnchor = previewAnchor;
        hb.lookAtTarget = lookAtTarget;

        var view = go.GetComponent<CardView>();
        if (!view) view = go.AddComponent<CardView>();

        if (def != null)
            view.Bind(def);

        view.SetFaceUpInstant(revealed);

        if (Application.isPlaying)
            go.transform.localScale = Vector3.zero;
        else
            go.transform.localScale = Vector3.one;

        cards.Add(go);

        Layout(Application.isPlaying);
        return go;
    }

    public void SetRevealed(GameObject card, bool revealed)
    {
        if (!card) return;
        var view = card.GetComponent<CardView>();
        if (!view) return;

        view.SetFaceUpInstant(revealed);
    }

    public void RemoveEnemyCard(GameObject card)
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
            float yCurve = Mathf.Abs(u) * Mathf.Abs(u) * arcHeight;
            if (!arcBendsUp) yCurve = -yCurve;

            float zAngle = Mathf.Lerp(-maxFanAngle, maxFanAngle, t) + centerTilt + zRotationOffset;

            Vector3 targetPos = new Vector3(x, yCurve, 0f);
            Quaternion targetRot = Quaternion.Euler(0f, 0f, zAngle);

            var sg = go.GetComponent<SortingGroup>();
            int order = sortingBase + i;
            if (sg) sg.sortingOrder = order;

            var hb = go.GetComponent<CardHoverBehaviour>();
            if (hb)
            {
                hb.mode = CardHoverMode.Enemy;
                hb.previewAnchor = previewAnchor;
                hb.lookAtTarget = lookAtTarget;
                hb.SetBaseline(targetPos, targetRot, Vector3.one, order);
            }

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
            hb.mode = CardHoverMode.Enemy;
            hb.previewAnchor = previewAnchor;
            hb.lookAtTarget = lookAtTarget;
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
            AddEnemyCard(null, false);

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
