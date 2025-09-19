using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System.Collections;

public class CloudTTS : MonoBehaviour
{
    public TextMeshProUGUI textSource; // Changed from TMP_InputField to TextMeshProUGUI
    public AudioSource audioSource;

    [TextArea(3, 10)]
    public string apiKey = "AIzaSyB2A90XzoLtzlGgPPYcSzXZLI715CgihOA";

    public void Speak()
    {
        string text = textSource.text;
        if (!string.IsNullOrWhiteSpace(text))
        {
            StartCoroutine(SendTextToSpeech(text));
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

        using (UnityWebRequest www = UnityWebRequest.PostWwwForm(url, "POST"))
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
    public class TTSResponse
    {
        public string audioContent;
    }
}
