using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Experiment_Step
{
    TRAINING, FULL
}

public enum Study_Type
{
    STUDY1_TYPING_COMPARISON, STUDY2_TYPING_BEHAVIOR
}


public enum Typing_Method
{
    DRUM_KEYBOARD,
    // THREE_FOURTH,
    STYLUS_HANDWRITING,
    // ONE_THIRD,
    CONTROLLER_HANDWRITING
}

public enum User_Hand
{
    LEFT,
    RIGHT
}


public class StudyManager : MonoBehaviour
{
    public static StudyManager instance;

    [Header("Participant Info")]
    public string userID;
    public User_Hand userDominentHand;

    [Header("Study Info")]
    public Experiment_Step curExperimentStep;
    public Study_Type curStudyType;
    public Typing_Method curTypingMethod;
    // public int taskUnitRepeat;
    public int curNumTaskCompletion;
    public int totalTaskNum;

    public TypingMethodManager typingMethodManager;

    private void Awake()
    {
        instance = this;
        //
        curNumTaskCompletion = 0;

        //
        if (curStudyType == Study_Type.STUDY1_TYPING_COMPARISON)
        {
            GenerateTasksForStudy1();
        }
        else
        {
            GenerateTasksForStudy2();
        }
    }

    private bool isInit = false;


    // Start is called before the first frame update
    void Start()
    {
        DBManager.instance.CreateDBFolder();
    }

    void GenerateTasksForStudy1()
    {
        typingMethodManager.SetTypingMethod(curTypingMethod, userDominentHand);

    }


    void GenerateTasksForStudy2() { }


}
