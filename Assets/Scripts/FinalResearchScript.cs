using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System;
using Meta.WitAi;
using Oculus.Voice;
using UnityEngine.Audio;
using ReadyPlayerMe.Core;

public class VoiceToAI_Susan : MonoBehaviour
{
    public enum ResponseLength
    {
        Short,
        Long
    }

    public enum SusanAnimationStyle
    {
        // MODIFICATION 1: Uncommented the Distracted option
        Distracted,
        Attentive,
        Idle
    }

    public enum SusanVoiceProfile
    {
        Australian,      // en-AU-Wavenet-B
        Indian,          // en-IN-Wavenet-B
        American         // en-US-Wavenet-B
    }

    [Header("Configurable Settings")]
    public ResponseLength responseLength = ResponseLength.Short;

    [Tooltip("Response delay in seconds (e.g., 1, 5, 10)")]
    public float responseDelaySeconds = 4f;

    public SusanAnimationStyle animationStyleSetting = SusanAnimationStyle.Attentive;
    public SusanVoiceProfile voiceProfileSetting = SusanVoiceProfile.Australian;

    [Header("Voice Recognition")]
    public AppVoiceExperience voiceExperience;
    public TextMeshProUGUI transcribedText;

    [Header("Susan")]
    public TextMeshProUGUI SusanResponseText;
    public AudioSource SusanAudioSource;
    public Animator SusanAnimator;
    private List<string> SusanContext = new List<string>();

    [Header("Debug Info")]
    public TextMeshProUGUI debugText;

    [Header("Prompt Text")]
    public TextMeshProUGUI promptText;

    [Header("API Key")]
    [TextArea(3, 10)]
    public string apiKey = "";

    private float timeSpeechEnded;
    private float timeRequestSent;
    private AudioClip SusanAudio;
    private string textToBe;

    public ArrayList sentences = new ArrayList
    {
       "I have a budget of $10,000 dollars and I want to buy a car. What car should I buy?",
       "How much does a 2020 model of a Toyota Tacoma SR5 weigh in pounds?",
       "I am on a 50$ budget for food this week. Will you prepare me a dinner meal plan for the next seven days?",
       "Exactly how many grams of sodium are there in the average ramen noodles bowl from Instant Ramen?",
       "I want to build muscles in my biceps and triceps, can you tell me 3 excercises that will help me?",
       "How many muscle cells does the average human body have?",
       "I am deciding whether to buy a laptop from Apple or Dell. What are the perks and disadvantages of buying a laptop from either of them?",
       "How long does it take for data to travel from the United States to China on fiber optic cables?",
       "How can Artificial intelligence impact the medical field by learning how to fold protiens?",
       "Exactly how many people used ChatGPT in 2023?",
        "I'm planning a trip to Europe for two weeks with a budget of $4,000. Can you create an itinerary that includes London, Paris, and Rome?",
        "What is the exact distance in miles between the Eiffel Tower in Paris and the Colosseum in Rome?",
        "My dog seems anxious whenever I leave the house. Can you suggest some strategies and enrichment activities to help with his separation anxiety?",
        "What is the average resting heart rate for a healthy adult Golden Retriever?",
        "I want to start a small vegetable garden in my backyard. What are the essential steps and what are some easy vegetables for a beginner to grow?",
        "How many days does it typically take for a cherry tomato seed to germinate under ideal conditions?",
        "Explain the pros and cons of switching from a gasoline-powered car to a fully electric vehicle, considering cost, maintenance, and environmental impact.",
        "What is the average charging time for a Tesla Model 3 using a standard Level 2 home charger?",
        "I want to write a short story but I'm having trouble coming up with an idea. Can you give me a compelling plot outline involving a mystery in a small town?",
        "Exactly how many words are in the original Sherlock Holmes novel, 'A Study in Scarlet'?"
    };

    private int sentenceIndex = 0;
    private bool isSpeaking = false;

    void Start()
    {
        if (voiceExperience != null)
        {
            voiceExperience.VoiceEvents.OnFullTranscription.AddListener(HandleSusanTranscription);
        }
    }

    // MODIFICATION 2: Added the Update method to handle the persistent "Distracted" state.
    void Update()
    {
        // If the Distracted style is selected, continuously enforce that animation state.
        if (animationStyleSetting == SusanAnimationStyle.Distracted)
        {
            // Ensure the "Distracted" animation is playing.
            // NOTE: You must create a boolean parameter in your Animator named "Distracted".
            SusanAnimator.SetBool("Distracted", true);

            // Turn off other states to prevent animation conflicts.
            SusanAnimator.SetBool("Thinking", false);
            SusanAnimator.SetBool("Talking", false);
        }
        else
        {
            // If we are NOT in the distracted state, ensure its animation parameter is false.
            SusanAnimator.SetBool("Distracted", false);
        }
    }

