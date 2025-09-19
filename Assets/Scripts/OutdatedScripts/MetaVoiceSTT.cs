using UnityEngine;
using TMPro;
using Meta.WitAi;
using Meta.WitAi.Requests;
using Meta.WitAi.Json;
using Oculus.Voice;

public class MetaVoiceSTT : MonoBehaviour
{
    public AppVoiceExperience voiceExperience;
    public TMP_Text outputText;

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
        outputText.text = transcript;
        Debug.Log("Transcribed: " + transcript);
    }
}



