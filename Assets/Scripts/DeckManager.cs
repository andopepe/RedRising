using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Rendering;

public class DeckManager : MonoBehaviour
{
    [Header("Deck Data")]
    public List<CardDefinition> startingCards;

    readonly List<CardDefinition> drawPile = new();

    [Header("Visuals")]
    public DeckVisualController visuals;

    [Header("Dealing Prefab")]
    public GameObject dealCardPrefab;

    [Header("Spawn")]
    public Transform deckSpawnPoint;
    public Vector3 deckRotation = new Vector3(90f, 0f, 0f);
    public float dealCardScale = 0.2f;

    [Header("Sorting")]
    public string sortingLayerName = "Default";
    public int dealingSortingOrder = 2000;

    [Header("Deal Animation")]
    public float moveTime = 0.5f;
    public float rotateTime = 0.4f;
    public float flipDelay = 0.25f;

    void Awake()
    {
        BuildRuntimePile();

        if (visuals)
            visuals.SetDeckCountVisual(drawPile.Count);
    }

    void BuildRuntimePile()
    {
        drawPile.Clear();
        if (startingCards == null) return;

        for (int i = 0; i < startingCards.Count; i++)
        {
            if (startingCards[i] != null)
                drawPile.Add(startingCards[i]);
        }

        Shuffle(drawPile);
    }

    public int Count => drawPile.Count;

    public void ShuffleDeckWithAnimation()
    {
        if (!visuals)
        {
            Shuffle(drawPile);
            return;
        }

        visuals.PlayShuffleBacksOnly(() =>
        {
            Shuffle(drawPile);
        });
    }

    public void PutOnTop(CardDefinition def, Vector3 fromWorldPos)
    {
        if (def == null) return;

        drawPile.Insert(0, def);

        if (visuals)
        {
            visuals.PlayAddToTop(fromWorldPos);
            visuals.SetDeckCountVisual(drawPile.Count);
        }
    }

    public void PutOnBottom(CardDefinition def, Vector3 fromWorldPos)
    {
        if (def == null) return;

        drawPile.Add(def);

        if (visuals)
        {
            visuals.PlayAddToBottom(fromWorldPos);
            visuals.SetDeckCountVisual(drawPile.Count);
        }
    }

    public CardView DrawCard(Transform handParent, Vector3 worldTargetPos, Quaternion worldTargetRot)
    {
        if (drawPile.Count == 0) return null;
        if (!dealCardPrefab) return null;

        CardDefinition def = drawPile[0];
        drawPile.RemoveAt(0);

        if (visuals)
            visuals.SetDeckCountVisual(drawPile.Count);

        Vector3 spawnPos = deckSpawnPoint ? deckSpawnPoint.position : transform.position;
        Quaternion spawnRot = Quaternion.Euler(deckRotation);

        GameObject cardObj = Instantiate(dealCardPrefab, spawnPos, spawnRot, handParent);
        cardObj.transform.localScale = Vector3.one * dealCardScale;

        CardView view = cardObj.GetComponent<CardView>();
        if (!view)
        {
            Debug.LogError("DeckManager: dealCardPrefab is missing CardView.");
            Destroy(cardObj);
            return null;
        }

        view.Bind(def);
        view.SetFaceUpInstant(false);

        SortingGroup sg = cardObj.GetComponent<SortingGroup>();
        if (!sg) sg = cardObj.AddComponent<SortingGroup>();
        sg.sortingLayerName = sortingLayerName;
        sg.sortingOrder = dealingSortingOrder;

        cardObj.transform.DOMove(worldTargetPos, moveTime).SetEase(Ease.OutCubic);

        cardObj.transform.DORotateQuaternion(worldTargetRot, rotateTime)
            .SetDelay(0.1f)
            .SetEase(Ease.OutCubic);

        DOVirtual.DelayedCall(flipDelay, () =>
        {
            if (view != null) view.SetFaceUp(true);
        });

        return view;
    }

    static void Shuffle(List<CardDefinition> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rand = Random.Range(i, list.Count);
            (list[i], list[rand]) = (list[rand], list[i]);
        }
    }
}
