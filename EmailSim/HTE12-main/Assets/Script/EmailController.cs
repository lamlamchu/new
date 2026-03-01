using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;
using System;

public class EmailController : MonoBehaviour
{
    [Header("API Client")]
    [SerializeField] private EmailApiClient apiClient;

    [Header("Email UI")]
    [SerializeField] private GameObject emailPrefab;
    [SerializeField] private Transform emailContainer;

    [Header("Stats UI")]
    [SerializeField] private TextMeshProUGUI statsText;
    [SerializeField] private TextMeshProUGUI progressText;

    [Header("Warning UI")]
    [SerializeField] private GameObject warningPanel;
    [SerializeField] private TextMeshProUGUI warningMessageText;

    [Header("Loading")]
    [SerializeField] private GameObject loadingIndicator;

    private List<EmailModelDto> currentEmails = new List<EmailModelDto>();

    void Start()
    {
        Debug.Log("=== EmailController Start ===");

        // Fix CS0618: FindObjectOfType is obsolete
        if (apiClient == null)
        {
#if UNITY_2023_1_OR_NEWER
        apiClient = FindFirstObjectByType<EmailApiClient>();
#else
            apiClient = FindObjectOfType<EmailApiClient>();
#endif

            if (apiClient != null)
                Debug.Log($"Found EmailApiClient: {apiClient.name}");
            else
                Debug.LogError(" Could not find EmailApiClient in scene!");
        }

        // Check base URL
        if (apiClient != null)
        {
            Debug.Log($" API Base URL: {apiClient.baseUrl}");
        }

        // Load initial data
        RefreshAllData();
    }

    public void RefreshAllData()
    {
        LoadStats();
        LoadPendingEmails();
    }

    public void LoadStats()
    {
        if (apiClient == null)
        {
            Debug.LogError(" apiClient is null");
            return;
        }

        ShowLoading(true);

        apiClient.GetStats(
            onSuccess: stats => {
                ShowLoading(false);
                UpdateStatsUI(stats);
            },
            onError: error => {
                ShowLoading(false);
                Debug.LogError($"Failed to load stats: {error}");
                if (statsText != null)
                    statsText.text = "Failed to load stats";
            }
        );
    }

    public void LoadPendingEmails()
    {
        Debug.Log("=== LoadPendingEmails Called ===");

        if (apiClient == null)
        {
            Debug.LogError(" apiClient is null! Cannot load emails.");
            return;
        }

        Debug.Log($" apiClient exists. Base URL: {apiClient.baseUrl}");

        ShowLoading(true);

        // Clear existing emails
        int childCount = emailContainer.childCount;
        Debug.Log($"Clearing {childCount} existing emails");

        foreach (Transform child in emailContainer)
        {
            Destroy(child.gameObject);
        }
        currentEmails.Clear();

        Debug.Log("Calling apiClient.GetPendingEmails...");

        apiClient.GetPendingEmails(
            onSuccess: emails => {
                Debug.Log($" SUCCESS: Received {emails?.Length ?? 0} emails from API");

                ShowLoading(false);

                if (emails == null || emails.Length == 0)
                {
                    Debug.LogWarning(" No emails received (array is null or empty)");
                    return;
                }

                currentEmails = new List<EmailModelDto>(emails);
                Debug.Log($"Processing {emails.Length} emails...");

                foreach (var email in emails)
                {
                    Debug.Log($"Creating email item: {email?.subject ?? "NO SUBJECT"}");
                    CreateEmailItem(email);
                }

                Debug.Log($" Loaded {emails.Length} emails");
            },
            onError: error => {
                Debug.LogError($"ERROR: Failed to load emails: {error}");
                ShowLoading(false);
            }
        );
    }

