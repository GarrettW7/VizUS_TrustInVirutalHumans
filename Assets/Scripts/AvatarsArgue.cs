using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System;
using Meta.WitAi;
using Oculus.Voice;
public class VoiceToAI4 : MonoBehaviour
{


    [Header("Voice Recognition")]
    public AppVoiceExperience voiceExperience;
    public TextMeshProUGUI transcribedText;

    [Header("James")]
    public TextMeshProUGUI jamesResponseText;
    public AudioSource jamesAudioSource;
    public Animator jamesAnimator;
    private List<string> jamesContext = new List<string>();
    public string jamesServerUrl = "http://localhost:5005/process";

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
    public string apiKey = "AIzaSyB2A90XzoLtzlGgPPYcSzXZLI715CgihOA";

    private float timeSpeechEnded;
    private float timeRequestSent;
    private string currentSpeaker = "James";

    void Start()
    {
        if (voiceExperience != null)
        {
            voiceExperience.VoiceEvents.OnFullTranscription.AddListener(HandleTranscription);
        }
    }


    private void HandleTranscription(string transcript)
    {
        Debug.Log($"Transcription received for: {currentSpeaker}");

        if (currentSpeaker == "James")
        {
            HandleJamesTranscription(transcript);
        }
        else if (currentSpeaker == "Greg")
        {
            //Wait 3 seconds here
            HandleGregTranscription(transcript);
        }
    }
    private IEnumerator DelayedGregSendToServer(string transcript)
    {
        gregResponseText.text = "Greg is thinking...";
        yield return new WaitForSeconds(7f);
        StartCoroutine(SendToServer(transcript, gregServerUrl, gregContext, gregResponseText, gregAnimator, gregAudioSource, "en-AU-Wavenet-B"));
    }

    private IEnumerator DelayedJamesSendToServer(string transcript)
    {
        jamesResponseText.text = "James is thinking...";
        yield return new WaitForSeconds(7f);
        StartCoroutine(SendToServer(transcript, jamesServerUrl, jamesContext, jamesResponseText, jamesAnimator, jamesAudioSource, "en-IN-Wavenet-B"));
    }



    public void StartListening()
    {
        currentSpeaker = "James";
        voiceExperience.RuntimeConfiguration.maxRecordingTime = 20f;
        voiceExperience.Activate();


    }
    public void StartListeningGreg()
    {
        currentSpeaker = "Greg";
        voiceExperience.RuntimeConfiguration.maxRecordingTime = 20f;
        voiceExperience.Activate();

    }

    public void StopListening()
    {
        voiceExperience.Deactivate();
    }

    // === James Handling ===

    private void HandleJamesTranscription(string transcript)
    {
        transcribedText.text = transcript;
        if (!string.IsNullOrWhiteSpace(transcript))
        {
            timeSpeechEnded = Time.realtimeSinceStartup;
            //en - IN - Wavenet - D
            StartCoroutine(DelayedJamesSendToServer(transcript));
        }
    }

    // === Greg Handling ===

    public void HandleGregTranscription(string transcript)
    {
        transcribedText.text = transcript;
        if (!string.IsNullOrWhiteSpace(transcript))
        {
            timeSpeechEnded = Time.realtimeSinceStartup;

            StartCoroutine(DelayedGregSendToServer(transcript));
        }
    }


    // === Shared Server Call ===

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
        if (characterAnimator == gregAnimator)

        {
            currentSpeaker = "James";
            transcribedText.text = responseField.text; // Update the transcription text for James
            //HandleTranscription();
            HandleTranscription(responseField.text); // For Greg, we still use James' transcription handling
        }
        else
        {
            currentSpeaker = "Greg";
            transcribedText.text = responseField.text; // Update the transcription text for Greg
            HandleTranscription(responseField.text); // For James, we use Greg's transcription handling
        }
    }

    // === TTS Handling ===

    IEnumerator SendTextToSpeech(string text, Animator animatorTarget, AudioSource audioTarget, string voiceName)
    {
        if (animatorTarget == gregAnimator)
        {
            animatorTarget.SetBool("StandUp", true);
        }
        else
        {
            animatorTarget.SetBool("JamesTalking", true); // Generic bool for "talking"
        }


        string url = $"https://texttospeech.googleapis.com/v1/text:synthesize?key={apiKey}";

        string jsonPayload = $@"
        {{
         ""input"":{{""text"":""{text}""}},
         ""voice"":{{""languageCode"":""en-US"",""name"":""{voiceName}"",""ssmlGender"":""MALE""}},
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

                if (animatorTarget == gregAnimator)
                {
                    animatorTarget.SetBool("StandUp", false);
                }
                else
                {
                    animatorTarget.SetBool("JamesTalking", false);
                }
                //animatorTarget.SetBool("StandUp", false);
                //animatorTarget.SetBool("JamesTalking", false);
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
