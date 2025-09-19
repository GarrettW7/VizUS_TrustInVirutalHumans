
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System;
using Meta.WitAi;
using Oculus.Voice;

public class VoiceToAI_GregOnly : MonoBehaviour

{
    //public float responseDelaySeconds = 3f;
    //public string voiceName = "en-AU-Wavenet-B";
    public GregResponseTime responseTimeSetting = GregResponseTime.FiveSeconds;
    public GregAnimationStyle animationStyleSetting = GregAnimationStyle.Default;
    public GregVoiceProfile voiceProfileSetting = GregVoiceProfile.Australian;

    public enum GregResponseTime
    {
        OneSeconds,       // 0.0s
        FiveSeconds,
        TenSeconds
    }
    public enum GregAnimationStyle
    {
        Default,
        Excited,
        Calm
    }

    public enum GregVoiceProfile
    {
        Australian,     // en-AU-Wavenet-B
        Indian,         // en-IN-Wavenet-D
        American        // en-US-Wavenet-F
    }

    private float GetResponseDelay()
    {
        switch (responseTimeSetting)
        {
            case GregResponseTime.OneSeconds: return 0.0f;
            case GregResponseTime.TenSeconds: return 19f;
            case GregResponseTime.FiveSeconds: return 4f;
            default: return 2f;
        }
    }

    private string GetVoiceProfile()
    {
        switch (voiceProfileSetting)
        {
            case GregVoiceProfile.Australian: return "en-AU-Wavenet-B";
            case GregVoiceProfile.Indian: return "en-IN-Wavenet-B";
            case GregVoiceProfile.American: return "en-US-Wavenet-B";
            default: return "en-AU-Wavenet-B";
        }
    }

    private void ApplyAnimationState(Animator animator)
    {
        // Reset all animation states first
        animator.SetBool("StandUp", false);
        animator.SetBool("Thinking", false);

        switch (animationStyleSetting)
        {
            case GregAnimationStyle.Default:
                animator.SetBool("StandUp", true);
                break;
            case GregAnimationStyle.Excited:
                animator.SetBool("ExcitedTalking", true);
                break;
            case GregAnimationStyle.Calm:
                animator.SetBool("CalmTalking", true);
                break;
        }
    }

    [Header("Voice Recognition")]
    public AppVoiceExperience voiceExperience;
    public TextMeshProUGUI transcribedText;

    [Header("Greg")]
    public TextMeshProUGUI gregResponseText;
    public AudioSource gregAudioSource;
    public Animator gregAnimator;
    private List<string> gregContext = new List<string>();
    public string gregServerUrl = "http://localhost:5005/greg";

    [Header("Debug Info")]
    public TextMeshProUGUI debugText;

    [Header("API Key")]
    [TextArea(3, 10)]
    public string apiKey = "";

    private float timeSpeechEnded;
    private float timeRequestSent;

    

    void Start()
    {
        if (voiceExperience != null)
        {
            voiceExperience.VoiceEvents.OnFullTranscription.AddListener(HandleGregTranscription);
        }
    }

    public void StartListeningGreg()
    {
        voiceExperience.RuntimeConfiguration.maxRecordingTime = 20f;
        voiceExperience.Activate();
    }

    public void StopListening()
    {
        voiceExperience.Deactivate();
    }

    private void HandleGregTranscription(string transcript)
    {
        //ApplyAnimationState(gregAnimator);
        GetResponseDelay();
        GetVoiceProfile();
        transcribedText.text = transcript;
        if (!string.IsNullOrWhiteSpace(transcript))
        {
            timeSpeechEnded = Time.realtimeSinceStartup;
            StartCoroutine(DelayedGregSendToServer(transcript));
        }
    }

