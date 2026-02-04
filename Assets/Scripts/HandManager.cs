using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class HandManager : MonoBehaviour
{  
    public GameObject CardPrefab; // Assign card prefab in inspector
    public Transform handTransform; // Root of hand position
    public Transform deckTransform; // Optional: where cards start from

    public float fanSpread = 30f;   // Total angle spread for hand
    public float radius = 200f;     // Distance from hand center
    public float animationDuration = 2.0f;
    public float stagger = 0.1f;    // Delay between cards
    public int startingHandSize = 5;

    public List<GameObject> cardsInHand = new List<GameObject>();

    void Start()
    {
        // Example: add 5 cards
        for (int i = 0; i < startingHandSize; i++)
        {
            AddCardToHand();
        }
    }

    public void AddCardToHand()
    {
        // Instantiate the card at deck position or hand center
        GameObject newCard = Instantiate(CardPrefab, deckTransform ? deckTransform.position : handTransform.position, Quaternion.identity);
        newCard.transform.SetParent(handTransform);

        // Optional: start with small scale for "dealing in" effect
        newCard.transform.localScale = Vector3.zero;

        // Add to list
        cardsInHand.Add(newCard);

        // Animate hand spread after adding the new card
        AnimateHand();
    }

    public void AnimateHand()
    {
        int count = cardsInHand.Count;
        float angleStep = count > 1 ? fanSpread / (count - 1) : 0;
        float startAngle = -fanSpread / 2;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + angleStep * i;

            // Position along an arc
            Vector3 targetPos = new Vector3(
                Mathf.Sin(Mathf.Deg2Rad * angle) * radius,
                -Mathf.Cos(Mathf.Deg2Rad * angle) * radius,
                0
            );

            // Rotation for fan effect
            Quaternion targetRot = Quaternion.Euler(0, 0, angle);

            // Animate position, rotation, scale with DOTween
            cardsInHand[i].transform.DOLocalMove(targetPos, animationDuration).SetEase(Ease.OutBack).SetDelay(stagger * i);
            cardsInHand[i].transform.DOLocalRotateQuaternion(targetRot, animationDuration).SetEase(Ease.OutBack).SetDelay(stagger * i);
            cardsInHand[i].transform.DOScale(Vector3.one, animationDuration).SetEase(Ease.OutBack).SetDelay(stagger * i);
        }
    }
}

