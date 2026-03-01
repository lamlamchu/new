using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;

/// <summary>
/// Chatroom Controller: Uses the same API as EmailSim (baseUrl) with player/NPC bubble prefabs
/// </summary>
public class ChatroomController : MonoBehaviour
{
    [Header("API Client (can be left empty, will auto-find)")]
    [SerializeField] private EmailApiClient api;

    [Header("Prefabs")]
    [Tooltip("Player message bubble prefab")]
    [SerializeField] private GameObject playerChatboxPrefab;
    [Tooltip("NPC message bubble prefab")]
    [SerializeField] private GameObject npcChatboxPrefab;

    [Header("Chatroom UI")]
    [Tooltip("Parent object for chat messages (should have Vertical Layout Group)")]
    [SerializeField] private Transform contentChatroom;
    [Tooltip("Optional: Chatroom title or username")]
    [SerializeField] private TextMeshProUGUI nameText;
    [Tooltip("Optional: User avatar")]
    [SerializeField] private Image userIcon;
    [Tooltip("NPC display name")]
    [SerializeField] private string npcDisplayName = "NPC";

    [Header("Input")]
    [SerializeField] private TMP_InputField messageInputField;
    [SerializeField] private Button sendButton;
    [SerializeField] private GameObject loadingIndicator;

    [Header("Optional Display Name")]
    [SerializeField] private string playerDisplayName = "Me";

    private ScrollRect scrollRect;
    private bool isSending;
    private string conversationId = Guid.NewGuid().ToString();

