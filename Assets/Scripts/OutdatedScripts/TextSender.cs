//using UnityEngine;
//using Python.Runtime;

//public class PythonCaller : MonoBehaviour
//{
//    public string inputText = "Unity to Python!";
//    public string result;

//    void Start()
//    {
        
//        PythonEngine.Initialize();

//        using (Py.GIL())
//        {
//            dynamic myScript = Py.Import("talkToChad");
//            result = myScript.process_text(inputText);
//            Debug.Log("Python returned: " + result);
//        }

//        PythonEngine.Shutdown();
//    }
//}

