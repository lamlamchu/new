using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class NoButton : MonoBehaviour
{
    [Header("References")]
    public GameObject exitConfirmationPanel;  // The panel to close
    public bool pauseGameOnExit = true;        // If game was paused

    public MonoBehaviour[] scriptsToReenable;  // Any scripts to re-enable after closing
    public GameObject[] gameObjectsToShow;     // Any gameobjects to show again

    private Button noButton;

    void Start()
    {
        // Get the button component
        noButton = GetComponent<Button>();

        // Add listener to the button
        if (noButton != null)
        {
            noButton.onClick.AddListener(OnNoClick);
        }
    }

    public void OnNoClick()
    {
        Debug.Log("No button clicked - Returning to game...");

        // Resume the game if it was paused
        if (pauseGameOnExit)
        {
            Time.timeScale = 1f;
        }

        // Re-enable any scripts that were disabled
        if (scriptsToReenable != null)
        {
            foreach (MonoBehaviour script in scriptsToReenable)
            {
                if (script != null)
                {
                    script.enabled = true;
                }
            }
        }


        // Close the confirmation panel
        if (exitConfirmationPanel != null)
        {
            exitConfirmationPanel.SetActive(false);
        }
    }

    public void CancelExit()
    {
        OnNoClick();
    }
}