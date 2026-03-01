using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ExitButton : MonoBehaviour
{
    [Header("References")]
    public GameObject exitConfirmationPanel;  // The panel to show
    public bool pauseGameOnExit = true;        // Whether to pause game

    [Header("Optional References")]
    public MonoBehaviour[] scriptsToDisable;   // Any scripts to disable while panel is showing
    public GameObject[] gameObjectsToHide;     // Any gameobjects to hide while panel is showing

    private Button exitButton;

    void Start()
    {
        // Get the button component
        exitButton = GetComponent<Button>();

        // Add listener to the button
        if (exitButton != null)
        {
            exitButton.onClick.AddListener(OnExitClick);
        }

        // Make sure panel is hidden at start
        if (exitConfirmationPanel != null)
        {
            exitConfirmationPanel.SetActive(false);
        }
    }

    public void OnExitClick()
    {
        Debug.Log("Exit button clicked - Showing confirmation...");

        // Show the confirmation panel
        if (exitConfirmationPanel != null)
        {
            exitConfirmationPanel.SetActive(true);
        }

        // Optional: Pause the game
        if (pauseGameOnExit)
        {
            Time.timeScale = 0f;
        }

        // Disable any scripts
        if (scriptsToDisable != null)
        {
            foreach (MonoBehaviour script in scriptsToDisable)
            {
                if (script != null)
                {
                    script.enabled = false;
                }
            }
        }

        // Hide any gameobjects
        if (gameObjectsToHide != null)
        {
            foreach (GameObject obj in gameObjectsToHide)
            {
                if (obj != null)
                {
                    obj.SetActive(false);
                }
            }
        }
    }
}