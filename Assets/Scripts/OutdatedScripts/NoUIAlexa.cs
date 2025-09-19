using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using System;
using Meta.WitAi;
using Oculus.Voice;

public class VoiceToAI_WithAnimators : MonoBehaviour
{
    [Header("Voice Recognition")]
    public AppVoiceExperience voiceExperience;

    [Header("Audio Output")]
    public AudioSource audioSource;

    [Header("Animators")]
    public Animator animator;
    public Animator animator2;

    [Header("API Settings")]
    public string pythonServerUrl = "http://localhost:5005/process";
    [TextArea(3, 10)]
    public string apiKey = "AIzaSyB2A90XzoLtzlGgPPYcSzXZLI715CgihOA";

    // Context history
    private List<string> contextMessages = new List<string>();

    void Start()
    {
        if (voiceExperience != null)
        {
            voiceExperience.VoiceEvents.OnFullTranscription.AddListener(HandleTranscription);
        }
    }

    public void StartListening()
    {
        voiceExperience.Activate();
    }

    public void StopListening()
    {
        voiceExperience.Deactivate();
    }

    private void HandleTranscription(string transcript)
    {
        Debug.Log("Transcribed: " + transcript);

        if (!string.IsNullOrWhiteSpace(transcript))
        {
            StartCoroutine(SendToServer(transcript));
        }
    }

    IEnumerator SendToServer(string input)
    {
        TextRequest requestPayload = new TextRequest
        {
            input = input,
            context = contextMessages.ToArray()
        };

        string json = JsonUtility.ToJson(requestPayload);
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(pythonServerUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Server Error: " + request.error);
            }
            else
            {
                var response = JsonUtility.FromJson<TextResponse>(request.downloadHandler.text);
                Debug.Log("AI Response: " + response.response);

                contextMessages.Add(input);
                contextMessages.Add(response.response);

                StartCoroutine(SendTextToSpeech(response.response));
            }
        }
    }

    IEnumerator SendTextToSpeech(string text)
    {
        // Start animations
        animator2.SetBool("StandUp", true);
        animator.SetBool("JamesTalking", true);

        string url = $"https://texttospeech.googleapis.com/v1/text:synthesize?key={apiKey}";

        string jsonPayload = $@"
        {{
          ""input"":{{""text"":""{text}""}},
          ""voice"":{{""languageCode"":""en-US"",""ssmlGender"":""NEUTRAL""}},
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
                PlayMP3Audio(audioData);
            }
            else
            {
                Debug.LogError($"TTS Error: {www.error}");
                animator2.SetBool("StandUp", false);
                animator.SetBool("JamesTalking", false);
            }
        }
    }

    void PlayMP3Audio(byte[] audioData)
    {
        string tempPath = Application.persistentDataPath + "/tts.mp3";
        System.IO.File.WriteAllBytes(tempPath, audioData);
        StartCoroutine(LoadAndPlayAudio("file://" + tempPath));
    }

    IEnumerator LoadAndPlayAudio(string path)
    {
        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(path, AudioType.MPEG))
        {
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                audioSource.clip = clip;
                audioSource.Play();

                yield return new WaitForSeconds(clip.length);

                // Reset animations when audio is done
                animator2.SetBool("StandUp", false);
                animator.SetBool("JamesTalking", false);
            }
            else
            {
                Debug.LogError("Audio Load Error: " + www.error);
                animator2.SetBool("StandUp", false);
                animator.SetBool("JamesTalking", false);
            }
        }
    }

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
