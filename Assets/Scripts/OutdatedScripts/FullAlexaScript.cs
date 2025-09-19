using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System;
using Meta.WitAi;
using Oculus.Voice;

public class VoiceToAI : MonoBehaviour
{
    [Header("Voice Recognition")]
    public AppVoiceExperience voiceExperience;
    public TextMeshProUGUI transcribedText; // Will be used as AI input

    [Header("AI Response")]
    public TextMeshProUGUI responseText;
    public AudioSource audioSource;

    [Header("Debug Info")]
    public TextMeshProUGUI debugText;


    [Header("API Settings")]
    public string pythonServerUrl = "http://localhost:5005/process";

    [TextArea(3, 10)]
    public string apiKey = "AIzaSyB2A90XzoLtzlGgPPYcSzXZLI715CgihOA";


    private float timeSpeechEnded;
    private float timeRequestSent;
    //private float timeListeningStarted;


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
        
        voiceExperience.RuntimeConfiguration.maxRecordingTime = 20f;
        voiceExperience.Activate();
    }


    public void StopListening()
    {
        voiceExperience.Deactivate();
    }

    private void HandleTranscription(string transcript)
    {
        Debug.Log("HandleTranscription triggered"); // <-- test


        transcribedText.text = transcript;
        Debug.Log("Transcribed: " + transcript);


        if (!string.IsNullOrWhiteSpace(transcript))
        {
            //timeListeningStarted = Time.realtimeSinceStartup;
            timeSpeechEnded = Time.realtimeSinceStartup; // Mark when speech ends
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

        timeRequestSent = Time.realtimeSinceStartup;

        using (UnityWebRequest request = new UnityWebRequest(pythonServerUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            float responseReceived = Time.realtimeSinceStartup;
            float totalServerRoundTrip = responseReceived - timeRequestSent;
            float totalDelayFromSpeechEnd = responseReceived - timeSpeechEnded;

            string timingReport = $" Server Round Trip: {totalServerRoundTrip:F2}s\n Total Delay: {totalDelayFromSpeechEnd:F2}s";
            debugText.text = timingReport;


            Debug.Log($" Server Round Trip Time: {totalServerRoundTrip:F3} seconds");
            Debug.Log($" Total Delay from Speech End to Response: {totalDelayFromSpeechEnd:F3} seconds");

            if (request.result != UnityWebRequest.Result.Success)
            {
                responseText.text = "Error: " + request.error;
            }
            else
            {
                var response = JsonUtility.FromJson<TextResponse>(request.downloadHandler.text);
                responseText.text = response.response;

                contextMessages.Add(input);
                contextMessages.Add(response.response);

                StartCoroutine(SendTextToSpeech(response.response));
            }
        }
    }

    public Animator animator;
    public Animator animator2;
    IEnumerator SendTextToSpeech(string text)
    {
        animator2.SetBool("StandUp", true);
        //animator.SetBool("StandUp", false);
        animator.SetBool("JamesTalking", true);
        //animator.SetBool("JamesTalking", false);
        string url = $"https://texttospeech.googleapis.com/v1/text:synthesize?key={apiKey}";

        string jsonPayload = $@"
        {{
         ""input"":{{""text"":""{text}""}},
         ""voice"":{{ ""languageCode"":""en - US"", ""name"": ""en-GB-Wavenet-A"",""ssmlGender"":""NEUTRAL""}},
         ""audioConfig"":{{""audioEncoding"":""MP3""}}
        }}";

        //""voice"":{ { ""languageCode"":""en - US"",""name"":""en - US - Chirp3 - HD - Algenib"",""ssmlGender"":""MALE""} },
        //""voice"":{ { ""languageCode"":""en - US"",""ssmlGender"":""NEUTRAL""} },
        //""voice"":{{ ""languageCode"":""en - US"",""name"":""en - US - Wavenet - D"",""ssmlGender"":""MALE""}},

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

                float timeFirstAudioPlayed = Time.realtimeSinceStartup;
                float totalTimeToFirstSound = timeFirstAudioPlayed - timeSpeechEnded;

                debugText.text += $"\n Time to First Sound: {totalTimeToFirstSound:F2}s";
                Debug.Log($"Time to First Sound: {totalTimeToFirstSound:F2}s");


                audioSource.Play();

                yield return new WaitForSeconds(clip.length);
                //yield return new WaitForSeconds(5.5f); // Changed 5.5 from double to float  
                //new WaitForSeconds(5.5f); // Changed 5.5 from double to float  

                //animator.SetBool("JamesDone", true);
                //animator.SetBool("JamesDone", false);
                //animator.SetBool("SitDown", true);
                //animator.SetBool("SitDown", false);
                animator2.SetBool("StandUp", false);
                animator.SetBool("JamesTalking", false);
            }
            else
            {
                Debug.LogError("Audio Load Error: " + www.error);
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
