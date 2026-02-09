using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Rendering; // Required for SortingGroup

public class DeckManager : MonoBehaviour
{
    [Header("Deck Data")]
    public List<CardDefinition> startingCards;
    private List<CardDefinition> drawPile = new();

    [Header("Visual Settings")]
    public GameObject cardPrefab;
    public Transform deckSpawnPoint;
    public float yOffset = 0.02f;         
    public float cardScale = 0.2f;

    [Header("Rendering Fixes")]
    // FIX 1: Rotates cards 90 degrees on X so they lie flat on the table
    public Vector3 deckRotation = new Vector3(90, 0, 0); 
    // FIX 2: Force this layer name (Make sure you add this layer in Unity!)
    public string sortingLayerName = "Default"; 

    private List<GameObject> deckStack = new();

    void Awake()
    {
        if (startingCards == null || startingCards.Count == 0) return;
        drawPile = new List<CardDefinition>(startingCards);
        Shuffle(drawPile);
    }

    void Start()
    {
        if (drawPile.Count > 0) CreateDeckVisualStack();
    }

    public CardView DrawCard(Transform handParent, Vector3 targetPos)
    {
        if (drawPile.Count == 0) return null;

        CardDefinition def = drawPile[0];
        drawPile.RemoveAt(0);

        // Instantiate at deck position with the DECK'S rotation
        GameObject cardObj = Instantiate(
            cardPrefab, 
            deckSpawnPoint.position, 
            Quaternion.Euler(deckRotation), // Matches the flat stack
            handParent
        );
        
        cardObj.transform.localScale = Vector3.one * cardScale;

        CardView view = cardObj.GetComponent<CardView>();
        view.Bind(def);
        
        // Ensure the card is Face Down initially
        view.isFaceUp = false;
        // Rotate the view's internal container to face down (180 Y)
        // Note: The PARENT object handles the "Flat on table" rotation (90 X)
        // The CHILD/View handles the "Face Up/Down" rotation (0/180 Y)
        view.transform.localRotation = Quaternion.Euler(0, 180, 0);

        // FIX: Set SortingGroup to a high value so it flies OVER the deck
        if (view.sortingGroup != null)
        {
            view.sortingGroup.sortingLayerName = sortingLayerName;
            view.sortingGroup.sortingOrder = 1000; 
        }

        // Animate
        // 1. Move to hand
        view.transform.DOMove(new Vector3(targetPos.x, targetPos.y, targetPos.z), 0.5f)
            .SetEase(Ease.OutCubic);
            
        // 2. Rotate to face the camera (assuming hand is vertical/angled)
        // Change this vector if your hand holds cards differently!
        view.transform.DORotate(Vector3.zero, 0.4f) 
            .SetDelay(0.1f);

        // 3. Flip Face Up halfway through
        DOVirtual.DelayedCall(0.25f, () => view.Flip(true, 0.3f));

        // Visual cleanup of the static stack
        if (deckStack.Count > 0)
        {
            GameObject topCard = deckStack[deckStack.Count - 1];
            deckStack.RemoveAt(deckStack.Count - 1);
            Destroy(topCard);
        }

        return view;
    }

    private void Shuffle(List<CardDefinition> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rand = Random.Range(i, list.Count);
            (list[i], list[rand]) = (list[rand], list[i]);
        }
    }

    private void CreateDeckVisualStack()
    {
        // Clear old stack
        foreach(var c in deckStack) 
        {
            if (c != null) Destroy(c);
        }
        deckStack.Clear();

        for (int i = 0; i < drawPile.Count; i++)
        {
            CardDefinition def = drawPile[i];

            // SAFETY CHECK: Skip empty slots in the list
            if (def == null) 
            {
                Debug.LogWarning($"DeckManager: Card at index {i} is null! Check 'Starting Cards' in Inspector.");
                continue;
            }

            // Calculate position
            Vector3 pos = deckSpawnPoint.position + new Vector3(0, i * yOffset, 0);

            // Instantiate
            GameObject cardObj = Instantiate(
                cardPrefab, 
                pos, 
                Quaternion.Euler(deckRotation), 
                deckSpawnPoint
            );

            cardObj.transform.localScale = Vector3.one * cardScale;
            
            CardView cv = cardObj.GetComponent<CardView>();
            
            // This is where it was crashing before. Now we know def is safe.
            cv.Bind(def);
            
            // Ensure Face Down
            cv.isFaceUp = false;
            cv.transform.localRotation = Quaternion.Euler(0, 180, 0);

            // Sorting Layers
            if (cv.sortingGroup != null)
            {
                // Ensure this string matches a layer in Project Settings > Tags and Layers
                cv.sortingGroup.sortingLayerName = sortingLayerName; 
                cv.sortingGroup.sortingOrder = i;
            }

            deckStack.Add(cardObj);
        }
    }
}