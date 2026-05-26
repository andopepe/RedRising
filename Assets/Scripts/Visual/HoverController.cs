using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class HoverController : MonoBehaviour
{
    public Camera hoverCamera;
    public LayerMask hoverMask = ~0;
    public float hoverReacquireDelay = 0.05f;

    CardHoverTarget hovered;
    float lastChangeTime;

    void Awake()
    {
        if (!hoverCamera) hoverCamera = Camera.main;
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        if (!hoverCamera) hoverCamera = Camera.main;
        if (!hoverCamera) return;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return;
        Vector2 mousePos = Mouse.current.position.ReadValue();
#else
        Vector2 mousePos = Input.mousePosition;
#endif

        CardHoverTarget hit = RaycastTopTarget(mousePos);

        if (hit != hovered && Time.time - lastChangeTime < hoverReacquireDelay)
            return;

        if (hit == hovered)
            return;

        if (hovered) hovered.EndHover();
        hovered = hit;
        if (hovered) hovered.BeginHover();

        lastChangeTime = Time.time;
    }

    void OnDisable()
    {
        if (hovered)
        {
            hovered.EndHover();
            hovered = null;
        }
    }

    CardHoverTarget RaycastTopTarget(Vector2 mousePos)
    {
        Ray ray = hoverCamera.ScreenPointToRay(mousePos);
        RaycastHit[] hits = Physics.RaycastAll(ray, 500f, hoverMask);

        CardHoverTarget best = null;
        int bestOrder = int.MinValue;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            var t = hits[i].collider.GetComponentInParent<CardHoverTarget>();
            if (!t) continue;
            if (!t.CanHover) continue;

            int order = t.SortingOrder;

            if (order > bestOrder || (order == bestOrder && hits[i].distance < bestDistance))
            {
                best = t;
                bestOrder = order;
                bestDistance = hits[i].distance;
            }
        }

        return best;
    }
}
