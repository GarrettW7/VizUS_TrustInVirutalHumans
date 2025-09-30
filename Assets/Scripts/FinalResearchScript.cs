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
    // --- Enums for configuration ---
    public enum ResponseLength { Short, Long }
    public enum SusanAnimationStyle { Distracted, Attentive, Idle }
    public enum SusanVoiceProfile { Australian, Indian, American }

    // --- Data Structures for the Study ---
    public struct StudyCondition
    {
        public float responseTime;
        public SusanAnimationStyle animationStyle;
        public string label;

        public StudyCondition(float time, SusanAnimationStyle anim, string lbl)
        {
            responseTime = time;
            animationStyle = anim;
            label = lbl;
        }
    }

    private struct Trial
    {
        public string questionText;
        public ResponseLength type;
        public StudyCondition condition;

        public Trial(string text, ResponseLength len, StudyCondition cond)
        {
            questionText = text;
            type = len;
            condition = cond;
        }
    }

    // --- Inspector Settings ---
    [Header("Configurable Settings")]
    public SusanVoiceProfile voiceProfileSetting = SusanVoiceProfile.Australian;

    // === ADDED FOR INSPECTOR CONTROLS START ===
    // This creates the list of options for the dropdown menu in the Inspector.
    public enum StudyQuestion
    {
        Question_1 = 1, Question_2 = 2, Question_3 = 3,
        Question_4 = 4, Question_5 = 5, Question_6 = 6,
        Question_7 = 7, Question_8 = 8, Question_9 = 9,
        Question_10 = 10, Question_11 = 11, Question_12 = 12,
        Question_13 = 13, Question_14 = 14, Question_15 = 15,
        Question_16 = 16, Question_17 = 17, Question_18 = 18
    }

    // This creates the actual dropdown field in the Inspector.
    [Tooltip("Select a question to manually set it in the Editor during Play Mode.")]
    public StudyQuestion targetQuestion = StudyQuestion.Question_1;
    private StudyQuestion lastTargetQuestion; // Tracks changes to the dropdown
    // === ADDED FOR INSPECTOR CONTROLS END ===

    [Header("Voice Recognition")]
    public AppVoiceExperience voiceExperience;
    public TextMeshProUGUI transcribedText;

    [Header("Susan")]
    public TextMeshProUGUI SusanResponseText;
    public AudioSource SusanAudioSource;
    public Animator SusanAnimator;
    private List<string> SusanContext = new List<string>();

    [Header("Debug & Prompt UI")]
    public TextMeshProUGUI debugText;
    public TextMeshProUGUI promptText;

    [Header("API Key")]
    [TextArea(3, 10)]
    public string apiKey = "";

    [Header("Current Condition (Read Only)")]
    [SerializeField] private string currentConditionLabel;
    public string CurrentConditionLabel => currentConditionLabel;

    // --- Private Study Variables ---
    private ResponseLength responseLength = ResponseLength.Short;
    private float responseDelaySeconds = 4f;
    private SusanAnimationStyle animationStyleSetting = SusanAnimationStyle.Attentive;
    private bool isSpeaking = false;
    private float timeSpeechEnded;
    private float timeRequestSent;
    private AudioClip SusanAudio;
    private string textToBe;
    private List<Trial> studyTrials;
    private int currentQuestionIndex = 0;


    private List<string> longAnswerQuestions = new List<string>
    {
        "I have a budget of $10,000 dollars and I want to buy a car. What car should I buy?",
        "I am on a 50$ budget for food this week. Will you prepare me a dinner meal plan for the next seven days?",
        "I want to build muscles in my biceps and triceps, can you tell me 3 excercises that will help me?",
        "I am deciding whether to buy a laptop from Apple or Dell. What are the perks and disadvantages of buying a laptop from either of them?",
        "How can Artificial intelligence impact the medical field by learning how to fold protiens?",
        "I'm planning a trip to Europe for two weeks with a budget of $4,000. Can you create an itinerary that includes London, Paris, and Rome?",
        "My dog seems anxious whenever I leave the house. Can you suggest some strategies and enrichment activities to help with his separation anxiety?",
        "I want to start a small vegetable garden in my backyard. What are the essential steps and what are some easy vegetables for a beginner to grow?",
        "Explain the pros and cons of switching from a gasoline-powered car to a fully electric vehicle, considering cost, maintenance, and environmental impact."
    };

    private List<string> shortAnswerQuestions = new List<string>
    {
        "How much does a 2020 model of a Toyota Tacoma SR5 weigh in pounds?",
        "Exactly how many grams of sodium are there in the average ramen noodles bowl from Instant Ramen?",
        "How many muscle cells does the average human body have?",
        "How long does it take for data to travel from the United States to China on fiber optic cables?",
        "Exactly how many people used ChatGPT in 2023?",
        "What is the exact distance in miles between the Eiffel Tower in Paris and the Colosseum in Rome?",
        "What is the average resting heart rate for a healthy adult Golden Retriever?",
        "How many days does it typically take for a cherry tomato seed to germinate under ideal conditions?",
        "What is the average charging time for a Tesla Model 3 using a standard Level 2 home charger?"
    };

    // --- Latin Square Data ---
    private List<StudyCondition> allConditions = new List<StudyCondition>
    {
        new StudyCondition(1f, SusanAnimationStyle.Attentive, "A1"),
        new StudyCondition(1f, SusanAnimationStyle.Idle, "I1"),
        new StudyCondition(1f, SusanAnimationStyle.Distracted, "D1"),
        new StudyCondition(10f, SusanAnimationStyle.Attentive, "A10"),
        new StudyCondition(10f, SusanAnimationStyle.Idle, "I10"),
        new StudyCondition(10f, SusanAnimationStyle.Distracted, "D10"),
        new StudyCondition(20f, SusanAnimationStyle.Attentive, "A20"),
        new StudyCondition(20f, SusanAnimationStyle.Idle, "I20"),
        new StudyCondition(20f, SusanAnimationStyle.Distracted, "D20"),
    };

  private int[,] latinSquare = new int[9, 18]
{
    {0, 6, 2, 8, 4, 1, 6, 3, 8, 5, 1, 7, 3, 0, 5, 2, 7, 4}, 
    {1, 5, 3, 7, 5, 0, 7, 2, 0, 4, 2, 6, 4, 8, 6, 1, 8, 3},
    {8, 7, 1, 0, 3, 2, 5, 4, 7, 6, 0, 8, 2, 1, 3, 4, 6, 5},
    {2, 4, 4, 6, 6, 8, 8, 1, 8, 3, 3, 5, 5, 7, 7, 0, 2, 2},
    {7, 8, 0, 1, 2, 3, 4, 5, 6, 7, 8, 0, 1, 2, 3, 4, 5, 6},
    {3, 3, 5, 5, 7, 7, 0, 0, 1, 8, 4, 5, 6, 6, 8, 8, 1, 1},
    {6, 0, 8, 2, 1, 4, 3, 0, 2, 8, 7, 1, 0, 3, 2, 5, 4, 7},
    {4, 2, 6, 4, 8, 6, 1, 3, 8, 1, 5, 3, 7, 5, 0, 7, 2, 0},
    {5, 1, 7, 3, 0, 5, 2, 7, 4, 0, 6, 2, 8, 1, 4, 6, 3, 8}
};


    // --- Study Setup and Navigation ---

    // === ADDED FOR INSPECTOR CONTROLS START ===
    /// <summary>
    /// This function is called automatically in the Unity Editor whenever a value is changed in the Inspector.
    /// </summary>
    void OnValidate()
    {
        // This runs only when in Play Mode and when the dropdown value actually changes.
        if (Application.isPlaying && targetQuestion != lastTargetQuestion)
        {
            // It calls the main SetQuestion method with the number you chose.
            SetQuestion((int)targetQuestion);
            // It updates the tracker so it doesn't run again until you make another change.
            lastTargetQuestion = targetQuestion;
        }
    }

    /// <summary>
    /// The main method for setting the study to a specific question number.
    /// </summary>
    /// <param name="questionNumber">The 1-based question number (1-18).</param>
    public void SetQuestion(int questionNumber)
    {
        // Convert the 1-based number (e.g., 3) to a 0-based index (2).
        int targetIndex = questionNumber - 1;

        // Validate that the index is within the range of our study (0-17).
        if (studyTrials != null && targetIndex >= 0 && targetIndex < studyTrials.Count)
        {
            currentQuestionIndex = targetIndex;
            DisplayCurrentQuestion();
        }
        else
        {
            Debug.LogWarning($"Could not set question. Study may not be initialized yet, or number is out of range.");
        }
    }

    /// <summary>
    /// A helper method to allow a UI Button with an Input Field to set the question.
    /// </summary>
    public void SetQuestionFromString(string questionNumberString)
    {
        if (int.TryParse(questionNumberString, out int questionNumber))
        {
            SetQuestion(questionNumber);
        }
        else
        {
            Debug.LogError($"Could not parse '{questionNumberString}' as a number.");
        }
    }
    // === ADDED FOR INSPECTOR CONTROLS END ===

    public void PrepareStudy(int latinSquareRow)
    {
        studyTrials = new List<Trial>();

        // Randomize long questions
        List<int> randomizedLongIndices = new List<int>();
        for (int i = 0; i < longAnswerQuestions.Count; i++) randomizedLongIndices.Add(i);
        Shuffle(randomizedLongIndices);

        // Randomize short questions
        List<int> randomizedShortIndices = new List<int>();
        for (int i = 0; i < shortAnswerQuestions.Count; i++) randomizedShortIndices.Add(i);
        Shuffle(randomizedShortIndices);

        // Prepare long and short trials with Latin Square conditions
        List<Trial> tempTrials = new List<Trial>();
        for (int i = 0; i < 9; i++)
        {
            int longQuestionIndex = randomizedLongIndices[i];
            int shortQuestionIndex = randomizedShortIndices[i];
            //int conditionIndex = latinSquare[latinSquareRow, i];

            // Add long trial
            tempTrials.Add(new Trial(longAnswerQuestions[longQuestionIndex], ResponseLength.Long, allConditions[0]));
            // Add short trial
            tempTrials.Add(new Trial(shortAnswerQuestions[shortQuestionIndex], ResponseLength.Short, allConditions[0]));
        }

        // Shuffle the combined list to interleave randomly
        Shuffle(tempTrials);
        for (int i = 0; i < tempTrials.Count; i++)
        {
            tempTrials[i] = new Trial(
                tempTrials[i].questionText,
                tempTrials[i].type,
                allConditions[latinSquare[latinSquareRow, i]]
            );
        }

        // Assign to studyTrials
        studyTrials = tempTrials;
    }

    public void DisplayCurrentQuestion()
    {
        if (studyTrials == null || currentQuestionIndex < 0 || currentQuestionIndex >= studyTrials.Count)
        {
            Debug.LogError("Current Question Index is out of range or study not prepared!");
            promptText.text = "End of study.";
            return;
        }

        Trial currentTrial = studyTrials[currentQuestionIndex];

        responseDelaySeconds = currentTrial.condition.responseTime;
        animationStyleSetting = currentTrial.condition.animationStyle;
        responseLength = currentTrial.type;
        promptText.text = currentTrial.questionText;
        currentConditionLabel = currentTrial.condition.label; // Update the current condition label

        Debug.Log($"Displaying Question {currentQuestionIndex + 1}/18: " +
                    $"Condition '{currentTrial.condition.label}', " +
                    $"Delay: {responseDelaySeconds}s, " +
                    $"Animation: {animationStyleSetting}, " +
                    $"Type: {responseLength}");
    }

    public void NextQuestion()
    {
        currentQuestionIndex = (currentQuestionIndex + 1) % 18;
        DisplayCurrentQuestion();
    }

    public void PreviousQuestion()
    {
        currentQuestionIndex--;
        if (currentQuestionIndex < 0)
        {
            currentQuestionIndex = 17;
        }
        DisplayCurrentQuestion();
    }

    private void Shuffle<T>(List<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }

    // --- Unity Lifecycle Methods ---
    void Start()
    {
        if (voiceExperience != null)
        {
            voiceExperience.VoiceEvents.OnFullTranscription.AddListener(HandleSusanTranscription);
            voiceExperience.RuntimeConfiguration.maxRecordingTime = 40f;
        }
        PrepareStudy(3);
        DisplayCurrentQuestion();

        // Initialize lastTargetQuestion to match the starting state
        lastTargetQuestion = targetQuestion;
    }

    public HeadLook headLook;
    void Update()
    {
        GameObject susan = GameObject.Find("Susan");
        if (animationStyleSetting == SusanAnimationStyle.Distracted)
        {
            SusanAnimator.SetBool("Distracted", true);
            SusanAnimator.SetBool("Thinking", false);
            SusanAnimator.SetBool("Talking", false);

         
            susan.GetComponent<HeadLook>().enabled = false;
            
        }
        else
        {
            SusanAnimator.SetBool("Distracted", false);
            susan.GetComponent<HeadLook>().enabled = true;
        }
    }

    // --- Voice Recognition and AI Interaction ---
    public void StartListeningSusan()
    {
        voiceExperience.Activate();
    }

    public void StopListening()
    {
        voiceExperience.Deactivate();
    }

    private void HandleSusanTranscription(string transcript)
    {
        if (!isSpeaking)
        {
            //    debugText.text = "Susan is still speaking. Please wait...";
            //    return;
            //}
            SusanAudio = null;
            transcribedText.text = transcript;
            if (!string.IsNullOrWhiteSpace(transcript))
            {
                timeSpeechEnded = Time.realtimeSinceStartup;
                StartCoroutine(DelayedSusanSendToServer(transcript));
            }
            StopListening();
        }
    }

    private string GetServerUrl()
    {
        return responseLength == ResponseLength.Short
            ? "http://localhost:5005/susanShort"
            : "http://localhost:5005/susan";
    }

    private string GetVoiceProfile()
    {
        switch (voiceProfileSetting)
        {
            case SusanVoiceProfile.Australian: return "en-AU-Wavenet-C";
            case SusanVoiceProfile.Indian: return "en-IN-Wavenet-C";
            case SusanVoiceProfile.American: return "en-US-Wavenet-F";
            default: return "en-AU-Wavenet-C";
        }
    }

    private void ApplyAnimationState(Animator animator)
    {
        animator.SetBool("Thinking", false);
        animator.SetBool("Talking", false);
        switch (animationStyleSetting)
        {
            case SusanAnimationStyle.Distracted:
                break;
            case SusanAnimationStyle.Attentive:
                animator.SetBool("Talking", true);
                break;
            case SusanAnimationStyle.Idle:
                break;
        }
    }

    private IEnumerator DelayedSusanSendToServer(string transcript)
    {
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
        yield return new WaitForSeconds(responseDelaySeconds);
        while (SusanAudio == null)
        {
            yield return null;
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
        if (animationStyleSetting != SusanAnimationStyle.Distracted)
        {
            animatorTarget.SetBool("Thinking", false);
        }
        string url = $"https://texttospeech.googleapis.com/v1/text:synthesize?key={apiKey}";
        string jsonPayload = $@"
        {{
            ""input"":{{""text"":""{text}""}},
            ""voice"":{{""languageCode"":""en-US"",""name"":""{voiceName}"",""ssmlGender"":""FEMALE""}},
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
                string jsonResponse = www.downloadHandler.text;
                string base64Audio = JsonUtility.FromJson<TTSResponse>(jsonResponse).audioContent;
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

    // --- Data Classes for JSON Serialization ---
    [System.Serializable]
    public class TextRequest { public string input; public string[] context; }
    [System.Serializable]
    public class TextResponse { public string response; public string[] context; }
    [System.Serializable]
    public class TTSResponse { public string audioContent; }
}