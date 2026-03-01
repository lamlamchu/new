using UnityEngine;
using UnityEngine.EventSystems;

public class ResizeHandler : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
{
    private DesktopWindowController windowController;
    private string resizeDirection;

    public void Initialize(DesktopWindowController controller, string direction)
    {
        windowController = controller;
        resizeDirection = direction;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (windowController != null)
        {
            windowController.BeginResize(resizeDirection, eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (windowController != null)
        {
            windowController.OnResize(eventData);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (windowController != null)
        {
            windowController.EndResize();
        }
    }
}