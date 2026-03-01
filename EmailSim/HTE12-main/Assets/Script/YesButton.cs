using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class YesButton : MonoBehaviour
{
    [Header("References")]
    public GameObject exitConfirmationPanel;  // The panel to close
    public bool pauseGameOnExit = true;        // If game was paused

    private Button yesButton;

    void Start()
    {
        // Get the button component
        yesButton = GetComponent<Button>();

        // Add listener to the button
        if (yesButton != null)
        {
            yesButton.onClick.AddListener(OnYesClick);
        }
    }

    public void OnYesClick()
    {
        Debug.Log("Yes button clicked - Exiting game...");

        // Resume time before exiting (just in case)
        if (pauseGameOnExit)
        {
            Time.timeScale = 1f;
        }

        // Close the confirmation panel if assigned
        if (exitConfirmationPanel != null)
        {
            exitConfirmationPanel.SetActive(false);
        }

        // Exit the game
#if UNITY_EDITOR
            // If in Unity Editor, stop play mode
            UnityEditor.EditorApplication.isPlaying = false;
#else
        // If in built game, quit application
        Application.Quit();
#endif
    }

    // Optional: You can also call this method from the Inspector
    public void ExitGame()
    {
        OnYesClick();
    }
}