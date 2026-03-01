using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WindowManager : MonoBehaviour
{
    [Header("Desktop Settings")]
    public RectTransform desktopArea;
    public bool preventWindowOverlap = false;
    public float tileWindowSpacing = 10f;

    private List<DesktopWindowController> windows = new List<DesktopWindowController>();

    public void RegisterWindow(DesktopWindowController window)
    {
        if (!windows.Contains(window))
        {
            windows.Add(window);
        }
    }

    public void UnregisterWindow(DesktopWindowController window)
    {
        if (windows.Contains(window))
        {
            windows.Remove(window);
        }
    }

    public void TileWindows()
    {
        if (windows.Count == 0) return;

        int columns = Mathf.CeilToInt(Mathf.Sqrt(windows.Count));
        int rows = Mathf.CeilToInt((float)windows.Count / columns);

        float availableWidth = desktopArea.rect.width - (tileWindowSpacing * (columns + 1));
        float availableHeight = desktopArea.rect.height - (tileWindowSpacing * (rows + 1));

        float windowWidth = availableWidth / columns;
        float windowHeight = availableHeight / rows;

        for (int i = 0; i < windows.Count; i++)
        {
            int row = i / columns;
            int col = i % columns;

            float xPos = desktopArea.rect.xMin + tileWindowSpacing + (col * (windowWidth + tileWindowSpacing)) + windowWidth / 2;
            float yPos = desktopArea.rect.yMax - tileWindowSpacing - (row * (windowHeight + tileWindowSpacing)) - windowHeight / 2;

            windows[i].SetWindowSize(new Vector2(windowWidth, windowHeight));
            windows[i].SetWindowPosition(new Vector2(xPos, yPos));
        }
    }

    public void CascadeWindows()
    {
        float offset = 30f;
        Vector2 startPosition = Vector2.zero;

        for (int i = 0; i < windows.Count; i++)
        {
            windows[i].SetWindowPosition(startPosition + new Vector2(i * offset, -i * offset));
            windows[i].BringToFront();
        }
    }

    public void MinimizeAllWindows()
    {
        // This would need integration with your TabController
        foreach (var window in windows)
        {
            window.gameObject.SetActive(false);
        }
    }

    public void RestoreAllWindows()
    {
        foreach (var window in windows)
        {
            window.gameObject.SetActive(true);
        }
    }
}