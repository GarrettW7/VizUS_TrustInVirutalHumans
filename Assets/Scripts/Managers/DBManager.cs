using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.IO;
using Newtonsoft.Json;

public static class JsonHelper
{
    public static T[] FromJson<T>(string json)
    {
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(json);
        return wrapper.Items;
    }

    public static string ToJson<T>(T[] array)
    {
        Wrapper<T> wrapper = new Wrapper<T>();
        wrapper.Items = array;
        return JsonUtility.ToJson(wrapper);
    }

    public static string ToJson<T>(T[] array, bool prettyPrint)
    {
        Wrapper<T> wrapper = new Wrapper<T>();
        wrapper.Items = array;
        return JsonUtility.ToJson(wrapper, prettyPrint);
    }

    [System.Serializable]
    private class Wrapper<T>
    {
        public T[] Items;
    }
}


[System.Serializable]
public class TrialInfo
{
    // user 
    public string studyTask;
    public string experimentStep;
    public string userID;
    //
    // trial meta info
    public int trial;
    public string dateTime;
    public float dateTime_ms;
    //
    public string stimulusType;
    public float initSize;
    public string subdisplayScale;
    public string subDisplayLocation;
    public string subDisplayDepthPosition;
    public string subDisplayYawRotation;
    public string subDisplayRollRotation;
    public string subDisplayPitchRotation;
    //
    // measurements
    public float groundTruthSize;
    public float userPerceivedSize;
    public float taskCompletionTime;
    public string headPositions;
    public string headForwards;
}


public class DBManager : MonoBehaviour
{
    public static DBManager instance;

    private string BASE_PATH = "Assets/ExperimentResults";
    private string DBfolder_path;

    void Awake()
    {
        instance = this;
    }

    public void CreateDBFolder()
    {
        CreateParticipantFolder();
        CreateStudyStageFolderUnderParticipantFolder();
    }

    private void CreateParticipantFolder()
    {
        // string userID = StudyManager.instance.userID;

        // string path2ParticipantFolder = BASE_PATH + "/" + userID;

        // // 1. check whether user folder is or not
        // if (!Directory.Exists(path2ParticipantFolder))
        // {
        //     // 2. if not, create
        //     AssetDatabase.CreateFolder(BASE_PATH , userID);
        // }
    }

    private void CreateStudyStageFolderUnderParticipantFolder()
    {
        // string trialExperimentStep = DBUtils.instance.GetTrialExperimentStep();

        // string userID = StudyManager.instance.userID;

        // string path2ParticipantFolder = BASE_PATH + "/" + userID +"/"+trialExperimentStep;

        // // Debug.Log(path2ParticipantFolder);
        // // 1. check whether user folder is or not
        // if (!Directory.Exists(path2ParticipantFolder))
        // {
        //     // 2. if not, create
        //     string guid = AssetDatabase.CreateFolder(BASE_PATH +"/" +userID, trialExperimentStep);
        //     DBfolder_path = AssetDatabase.GUIDToAssetPath(guid);
        // }else{
        //     if(StudyManager.instance.curExperimentStep == Experiment_Step.FULL){
        //         Debug.LogWarning("Please check the participant id. There is a duplication for this participant id");

        //         string fileName = path2ParticipantFolder + "/"+ DBUtils.instance.GetStimulusType() +".json";
        //         if(File.Exists(fileName)){
        //             UnityEditor.EditorApplication.isPlaying = false;       
        //         }

        //         // UnityEditor.EditorApplication.isPlaying = false;   
        //     }
        //     DBfolder_path = path2ParticipantFolder;
        // }

        // // DBfolder_path = path2ParticipantFolder;
    }

    private TrialInfo returnNewTrialInfo()
    {
        TrialInfo trialInfo = new TrialInfo();

        // // study & user info
        // trialInfo.studyTask = DBUtils.instance.GetStudyType();
        // trialInfo.experimentStep = DBUtils.instance.GetTrialExperimentStep();
        // trialInfo.userID = StudyManager.instance.userID;
        // // trial meta info
        // trialInfo.trial = StudyManager.instance.curNumTaskCompletion;
        // trialInfo.dateTime = DBUtils.instance.GetTimeStamp();
        // trialInfo.dateTime_ms = DBUtils.instance.GetTimeStampInMS();
        // // i.v. info
        // trialInfo.stimulusType = DBUtils.instance.GetStimulusType();
        // trialInfo.subdisplayScale = DBUtils.instance.GetDisplayScale();
        // trialInfo.subDisplayLocation = DBUtils.instance.GetDisplayLocation();
        // trialInfo.subDisplayDepthPosition = DBUtils.instance.GetDisplayDepthPosition();
        // //
        // trialInfo.subDisplayYawRotation = DBUtils.instance.GetYawRotation();
        // trialInfo.subDisplayRollRotation = DBUtils.instance.GetRollRotation();
        // trialInfo.subDisplayPitchRotation = DBUtils.instance.GetPitchRotation();

        return trialInfo;
    }

    public void RecordTrialInfo(
        float initSize,
        //
        float groundTruthSize,
        float userPerceivedSize,
        float taskCompletionTime,
        //
        List<Vector3> headPostions,
        List<Vector3> headForwads
    )
    {
        // TrialInfo trialInfo = returnNewTrialInfo();

        // // save init infor
        // trialInfo.initSize = initSize;

        // // save measurements
        // trialInfo.groundTruthSize = groundTruthSize;
        // trialInfo.userPerceivedSize = userPerceivedSize;
        // trialInfo.taskCompletionTime = taskCompletionTime;
        // //
        // trialInfo.headPositions = JsonHelper.ToJson<Vector3>(headPostions.ToArray());
        // trialInfo.headForwards = JsonHelper.ToJson<Vector3>(headForwads.ToArray());

        // // save trial info
        // SaveTrialInfo(trialInfo);
    }


    public void SaveTrialInfo(TrialInfo trialInfo)
    {
        // // save the trials

        // string json = JsonUtility.ToJson(trialInfo, true);
        // string modulusType = DBUtils.instance.GetStimulusType();
        // string file_path = DBfolder_path + "/"+ modulusType +".json";

        // Debug.Log(file_path);

        // if(!File.Exists(file_path)){

        // }else{
        //     // File.Delete(file_path);
        // }

        // using (StreamWriter sw = File.AppendText(file_path))
        // {
        //     sw.WriteLine(json + ",");
        // }	
    }

}
