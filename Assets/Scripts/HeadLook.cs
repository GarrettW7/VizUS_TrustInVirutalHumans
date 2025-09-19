using UnityEngine;

public class HeadLook : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Transform HeadObject, TargetObject;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    private void LateUpdate()
    {
        // Calculate the direction from the head to the target
        Vector3 directionToTarget = TargetObject.position - HeadObject.position;

        // Get the rotation that looks in that direction
        Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);

        // Create a corrective rotation of -90 degrees around the Y-axis
        Quaternion rotationOffset = Quaternion.Euler(0, -90, -90);

        // Combine the target rotation with the offset and apply it
        HeadObject.rotation = targetRotation * rotationOffset;
    }
}