    // Debug logging
    private void DebugLog(string hypothesisId, string location, string message, string data)
    {
        try
        {
            string path = Path.Combine(Application.dataPath, "debug-f94586.log");
            long ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string me = (message ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
            string da = (data ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
            string line = "{\"sessionId\":\"f94586\",\"hypothesisId\":\"" + hypothesisId + "\",\"location\":\"" + location + "\",\"message\":\"" + me + "\",\"data\":\"" + da + "\",\"timestamp\":" + ts + "}\n";
            File.AppendAllText(path, line);
            Debug.Log("[f94586] " + hypothesisId + " " + location + " | " + data);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[f94586] log write failed: " + ex.Message);
        }
    }

    void Start()
    {
        InitializeApiClient();
        InitializeUI();
        InitializeChatContent();

        DebugLog("H1", "ChatroomController.cs:Start", "Start completed",
            $"api={api != null} contentSet={contentChatroom != null}");
    }

    private void InitializeApiClient()
    {
        if (api == null)
        {
            api = GetComponent<EmailApiClient>();
            if (api == null)
            {
#if UNITY_2023_1_OR_NEWER
                api = FindFirstObjectByType<EmailApiClient>();
#else
                api = FindObjectOfType<EmailApiClient>();
#endif
            }
        }

        if (api != null)
        {
            Debug.Log($"✓ API Client found. Base URL: {api.baseUrl}");

            // Test connection
            api.CheckHealth(isHealthy => {
                if (isHealthy)
                    Debug.Log("✓ API connection successful");
                else
                    Debug.LogWarning("⚠ API connection failed - check if server is running");
            });
        }
        else
        {
            Debug.LogError("✗ No EmailApiClient found in scene!");
        }
    }

    private void InitializeUI()
    {
        if (sendButton != null)
            sendButton.onClick.AddListener(OnSendClicked);

        if (nameText != null && !string.IsNullOrEmpty(playerDisplayName))
            nameText.text = playerDisplayName;

        if (messageInputField != null)
            messageInputField.onSubmit.AddListener((string s) => OnSendClicked());
    }

    private void InitializeChatContent()
    {
        if (contentChatroom == null)
        {
            scrollRect = GetComponentInChildren<ScrollRect>(true);
            if (scrollRect != null && scrollRect.content != null)
            {
                contentChatroom = scrollRect.content;
                Debug.Log("✓ Content Chatroom auto-assigned from ScrollRect");
            }
        }

        if (contentChatroom != null)
        {
            if (scrollRect == null)
                scrollRect = contentChatroom.GetComponentInParent<ScrollRect>();

            // Add ContentSizeFitter if VerticalLayoutGroup exists but no ContentSizeFitter
            if (contentChatroom.GetComponent<VerticalLayoutGroup>() != null
                && contentChatroom.GetComponent<ContentSizeFitter>() == null)
            {
                var fitter = contentChatroom.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
        }
    }

    public void OnSendClicked()
    {
        DebugLog("H5", "ChatroomController.cs:OnSendClicked", "Send clicked",
            $"api={api != null} contentSet={contentChatroom != null}");

        if (api == null)
        {
            Debug.LogError("✗ No API Client found. Please add EmailApiClient component and set Base Url.");
            return;
        }

        string text = messageInputField != null ? messageInputField.text : "";
        if (string.IsNullOrWhiteSpace(text) || isSending)
        {
            DebugLog("H5", "ChatroomController.cs:OnSendClicked", "Early return",
                $"textLen={text?.Length ?? 0} isSending={isSending}");
            return;
        }

        isSending = true;
        if (messageInputField != null)
            messageInputField.text = "";

        SetLoading(true);

        Debug.Log($"📤 Sending: {text}");

        // Show player message
        AddBubble(isPlayer: true, playerDisplayName, text, null);

        // Send to API
        StartCoroutine(SendChatMessage(text));
    }

    private IEnumerator SendChatMessage(string message)
    {
        string url = $"{api.baseUrl}/chat";

        ChatRequest requestData = new ChatRequest
        {
            message = message,
            conversation_id = conversationId,
            user_id = SystemInfo.deviceUniqueIdentifier
        };

        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log($"📦 Request JSON: {jsonData}");

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;

            yield return request.SendWebRequest();

            isSending = false;
            SetLoading(false);

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseJson = request.downloadHandler.text;
                Debug.Log($"📥 Response: {responseJson}");

                try
                {
                    ChatResponse response = JsonUtility.FromJson<ChatResponse>(responseJson);

                    if (response != null && !string.IsNullOrEmpty(response.reply))
                    {
                        AddBubble(isPlayer: false, npcDisplayName, response.reply, null);
                        Debug.Log($"✓ NPC reply: {response.reply}");
                    }
                    else
                    {
                        AddBubble(isPlayer: false, npcDisplayName, "I'm not sure how to respond to that.", null);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"✗ Failed to parse response: {e.Message}");
                    AddBubble(isPlayer: false, npcDisplayName, "Sorry, I had trouble understanding that.", null);
                }
            }
            else
            {
                string error = $"Request failed: {request.error} (Code: {request.responseCode})";
                Debug.LogError($"✗ {error}");

                if (request.result == UnityWebRequest.Result.ConnectionError)
                    AddBubble(isPlayer: false, npcDisplayName, "Cannot connect to server. Is it running?", null);
                else if (request.result == UnityWebRequest.Result.ProtocolError)
                    AddBubble(isPlayer: false, npcDisplayName, $"Server error: {request.responseCode}", null);
                else
                    AddBubble(isPlayer: false, npcDisplayName, "Network error. Please try again.", null);
            }
        }

        ScrollToBottom();
    }

    /// <summary>Add a bubble to the chatroom</summary>
    public void AddBubble(bool isPlayer, string senderName, string message, Sprite icon)
    {
        DebugLog("H2", "ChatroomController.cs:AddBubble", "Adding bubble",
            $"isPlayer={isPlayer} messageLen={message?.Length ?? 0}");

        if (contentChatroom == null)
        {
            TryFindContent();
            if (contentChatroom == null)
            {
                Debug.LogError("✗ Content Chatroom not set and could not be found!");
                return;
            }
        }

        GameObject prefab = isPlayer ? playerChatboxPrefab : npcChatboxPrefab;

        if (prefab == null)
        {
            Debug.LogWarning("⚠ No bubble prefab, using fallback text");
            FallbackAddBubble(isPlayer, senderName, message);
            return;
        }

        GameObject bubble = Instantiate(prefab, contentChatroom, false);
        bubble.name = (isPlayer ? "Player" : "NPC") + "_" + Time.frameCount;

        // Set text components
        TextMeshProUGUI[] texts = bubble.GetComponentsInChildren<TextMeshProUGUI>(true);
        bool nameSet = false;
        bool messageSet = false;

        foreach (var t in texts)
        {
            string n = t.gameObject.name.ToLowerInvariant();

            if (!nameSet && (n.Contains("name") || n.Contains("sender")) && !n.Contains("message"))
            {
                t.text = senderName;
                nameSet = true;
            }
            else if (!messageSet && (n.Contains("message") || n.Contains("content") || n.Contains("text")))
            {
                t.text = message;
                messageSet = true;
            }
        }

        // If no matching text components found, set the first TextMeshPro
        if (!messageSet && texts.Length > 0)
        {
            texts[0].text = isPlayer ? message : $"{senderName}: {message}";
        }

        // Set icon if provided
        if (icon != null)
        {
            Image[] images = bubble.GetComponentsInChildren<Image>(true);
            foreach (var img in images)
            {
                string imgName = img.gameObject.name.ToLowerInvariant();
                if (imgName.Contains("icon") || imgName.Contains("avatar") || imgName.Contains("profile"))
                {
                    img.sprite = icon;
                    break;
                }
            }
        }

        ScrollToBottom();
    }

    private void TryFindContent()
    {
#if UNITY_2023_1_OR_NEWER
    var all = FindObjectsByType<ScrollRect>(FindObjectsSortMode.None);
#else
        var all = FindObjectsOfType<ScrollRect>();
#endif

        foreach (var sr in all)
        {
            // FIXED: Changed "game" to "gameObject"
            if (sr.content != null && sr.content.gameObject.activeInHierarchy)
            {
                contentChatroom = sr.content;
                scrollRect = sr;

                if (contentChatroom.GetComponent<ContentSizeFitter>() == null)
                {
                    var fitter = contentChatroom.gameObject.AddComponent<ContentSizeFitter>();
                    fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                }

                Debug.Log(" Content Chatroom found from scene ScrollRect");
                break;
            }
        }
    }

    private void FallbackAddBubble(bool isPlayer, string senderName, string message)
    {
        if (contentChatroom == null) return;

        GameObject go = new GameObject(isPlayer ? "PlayerBubble" : "NPCBubble");
        go.transform.SetParent(contentChatroom, false);

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = isPlayer ? message : $"{senderName}: {message}";
        tmp.fontSize = 24;
        tmp.enableWordWrapping = true;
        tmp.alignment = isPlayer ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
        tmp.raycastTarget = false;

        RectTransform rect = go.transform as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0, 60);
        }

