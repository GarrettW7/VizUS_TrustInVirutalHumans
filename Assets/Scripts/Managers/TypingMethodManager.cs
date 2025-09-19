using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class TypingMethodManager : MonoBehaviour
{
    public GameObject leftController;
    public GameObject rightController;

    public GameObject drumLikeKeyboard;
    public GameObject stylusHandWriting;
    public GameObject controllerHandWriting;


    private Transform marker;
    private Transform stick;

    public void SetTypingMethod(Typing_Method typingMethod, User_Hand userDominentHand)
    {
        if (typingMethod == Typing_Method.DRUM_KEYBOARD)
        {
            drumLikeKeyboard.SetActive(true);

            stick = leftController.transform.Find("Drumsticks");

            if (stick != null)
            {
                stick.gameObject.SetActive(true);
            }

            stick = rightController.transform.Find("Drumsticks");

            if (stick != null)
            {
                stick.gameObject.SetActive(true);
            }
        }

        if (typingMethod == Typing_Method.STYLUS_HANDWRITING)
        {
            stylusHandWriting.SetActive(true);
        }

        if (typingMethod == Typing_Method.CONTROLLER_HANDWRITING)
        {
            if (userDominentHand == User_Hand.LEFT)
            {
                marker = leftController.transform.Find("Marker");
            }

            if (userDominentHand == User_Hand.RIGHT)
            {
                marker = rightController.transform.Find("Marker");
            }

            controllerHandWriting.SetActive(true);
            if (marker != null)
            {
                marker.gameObject.SetActive(true);
            }
        }
    }
}
