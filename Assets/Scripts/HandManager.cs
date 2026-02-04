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
    public float maxTiltAngle = 30f;
    public float animationDuration = 0.5f;
    public float stagger = 0.1f;
    public int startingHandSize = 5;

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

        float startAngle = -fanSpread / 2f;
        float angleStep = count > 1 ? fanSpread / (count - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + angleStep * i;
            float rad = Mathf.Deg2Rad * angle;

            float xPos = Mathf.Sin(rad) * radius;
            float yPos = -Mathf.Cos(rad) * radius / 5f;
            float zPos = 0f;

            float tilt = (angle / fanSpread) * maxTiltAngle;

            Vector3 targetPos = new Vector3(xPos, yPos, zPos);
            Quaternion targetRot = Quaternion.Euler(0, 0, tilt);

            GameObject card = cardsInHand[i];
            
            // Reset hover state before animating
            CardHover hover = card.GetComponent<CardHover>();
            if (hover != null)
            {
                hover.ResetHoverState();
            }

            card.transform.DOKill();
            
            // Capture index in a local variable for the closure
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
                        .OnComplete(() => {
                            // Store original positions in LOCAL space AFTER animation completes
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