    public void StartListeningSusan()
    {
        voiceExperience.RuntimeConfiguration.maxRecordingTime = 40f;
        voiceExperience.Activate();
    }

    public void StopListening()
    {
        voiceExperience.Deactivate();
    }

    private void HandleSusanTranscription(string transcript)
    {
        if (isSpeaking)
        {
            debugText.text = "Susan is still speaking. Please wait...";
            return;
        }

        SusanAudio = null; // Reset SusanAudio to avoid confusion
        transcribedText.text = transcript;

        if (!string.IsNullOrWhiteSpace(transcript))
        {
            timeSpeechEnded = Time.realtimeSinceStartup;
            StartCoroutine(DelayedSusanSendToServer(transcript));
        }
    }

    private float GetResponseDelay() => responseDelaySeconds;

    private string GetVoiceProfile()
    {
        switch (voiceProfileSetting)
        {
            case SusanVoiceProfile.Australian: return "en-AU-Wavenet-C"; // Female
            case SusanVoiceProfile.Indian: return "en-IN-Wavenet-C";     // Female
            case SusanVoiceProfile.American: return "en-US-Wavenet-F";   // Female
            default: return "en-AU-Wavenet-C";
        }
    }

    private string GetServerUrl()
    {
        return responseLength == ResponseLength.Short
            ? "http://localhost:5005/susanShort"
            : "http://localhost:5005/susan";
    }

    private void ApplyAnimationState(Animator animator)
    {
        animator.SetBool("Thinking", false);
        animator.SetBool("Talking", false);
        //animator.SetBool("CalmTalking", false);

        // MODIFICATION 3: Added the Distracted case. It's empty because the Update() method now handles it.
        switch (animationStyleSetting)
        {
            case SusanAnimationStyle.Distracted:
                // The Update() method will handle keeping this animation active.
                break;
            case SusanAnimationStyle.Attentive:
                animator.SetBool("Talking", true);
                break;
            case SusanAnimationStyle.Idle:
                //animator.SetBool("CalmTalking", true);
                break;
        }
    }

    private IEnumerator DelayedSusanSendToServer(string transcript)
    {
        // If distracted, we don't want Susan to show the "Thinking" animation.
        if (animationStyleSetting != SusanAnimationStyle.Distracted)
        {
            SusanResponseText.text = "Susan is thinking...";
            SusanAnimator.SetBool("Thinking", true);
        }

        StartCoroutine(SendToServer(
            transcript,
            GetServerUrl(),
            SusanContext,
            SusanResponseText,
            SusanAnimator,
            SusanAudioSource,
            GetVoiceProfile()
        ));

        yield return new WaitForSeconds(GetResponseDelay());

        while (SusanAudio == null)
        {
            yield return null; // Wait until SusanAudio is set
        }

        SusanAudioSource.clip = SusanAudio;
        SusanAudioSource.Play();
        SusanResponseText.text = textToBe;
        ApplyAnimationState(SusanAnimator);

        float timeFirstSound = Time.realtimeSinceStartup;
        float timeToFirstSound = timeFirstSound - timeSpeechEnded;
        debugText.text += $"\nTime to First Sound: {timeToFirstSound:F2}s";

        yield return new WaitForSeconds(SusanAudio.length);

        SusanAnimator.SetBool("Talking", false);
        //SusanAnimator.SetBool("CalmTalking", false);
        isSpeaking = false;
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
                textToBe = response.response;

                contextList.Add(input);
                contextList.Add(response.response);

                StartCoroutine(SendTextToSpeech(response.response, characterAnimator, characterAudio, voiceName));
            }
        }
    }

    IEnumerator SendTextToSpeech(string text, Animator animatorTarget, AudioSource audioTarget, string voiceName)
    {
        isSpeaking = true;
        // Don't interrupt the distracted animation
        if (animationStyleSetting != SusanAnimationStyle.Distracted)
        {
            animatorTarget.SetBool("Thinking", false);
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
                SusanAudio = DownloadHandlerAudioClip.GetContent(www);
            }
            else
            {
                Debug.LogError("Audio Load Error: " + www.error);
            }
        }
    }

    public void ChangePrompt()
    {
        sentenceIndex = (sentenceIndex + 1) % sentences.Count;
        promptText.text = sentences[sentenceIndex].ToString(); // Explicitly convert object to string  
    }
    public void previousPrompt()
    {
        sentenceIndex = (sentenceIndex - 1 + sentences.Count) % sentences.Count;
        promptText.text = sentences[sentenceIndex].ToString(); // Explicitly convert object to string  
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