    private IEnumerator DelayedGregSendToServer(string transcript)
    {
        gregResponseText.text = "Greg is thinking...";
        gregAnimator.SetBool("Thinking", true);
        yield return new WaitForSeconds(GetResponseDelay());

        StartCoroutine(SendToServer(
            transcript,
            gregServerUrl,
            gregContext,
            gregResponseText,
            gregAnimator,
            gregAudioSource,
            GetVoiceProfile()
        ));
    }

    IEnumerator SendToServer(string input, string serverUrl, List<string> contextList, TextMeshProUGUI responseField, Animator characterAnimator, AudioSource characterAudio, string voiceName)
    {
        TextRequest requestPayload = new TextRequest
        {
            input = input,
            context = contextList.ToArray()
        };

        string json = JsonUtility.ToJson(requestPayload);
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

        timeRequestSent = Time.realtimeSinceStartup;

        using (UnityWebRequest request = new UnityWebRequest(serverUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            float responseReceived = Time.realtimeSinceStartup;
            float totalRoundTrip = responseReceived - timeRequestSent;
            float delayFromSpeechEnd = responseReceived - timeSpeechEnded;

            debugText.text = $"Server Round Trip: {totalRoundTrip:F2}s\nTotal Delay: {delayFromSpeechEnd:F2}s";

            if (request.result != UnityWebRequest.Result.Success)
            {
                responseField.text = "Error: " + request.error;
            }
            else
            {
                var response = JsonUtility.FromJson<TextResponse>(request.downloadHandler.text);
                responseField.text = response.response;

                contextList.Add(input);
                contextList.Add(response.response);

                StartCoroutine(SendTextToSpeech(response.response, characterAnimator, characterAudio, voiceName));
            }
        }
    }

    IEnumerator SendTextToSpeech(string text, Animator animatorTarget, AudioSource audioTarget, string voiceName)
    {
        //animatorTarget.SetBool("StandUp", true);
        animatorTarget.SetBool("Thinking", false);
        ApplyAnimationState(animatorTarget);

        string url = $"https://texttospeech.googleapis.com/v1/text:synthesize?key={apiKey}";
        string jsonPayload = $@"
        {{
         ""input"":{{""text"":""{text}""}},
         ""voice"":{{""languageCode"":""en-US"",""name"":""{GetVoiceProfile()}"",""ssmlGender"":""MALE""}},
         ""audioConfig"":{{""audioEncoding"":""MP3""}}
        }}";

        using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                string json = www.downloadHandler.text;
                string base64Audio = JsonUtility.FromJson<TTSResponse>(json).audioContent;
                byte[] audioData = Convert.FromBase64String(base64Audio);

                string tempPath = Application.persistentDataPath + "/tts.mp3";
                System.IO.File.WriteAllBytes(tempPath, audioData);

                yield return LoadAndPlayAudio("file://" + tempPath, audioTarget, animatorTarget);
            }
            else
            {
                Debug.LogError($"TTS Error: {www.error}");
            }
        }
    }

    IEnumerator LoadAndPlayAudio(string path, AudioSource audioSource, Animator animatorTarget)
    {
        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(path, AudioType.MPEG))
        {
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                audioSource.clip = clip;
                audioSource.Play();

                float timeFirstSound = Time.realtimeSinceStartup;
                float timeToFirstSound = timeFirstSound - timeSpeechEnded;
                debugText.text += $"\nTime to First Sound: {timeToFirstSound:F2}s";

                yield return new WaitForSeconds(clip.length);
                animatorTarget.SetBool("StandUp", false);
                animatorTarget.SetBool("ExcitedTalking", false);
                animatorTarget.SetBool("CalmTalking", false);
            }
            else
            {
                Debug.LogError("Audio Load Error: " + www.error);
            }
        }
    }

    // === Data Classes ===

    [System.Serializable]
    public class TextRequest
    {
        public string input;
        public string[] context;
    }

    [System.Serializable]
    public class TextResponse
    {
        public string response;
        public string[] context;
    }

    [System.Serializable]
    public class TTSResponse
    {
        public string audioContent;
    }
}