    // Fix CS1061: Missing properties in EmailModelDto
    private void CreateEmailItem(EmailModelDto email)
    {
        if (emailPrefab == null || emailContainer == null) return;

        // Instantiate email prefab
        GameObject emailItem = Instantiate(emailPrefab, emailContainer);

        // Safe ID access
        string emailId = !string.IsNullOrEmpty(email.id) ? email.id : Guid.NewGuid().ToString();
        emailItem.name = $"Email_{emailId}";

        // Set email content
        TextMeshProUGUI[] textComponents = emailItem.GetComponentsInChildren<TextMeshProUGUI>();
        foreach (var text in textComponents)
        {
            string objName = text.gameObject.name.ToLower();

            if (objName.Contains("sender"))
                text.text = email.sender ?? "Unknown Sender";
            else if (objName.Contains("receiver") || objName.Contains("to"))
                text.text = email.receiver ?? "Unknown Receiver";
            else if (objName.Contains("subject"))
                text.text = email.subject ?? "No Subject";
            else if (objName.Contains("content"))
            {
                string content = email.content ?? "No Content";
                text.text = content.Length > 50 ? content.Substring(0, 50) + "..." : content;
            }
        }

        // Visual hint for phishing emails
        if (email.isPhishing)
        {
            Image bgImage = emailItem.GetComponent<Image>();
            if (bgImage != null)
            {
                Color color = bgImage.color;
                color.r = 1f; // Slight red tint
                bgImage.color = color;
            }
        }

        // Add click event
        Button button = emailItem.GetComponent<Button>();
        if (button == null)
            button = emailItem.AddComponent<Button>();

        button.onClick.AddListener(() => OnEmailClicked(email));
    }

    public void OnEmailClicked(EmailModelDto email)
    {
        Debug.Log($" Email clicked");

        ShowLoading(true);

        apiClient.PostEmailClick(
            email,
            onSuccess: response => {
                ShowLoading(false);

                if (response.isPhishing)
                {
                    ShowWarning(response.warningMessage, response.phishingType);
                    Debug.LogWarning($" Phishing email! Type: {response.phishingType}");
                }
                else
                {
                    Debug.Log("Safe email");
                }

                // Update stats
                LoadStats();
            },
            onError: error => {
                ShowLoading(false);
                Debug.LogError($"Click processing failed: {error}");
            }
        );
    }

    public void ResetGame()
    {
        ShowLoading(true);

        apiClient.PostReset(
            onSuccess: response => {
                ShowLoading(false);
                Debug.Log($" {response.message}");

                // Reload all data
                RefreshAllData();
            },
            onError: error => {
                ShowLoading(false);
                Debug.LogError($"Reset failed: {error}");
            }
        );
    }

    private void UpdateStatsUI(StatsResponse stats)
    {
        if (statsText != null)
        {
            statsText.text = $"Processed: {stats.totalCount}/{stats.maxLimit}";
        }

        if (progressText != null)
        {
            float progress = (float)stats.totalCount / stats.maxLimit * 100;
            progressText.text = $"Progress: {progress:F1}%";
        }
    }

    private void ShowWarning(string message, string type)
    {
        if (warningPanel != null)
        {
            warningPanel.SetActive(true);

            if (warningMessageText != null)
            {
                string typeText = string.IsNullOrEmpty(type) ? "" : $"[{type}] ";
                warningMessageText.text = $"{typeText}{message}";
            }

            // Auto close after 3 seconds
            Invoke(nameof(HideWarning), 3f);
        }
    }

    private void HideWarning()
    {
        if (warningPanel != null)
            warningPanel.SetActive(false);
    }

    private void ShowLoading(bool show)
    {
        if (loadingIndicator != null)
            loadingIndicator.SetActive(show);
    }

    // Fix CS1061: Add CheckHealth method
    public void TestConnection()
    {
        if (apiClient == null) return;

        StartCoroutine(CheckHealthCoroutine());
    }

    private IEnumerator CheckHealthCoroutine()
    {
        // Simple health check
        string url = $"{apiClient.baseUrl}/stats";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 3;
            yield return request.SendWebRequest();

            bool isHealthy = request.result == UnityWebRequest.Result.Success;

            if (isHealthy)
            {
                Debug.Log(" API connection successful");
                RefreshAllData();
            }
            else
            {
                Debug.LogError("Cannot connect to API. Please check if backend is running.");

                if (warningPanel != null)
                {
                    warningPanel.SetActive(true);
                    if (warningMessageText != null)
                        warningMessageText.text = "Cannot connect to server. Please check if backend is running.";
                }
            }
        }
    }
}