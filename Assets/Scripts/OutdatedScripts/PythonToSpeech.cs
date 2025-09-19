using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System;

public class PythonToSpeech : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField inputField;
    public TextMeshProUGUI outputText;
    public AudioSource audioSource;

    [Header("API Settings")]
    public string pythonServerUrl = "http://localhost:5005/process";

    [TextArea(3, 10)]
    public string apiKey = "AIzaSyB2A90XzoLtzlGgPPYcSzXZLI715CgihOA";

    // Context history
    private List<string> contextMessages = new List<string>();

    public void OnSendToPython()
    {
        string input = inputField.text;
        if (!string.IsNullOrWhiteSpace(input))
        {
            StartCoroutine(SendToServer(input));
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
                outputText.text = "Error: " + request.error;
            }
            else
            {

                var response = JsonUtility.FromJson<TextResponse>(request.downloadHandler.text);
                //Debug.Log("Response from Python server full body:");
                //Debug.Log(response);
                //Debug.Log("Response from Python server:");
                //Debug.Log(response.response);
                outputText.text = response.response;

                // Update context
                contextMessages.Add(input);        // user message
                contextMessages.Add(response.response); // bot response

                // Speak the response
                StartCoroutine(SendTextToSpeech(response.response));
            }
        }
    }

    IEnumerator SendTextToSpeech(string text)
    {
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

                byte[] audioData = System.Convert.FromBase64String(base64Audio);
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
                audioSource.Play();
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
