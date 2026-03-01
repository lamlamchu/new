using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class Like : MonoBehaviour, IPointerClickHandler
{
    [Header("Color Settings")]
    public Color clickColor = Color.blue;
    public bool preserveAlpha = true;

    private Image image;
    private Color originalColor;
    private bool isClicked = false;

    void Start()
    {
        image = GetComponent<Image>();
        if (image != null)
        {
            originalColor = image.color;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        ToggleColor();
    }

    void ToggleColor()
    {
        if (image == null) return;

        if (isClicked)
        {
            // Return to original
            image.color = originalColor;
            isClicked = false;
        }
        else
        {
            // Change to click color
            if (preserveAlpha)
            {
                // Keep original alpha
                Color newColor = clickColor;
                newColor.a = originalColor.a;
                image.color = newColor;
            }
            else
            {
                image.color = clickColor;
            }
            isClicked = true;
        }
    }

    // Public method to reset
    public void ResetToOriginal()
    {
        if (image == null) return;
        image.color = originalColor;
        isClicked = false;
    }
}