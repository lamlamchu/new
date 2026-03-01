using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DesktopWindowController : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler, IPointerClickHandler
{
    [Header("Window Components")]
    public RectTransform windowRect;
    public CanvasGroup canvasGroup;
    public Image titleBar; // Drag area

    [Header("Resize Settings")]
    public float resizeHandleSize = 20f;
    public float minWidth = 200f;
    public float minHeight = 150f;
    public float maxWidth = 1920f;
    public float maxHeight = 1080f;
    public bool lockAspectRatio = false;
    public float aspectRatio = 1f;

    [Header("Resize Handles (Optional)")]
    public GameObject resizeHandleCorner; // Bottom-right corner handle
    public GameObject resizeHandleRight;
    public GameObject resizeHandleBottom;

    [Header("Window Behavior")]
    public bool bringToFrontOnClick = true;
    public bool snapToEdges = true;
    public float snapDistance = 20f;
    public float animationSpeed = 10f;

    // Private variables
    private Vector2 originalSize;
    private Vector2 originalPosition;
    private bool isDragging = false;
    private bool isResizing = false;
    private string resizeDirection = "";
    private Vector2 resizeStartMouse;
    private Vector2 resizeStartSize;
    private Vector2 resizeStartPosition;
    private Camera canvasCamera;
    private Canvas parentCanvas;

    // Static variable to track window order
    private static List<DesktopWindowController> allWindows = new List<DesktopWindowController>();
    private int currentSortOrder = 0;

    void Awake()
    {
        // Get components if not assigned
        if (windowRect == null)
            windowRect = GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (titleBar == null)
            titleBar = GetComponent<Image>(); // Assume the main image is the title bar

        // Find parent canvas
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null && parentCanvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            canvasCamera = parentCanvas.worldCamera;
        }

        // Store original size and position
        originalSize = windowRect.sizeDelta;
        originalPosition = windowRect.anchoredPosition;

        // Add to global window list
        if (!allWindows.Contains(this))
            allWindows.Add(this);
    }

    void OnDestroy()
    {
        // Remove from global window list
        if (allWindows.Contains(this))
            allWindows.Remove(this);
    }

    void Start()
    {
        // Setup resize handles if they exist
        SetupResizeHandles();
    }

    void Update()
    {
        // Handle edge snapping during drag
        if (isDragging && snapToEdges)
        {
            CheckEdgeSnapping();
        }

        // Handle window layering
        if (bringToFrontOnClick && Input.GetMouseButtonDown(0))
        {
            // Check if this window was clicked (handled in OnPointerClick)
        }
    }

    void SetupResizeHandles()
    {
        // If handles aren't assigned, create them
        if (resizeHandleCorner == null)
        {
            CreateResizeHandle("Corner Handle", new Vector2(1, -1), "Corner");
        }

        if (resizeHandleRight == null)
        {
            CreateResizeHandle("Right Handle", new Vector2(1, 0), "Right");
        }

        if (resizeHandleBottom == null)
        {
            CreateResizeHandle("Bottom Handle", new Vector2(0, -1), "Bottom");
        }
    }

    void CreateResizeHandle(string name, Vector2 anchor, string direction)
    {
        GameObject handle = new GameObject(name, typeof(Image));
        handle.transform.SetParent(transform, false);

        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.anchorMin = anchor;
        handleRect.anchorMax = anchor;
        handleRect.pivot = anchor;
        handleRect.sizeDelta = new Vector2(resizeHandleSize, resizeHandleSize);

        // Add resize handler component
        ResizeHandler handler = handle.AddComponent<ResizeHandler>();
        handler.Initialize(this, direction);

        // Make it semi-transparent
        Image handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(1, 1, 1, 0.1f);

        // Assign based on direction
        switch (direction)
        {
            case "Corner":
                resizeHandleCorner = handle;
                break;
            case "Right":
                resizeHandleRight = handle;
                break;
            case "Bottom":
                resizeHandleBottom = handle;
                break;
        }
    }

    #region Dragging Functions

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (titleBar != null && RectTransformUtility.RectangleContainsScreenPoint(titleBar.rectTransform, eventData.position, canvasCamera))
        {
            isDragging = true;
            canvasGroup.alpha = 0.8f;

            // Bring to front when starting drag
            BringToFront();

            // Store original position
            originalPosition = windowRect.anchoredPosition;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            Vector2 localPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentCanvas.transform as RectTransform,
                eventData.position,
                canvasCamera,
                out localPoint
            );

            windowRect.anchoredPosition = localPoint;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            isDragging = false;
            canvasGroup.alpha = 1f;
        }
    }

    #endregion

    #region Resizing Functions

    public void BeginResize(string direction, PointerEventData eventData)
    {
        isResizing = true;
        resizeDirection = direction;

        // Store starting values
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform,
            eventData.position,
            canvasCamera,
            out resizeStartMouse
        );

        resizeStartSize = windowRect.sizeDelta;
        resizeStartPosition = windowRect.anchoredPosition;

        // Bring to front when starting resize
        BringToFront();
    }

    public void OnResize(PointerEventData eventData)
    {
        if (!isResizing) return;

        Vector2 currentMouse;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform,
            eventData.position,
            canvasCamera,
            out currentMouse
        );

        Vector2 mouseDelta = currentMouse - resizeStartMouse;

        // Calculate new size based on direction
        Vector2 newSize = resizeStartSize;
        Vector2 newPosition = resizeStartPosition;

        switch (resizeDirection)
        {
            case "Right":
                newSize.x = Mathf.Clamp(resizeStartSize.x + mouseDelta.x, minWidth, maxWidth);
                break;

            case "Bottom":
                newSize.y = Mathf.Clamp(resizeStartSize.y - mouseDelta.y, minHeight, maxHeight);
                break;

            case "Corner":
                newSize.x = Mathf.Clamp(resizeStartSize.x + mouseDelta.x, minWidth, maxWidth);
                newSize.y = Mathf.Clamp(resizeStartSize.y - mouseDelta.y, minHeight, maxHeight);
                break;
        }

        // Apply aspect ratio if locked
        if (lockAspectRatio)
        {
            if (resizeDirection == "Right")
            {
                newSize.y = newSize.x / aspectRatio;
            }
            else if (resizeDirection == "Bottom")
            {
                newSize.x = newSize.y * aspectRatio;
            }
            else
            {
                float maxDelta = Mathf.Max(mouseDelta.x, -mouseDelta.y);
                newSize.x = Mathf.Clamp(resizeStartSize.x + maxDelta, minWidth, maxWidth);
                newSize.y = newSize.x / aspectRatio;
            }
        }

        // Apply new size
        windowRect.sizeDelta = newSize;

        // Adjust position if resizing from left or top
        if (resizeDirection == "Left" || resizeDirection == "Top" || resizeDirection == "Corner")
        {
            // This would need more complex logic for different pivots
        }
    }

    public void EndResize()
    {
        isResizing = false;
    }

    #endregion

    #region Window Layering

    public void OnPointerClick(PointerEventData eventData)
    {
        if (bringToFrontOnClick)
        {
            BringToFront();
        }
    }

    public void BringToFront()
    {
        // Find the highest sort order
        int highestOrder = 0;
        foreach (var window in allWindows)
        {
            Canvas windowCanvas = window.GetComponent<Canvas>();
            if (windowCanvas != null && window != this)
            {
                if (windowCanvas.sortingOrder > highestOrder)
                {
                    highestOrder = windowCanvas.sortingOrder;
                }
            }
        }

        // Set this window to highest order + 1
        Canvas thisCanvas = GetComponent<Canvas>();
        if (thisCanvas == null)
        {
            thisCanvas = gameObject.AddComponent<Canvas>();
        }

        thisCanvas.overrideSorting = true;
        thisCanvas.sortingOrder = highestOrder + 1;

        // Add a slight shadow or highlight effect
        if (canvasGroup != null)
        {
            StartCoroutine(HighlightWindow());
        }
    }

    IEnumerator HighlightWindow()
    {
        float targetAlpha = 1f;
        float startAlpha = canvasGroup.alpha;
        float duration = 0.2f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
    }

    #endregion

    #region Edge Snapping

    void CheckEdgeSnapping()
    {
        if (parentCanvas == null) return;

        RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
        Vector2 canvasSize = canvasRect.sizeDelta;
        Vector2 windowPos = windowRect.anchoredPosition;
        Vector2 windowSize = windowRect.sizeDelta;

        // Check left edge
        if (Mathf.Abs(windowPos.x - (-canvasSize.x / 2 + windowSize.x / 2)) < snapDistance)
        {
            windowPos.x = -canvasSize.x / 2 + windowSize.x / 2;
        }

        // Check right edge
        if (Mathf.Abs(windowPos.x - (canvasSize.x / 2 - windowSize.x / 2)) < snapDistance)
        {
            windowPos.x = canvasSize.x / 2 - windowSize.x / 2;
        }

        // Check top edge
        if (Mathf.Abs(windowPos.y - (canvasSize.y / 2 - windowSize.y / 2)) < snapDistance)
        {
            windowPos.y = canvasSize.y / 2 - windowSize.y / 2;
        }

        // Check bottom edge
        if (Mathf.Abs(windowPos.y - (-canvasSize.y / 2 + windowSize.y / 2)) < snapDistance)
        {
            windowPos.y = -canvasSize.y / 2 + windowSize.y / 2;
        }

        windowRect.anchoredPosition = windowPos;
    }

    #endregion

    #region Public Methods

    public void ResetWindow()
    {
        windowRect.sizeDelta = originalSize;
        windowRect.anchoredPosition = originalPosition;
    }

    public void SetWindowSize(Vector2 newSize)
    {
        newSize.x = Mathf.Clamp(newSize.x, minWidth, maxWidth);
        newSize.y = Mathf.Clamp(newSize.y, minHeight, maxHeight);
        windowRect.sizeDelta = newSize;
    }

    public void SetWindowPosition(Vector2 newPosition)
    {
        windowRect.anchoredPosition = newPosition;
    }

    #endregion
}