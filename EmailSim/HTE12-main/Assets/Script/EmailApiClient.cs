using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;
using System.Collections.Generic;

[Serializable]
public class StatsResponse
{
    public int emailCount;
    public int agentCount;
    public int totalCount;
    public int maxLimit;
}

[Serializable]
public class EmailModelDto
{
    public string id;
    public string sender;
    public string receiver;
    public string subject;
    public string content;
    public bool isPhishing;
    /// <summary>Backend enum: 0=None, 1=FakeLink, 2=UrgentThreat, 3=GiftScam. Must set when calling PostEmailClick.</summary>
    public int type;
    public string phishingType;
    public string warningMessage;
    public string createdAt;
}

[Serializable]
public class EmailClickResponse
{
    public bool isPhishing;
    public string warningMessage;
    public string phishingType;
}

[Serializable]
public class ResetResponse
{
    public string message;
}

[Serializable]
public class EmailArrayWrapper
{
    public EmailModelDto[] array;
}

/// <summary>聊天 API 請求：送給後端 POST /api/chat</summary>
[Serializable]
public class ChatRequestDto
{
    public string message;
}

/// <summary>聊天 API 回應：後端回傳的 NPC 回覆</summary>
[Serializable]
public class ChatResponseDto
{
    public string reply;
}

public class EmailApiClient : MonoBehaviour
{
    [Header("API Settings")]
    public string baseUrl = "http://localhost:5227/api";
    public int timeoutSeconds = 10;

    private List<UnityWebRequest> activeRequests = new List<UnityWebRequest>();

    public delegate void OnGetStatsSuccess(StatsResponse stats);
    public delegate void OnGetEmailsSuccess(EmailModelDto[] emails);
    public delegate void OnEmailClickSuccess(EmailClickResponse response);
    public delegate void OnResetSuccess(ResetResponse response);
    public delegate void OnChatSuccess(ChatResponseDto response);
    public delegate void OnError(string errorMessage);

    void OnDestroy()
    {
        foreach (var request in activeRequests)
        {
            if (request != null && !request.isDone)
            {
                request.Abort();
                request.Dispose();
            }
        }
        activeRequests.Clear();
    }

    public void GetStats(OnGetStatsSuccess onSuccess, OnError onError)
    {
        StartCoroutine(GetStatsCoroutine(onSuccess, onError));
    }