        if (go.GetComponent<LayoutElement>() == null)
        {
            LayoutElement layout = go.AddComponent<LayoutElement>();
            layout.minHeight = 40;
            layout.preferredHeight = 60;
        }

        ScrollToBottom();
    }

    private void SetLoading(bool show)
    {
        if (loadingIndicator != null)
            loadingIndicator.SetActive(show);

        if (sendButton != null)
            sendButton.interactable = !show;

        if (messageInputField != null)
            messageInputField.interactable = !show;
    }

    private void ScrollToBottom()
    {
        if (scrollRect != null)
        {
            // Force layout rebuild to ensure correct scroll position
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentChatroom as RectTransform);
            scrollRect.verticalNormalizedPosition = 0f;
        }
    }

    public void EmailApiClient(EmailApiClient client)
    {
        api = client;
    }

    public void ClearChat()
    {
        if (contentChatroom == null) return;

        foreach (Transform child in contentChatroom)
        {
            Destroy(child.gameObject);
        }

        conversationId = Guid.NewGuid().ToString();
    }
}

// Request/Response classes
[Serializable]
public class ChatRequest
{
    public string message;
    public string conversation_id;
    public string user_id;
}

[Serializable]
public class ChatResponse
{
    public string reply;
    public string conversation_id;
    public string status;
}