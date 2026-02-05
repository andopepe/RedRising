using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class HandManager : MonoBehaviour
{
    public GameObject CardPrefab;
    public Transform handTransform;
    public Transform deckTransform;

    public float fanSpread = 100f;
    public float radius = -300f;
    public float maxTiltAngle = 0f;
    public float animationDuration = 0.5f;
    public float stagger = 0.1f;
    public int startingHandSize = 5;
    public float cardWidth = 175f;
    public float overlapPercent = 0.01f;

    public List<GameObject> cardsInHand = new List<GameObject>();

    void Start()
    {
        for (int i = 0; i < startingHandSize; i++)
        {
            AddCardToHand();
        }
    }

    public void AddCardToHand()
    {
        GameObject newCard = Instantiate(
            CardPrefab,
            deckTransform ? deckTransform.position : handTransform.position,
            Quaternion.identity
        );
        newCard.transform.SetParent(handTransform);
        newCard.transform.localScale = Vector3.zero;

        cardsInHand.Add(newCard);

        // Add hover behavior dynamically
        if (newCard.GetComponent<CardHover>() == null)
        {
            newCard.AddComponent<CardHover>();
        }

        AnimateHand();
    }


public void AnimateHand()
{
    int count = cardsInHand.Count;
    if (count == 0) return;

    // 1) Screen width in world units (orthographic camera)
    Camera cam = Camera.main;
    float screenWorldWidth = Screen.width;

    // 2) Card width in world units (SpriteRenderer bounds are world space)
    float cardWorldWidth = cardWidth; 
    // If your cardWidth is not already set from bounds, use:
    // float cardWorldWidth = CardPrefab.GetComponent<SpriteRenderer>().bounds.size.x;

    // 3) Limit how wide the hand is allowed to be (do not use full screen)

    float handWorldWidthLimit = screenWorldWidth * 0.8f;

    // 4) Dynamic spacing in world units
    // Using count (not count - 1) gives a little padding as hand grows
    float spacingWorld = handWorldWidthLimit / count;

    // Cap spacing so cards do not spread too far apart when there are few
    float maxSpacingWorld = cardWorldWidth * 1.1f;
    if (spacingWorld > maxSpacingWorld) spacingWorld = maxSpacingWorld;

    // 5) Convert world spacing to local spacing because you use DOLocalMove
    // This assumes cards share the same parent (the hand container)
    Transform parent = cardsInHand[0].transform.parent;

    float parentScaleX = parent != null ? parent.lossyScale.x : 1f;
    if (Mathf.Approximately(parentScaleX, 0f)) parentScaleX = 1f;

    float spacingLocal = spacingWorld / parentScaleX;

    // 6) Center the hand in local space
    float totalLocalWidth = spacingLocal * (count - 1);
    float startX = -totalLocalWidth / 2f;

    float startAngle = -fanSpread / 2f;
    float angleStep = count > 1 ? fanSpread / (count - 1) : 0f;

    for (int i = 0; i < count; i++)
    {
        float angle = startAngle + angleStep * i;
        float rad = Mathf.Deg2Rad * angle;

        // Use centered dynamic spacing instead of i * (cardWidth * overlapPercent)
        float xPos = startX + spacingLocal * i;

        // Keep your existing fan based vertical offset
        float yPos = -Mathf.Cos(rad) * radius / 5f;
        float zPos = 0f;

        float tilt = (fanSpread != 0f) ? (angle / fanSpread) * maxTiltAngle : 0f;

        Vector3 targetPos = new Vector3(xPos, yPos, zPos);
        Quaternion targetRot = Quaternion.Euler(0, 0, tilt);

        GameObject card = cardsInHand[i];

        CardHover hover = card.GetComponent<CardHover>();
        if (hover != null)

        {
            hover.ResetHoverState();
        }

        card.transform.DOKill();

        int cardIndex = i;

        card.transform.DOLocalMove(targetPos, animationDuration)
            .SetEase(Ease.OutBack)
            .SetDelay(stagger * cardIndex);

        card.transform.DOLocalRotateQuaternion(targetRot, animationDuration)
            .SetEase(Ease.OutBack)
            .SetDelay(stagger * cardIndex);

        card.transform.DOScale(Vector3.one, animationDuration)
            .SetEase(Ease.OutBack)

            .SetDelay(stagger * cardIndex)
            .OnComplete(() =>
            {
                CardHover hoverComponent = card.GetComponent<CardHover>();
                if (hoverComponent != null)
                {
                    hoverComponent.originalLocalPosition = card.transform.localPosition;
                    hoverComponent.originalLocalRotation = card.transform.localRotation;
                }
            });
    }
}
}