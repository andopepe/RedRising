using UnityEngine;

public class CardHoverTarget : MonoBehaviour
{
    CardHoverBehaviour hoverBehaviour;

    void Awake()
    {
        hoverBehaviour = GetComponent<CardHoverBehaviour>();
    }

    public int SortingOrder
    {
        get
        {
            var sg = GetComponent<UnityEngine.Rendering.SortingGroup>();
            return sg ? sg.sortingOrder : 0;
        }
    }

    public bool CanHover
    {
        get
        {
            if (!hoverBehaviour) hoverBehaviour = GetComponent<CardHoverBehaviour>();
            if (!hoverBehaviour || !hoverBehaviour.enabled) return false;

            if (hoverBehaviour.mode == CardHoverMode.Enemy)
            {
                var view = GetComponent<CardView>();
                if (view && !view.faceUp) return false;
            }

            return true;
        }
    }

    public void BeginHover()
    {
        if (!hoverBehaviour) hoverBehaviour = GetComponent<CardHoverBehaviour>();
        if (hoverBehaviour) hoverBehaviour.BeginHover();
    }

    public void EndHover()
    {
        if (!hoverBehaviour) hoverBehaviour = GetComponent<CardHoverBehaviour>();
        if (hoverBehaviour) hoverBehaviour.EndHover();
    }
}
