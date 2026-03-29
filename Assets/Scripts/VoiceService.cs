using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Handles Text-to-Speech communication with OpenAI-compatible APIs.
/// Reads configuration from PlayerPrefs.
/// </summary>
public class VoiceService : MonoBehaviour
{
    // PlayerPrefs keys (must match ConfigPanelController)
    private const string PREF_TTS_ENABLED = "Config_TtsEnabled";
    private const string PREF_TTS_API_KEY = "Config_TtsApiKey";
    private const string PREF_TTS_ENDPOINT = "Config_TtsEndpoint";
    private const string PREF_TTS_VOICE = "Config_TtsVoice";
    private const string PREF_TTS_SPEED = "Config_TtsSpeed";

    [Serializable]
    public class TTSRequest
    {
        public string model = "tts-1";
        public string input;
        public string voice;
        public string response_format = "mp3";
        public float speed = 1.0f;

        public TTSRequest(string input, string voice, float speed)
        {
            this.input = input;
            this.voice = voice;
            this.speed = speed;
        }
    }

    public bool IsTtsEnabled => PlayerPrefs.GetInt(PREF_TTS_ENABLED, 0) == 1;

    /// <summary>
    /// Fetches an AudioClip from the TTS API for the given text.
    /// </summary>
    public void FetchVoice(string text, Action<AudioClip> onSuccess, Action<string> onError)
    {
        if (!IsTtsEnabled)
        {
            onError?.Invoke("TTS is disabled in settings.");
            return;
        }

        string apiKey = PlayerPrefs.GetString(PREF_TTS_API_KEY, "");
        string endpoint = PlayerPrefs.GetString(PREF_TTS_ENDPOINT, "https://api.openai.com/v1/audio/speech");
        string voice = PlayerPrefs.GetString(PREF_TTS_VOICE, "alloy");
        float speed = PlayerPrefs.GetFloat(PREF_TTS_SPEED, 1.0f);

        StartCoroutine(SendTTSRequest(endpoint, apiKey, text, voice, speed, onSuccess, onError));
    }

    private IEnumerator SendTTSRequest(string url, string apiKey, string text, string voice, float speed, Action<AudioClip> onSuccess, Action<string> onError)
    {
        // Add response_format: wav for better Unity compatibility
        string body = $"{{\"model\":\"tts-1\",\"input\":\"{EscapeJson(text)}\",\"voice\":\"{EscapeJson(voice)}\",\"speed\":{speed.ToString("F2")},\"response_format\":\"wav\"}}";

        Debug.Log($"[VoiceService] Sending TTS Request to: {url}\nBody: {body}");

        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(body);
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);

            // Use WAV for maximum compatibility across platforms
            DownloadHandlerAudioClip downloadHandler = new DownloadHandlerAudioClip(url, AudioType.WAV);
            req.downloadHandler = downloadHandler;

            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(apiKey))
            {
                req.SetRequestHeader("Authorization", $"Bearer {apiKey}");
                Debug.Log("[VoiceService] Authorization header added.");
            }
            req.timeout = 60;

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                string errorMsg = $"TTS Error: {req.error}\nResponse Code: {req.responseCode}\n{req.downloadHandler.text}";
                Debug.LogError($"[VoiceService] Request Failed: {errorMsg}");
                onError?.Invoke(errorMsg);
            }
            else
            {
                Debug.Log($"[VoiceService] Request Success! Response Code: {req.responseCode}");
                AudioClip clip = downloadHandler.audioClip;
                if (clip != null)
                {
                    Debug.Log($"[VoiceService] AudioClip generated successfully. Length: {clip.length}s");
                    onSuccess?.Invoke(clip);
                }
                else
                {
                    Debug.LogError("[VoiceService] Failed to convert binary to AudioClip.");
                    onError?.Invoke("Failed to convert binary to AudioClip. Ensure the server returns a valid WAV file.");
                }
            }
        }
    }

    private static string EscapeJson(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
    }
}