    private IEnumerator GetStatsCoroutine(OnGetStatsSuccess onSuccess, OnError onError)
    {
        string url = $"{baseUrl}/stats";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = timeoutSeconds;
            activeRequests.Add(request);

            Debug.Log($"[API] Fetching stats from: {url}");
            yield return request.SendWebRequest();

            activeRequests.Remove(request);

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string json = request.downloadHandler.text;
                    StatsResponse stats = JsonUtility.FromJson<StatsResponse>(json);
                    onSuccess?.Invoke(stats);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[API] Failed to parse stats: {e.Message}");
                    onError?.Invoke($"Parse failed: {e.Message}");
                }
            }
            else
            {
                string error = $"Request failed: {request.error}";
                Debug.LogError(error);
                onError?.Invoke(error);
            }
        }
    }

    public void GetPendingEmails(OnGetEmailsSuccess onSuccess, OnError onError)
    {
        StartCoroutine(GetPendingEmailsCoroutine(onSuccess, onError));
    }

    private IEnumerator GetPendingEmailsCoroutine(OnGetEmailsSuccess onSuccess, OnError onError)
    {
        string url = $"{baseUrl}/emails/pending";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = timeoutSeconds;
            activeRequests.Add(request);

            Debug.Log($"[API] GET {url}");
            yield return request.SendWebRequest();

            activeRequests.Remove(request);

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text;
                try
                {
                    string wrappedJson = $"{{\"array\":{json}}}";
                    EmailArrayWrapper wrapper = JsonUtility.FromJson<EmailArrayWrapper>(wrappedJson);

                    if (wrapper?.array != null)
                    {
                        onSuccess?.Invoke(wrapper.array);
                    }
                    else
                    {
                        onError?.Invoke("Email array is null");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[API] Parse failed: {e.Message}");
                    onError?.Invoke($"Parse failed: {e.Message}");
                }
            }
            else
            {
                string error = $"Request failed: {request.error} (Code: {request.responseCode})";
                Debug.LogError($"[API] {error}");
                onError?.Invoke(error);
            }
        }
    }

    public void PostEmailClick(EmailModelDto email, OnEmailClickSuccess onSuccess, OnError onError)
    {
        StartCoroutine(PostEmailClickCoroutine(email, onSuccess, onError));
    }

    private IEnumerator PostEmailClickCoroutine(EmailModelDto email, OnEmailClickSuccess onSuccess, OnError onError)
    {
        // Backend expects /api/email/click (singular)
        string url = $"{baseUrl}/email/click";

        // Backend needs: sender, subject, content, isPhishing, type (0-3), warningMessage
        string jsonData = JsonUtility.ToJson(email);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = timeoutSeconds;

            activeRequests.Add(request);

            Debug.Log($"[API] POST {url} - {email.subject}");
            yield return request.SendWebRequest();

            activeRequests.Remove(request);

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string json = request.downloadHandler.text;
                    EmailClickResponse response = JsonUtility.FromJson<EmailClickResponse>(json);
                    onSuccess?.Invoke(response);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[API] Failed to parse click response: {e.Message}");
                    onError?.Invoke($"Parse failed: {e.Message}");
                }
            }
            else
            {
                string error = $"Request failed: {request.error}";
                Debug.LogError(error);
                onError?.Invoke(error);
            }
        }
    }

    public void PostReset(OnResetSuccess onSuccess, OnError onError)
    {
        StartCoroutine(PostResetCoroutine(onSuccess, onError));
    }

    private IEnumerator PostResetCoroutine(OnResetSuccess onSuccess, OnError onError)
    {
        string url = $"{baseUrl}/reset";

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{}"));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = timeoutSeconds;

            activeRequests.Add(request);

            Debug.Log($"[API] POST {url}");
            yield return request.SendWebRequest();

            activeRequests.Remove(request);

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string json = request.downloadHandler.text;
                    ResetResponse response = JsonUtility.FromJson<ResetResponse>(json);
                    onSuccess?.Invoke(response);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[API] Failed to parse reset response: {e.Message}");
                    onError?.Invoke($"Parse failed: {e.Message}");
                }
            }
            else
            {
                string error = $"Request failed: {request.error}";
                Debug.LogError(error);
                onError?.Invoke(error);
            }
        }
    }

    /// <summary>傳送玩家訊息到後端聊天 API，取得 NPC 回覆（同一個 baseUrl）。</summary>
    public void PostChat(string message, OnChatSuccess onSuccess, OnError onError)
    {
        StartCoroutine(PostChatCoroutine(message, onSuccess, onError));
    }

    private IEnumerator PostChatCoroutine(string message, OnChatSuccess onSuccess, OnError onError)
    {
        string url = $"{baseUrl}/chat";
        var body = new ChatRequestDto { message = message ?? "" };
        string jsonData = JsonUtility.ToJson(body);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = timeoutSeconds;
            activeRequests.Add(request);

            Debug.Log($"[API] POST {url} (chat)");
            yield return request.SendWebRequest();
            activeRequests.Remove(request);

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string json = request.downloadHandler.text;
                    ChatResponseDto response = JsonUtility.FromJson<ChatResponseDto>(json);
                    onSuccess?.Invoke(response);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[API] Chat response parse failed: {e.Message}");
                    onError?.Invoke($"Parse failed: {e.Message}");
                }
            }
            else
            {
                string error = $"Request failed: {request.error}";
                Debug.LogError($"[API] {error}");
                onError?.Invoke(error);
            }
        }
    }

    public void CheckHealth(Action<bool> onResult)
    {
        StartCoroutine(CheckHealthCoroutine(onResult));
    }

    private IEnumerator CheckHealthCoroutine(Action<bool> onResult)
    {
        string url = $"{baseUrl}/stats";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 3;
            yield return request.SendWebRequest();

            bool isHealthy = request.result == UnityWebRequest.Result.Success;
            Debug.Log(isHealthy ? "[API] Connection OK" : "[API] Connection failed");
            onResult?.Invoke(isHealthy);
        }
    }
}