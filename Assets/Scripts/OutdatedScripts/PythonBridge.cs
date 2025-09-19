using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;


public class PythonBridge : MonoBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI outputText;

    private string serverUrl = "http://localhost:5005/process";

    public void OnSendToPython()
    {
        string input = inputField.text;
        StartCoroutine(SendToServer(input));
    }

    IEnumerator SendToServer(string input)
    {
        var json = JsonUtility.ToJson(new TextRequest { text = input });
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(serverUrl, "POST"))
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
                outputText.text = response.response;
            }
        }
    }

    [System.Serializable]
    public class TextRequest
    {
        public string text;
    }

    [System.Serializable]
    public class TextResponse
    {
        public string response;
    }
}



