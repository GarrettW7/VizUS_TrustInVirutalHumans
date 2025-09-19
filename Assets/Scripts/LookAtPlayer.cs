using UnityEngine;

public class LookAtPlayer : MonoBehaviour
{
    public Transform lookAtTarget;

    public Transform headBone;
    public Transform leftEyeBone;
    public Transform rightEyeBone;

    public float headWeight = 0.7f;
    public float eyeWeight = 1.0f;
    public float rotationSpeed = 5f;
    public float maxHeadAngle = 60f;
    public float maxEyeAngle = 30f;

    private Quaternion headInitialRotation;
    private Quaternion leftEyeInitialRotation;
    private Quaternion rightEyeInitialRotation;

    void Start()
    {
        if (headBone != null)
            headInitialRotation = headBone.localRotation;
        if (leftEyeBone != null)
            leftEyeInitialRotation = leftEyeBone.localRotation;
        if (rightEyeBone != null)
            rightEyeInitialRotation = rightEyeBone.localRotation;
    }

    void LateUpdate()
    {
        if (lookAtTarget == null) return;

        if (headBone != null)
            ApplyBoneLookAt(headBone, headInitialRotation, lookAtTarget.position, headWeight, rotationSpeed, maxHeadAngle);

        if (leftEyeBone != null)
            ApplyBoneLookAt(leftEyeBone, leftEyeInitialRotation, lookAtTarget.position, eyeWeight, rotationSpeed, maxEyeAngle);

        if (rightEyeBone != null)
            ApplyBoneLookAt(rightEyeBone, rightEyeInitialRotation, lookAtTarget.position, eyeWeight, rotationSpeed, maxEyeAngle);
    }

    void ApplyBoneLookAt(Transform bone, Quaternion initialLocalRotation, Vector3 targetPosition, float weight, float speed, float maxAngle)
    {
        Vector3 direction = targetPosition - bone.position;
        Quaternion lookRotation = Quaternion.LookRotation(direction, bone.up);

        // Convert to local rotation relative to initial pose
        Quaternion desiredLocalRotation = Quaternion.Inverse(bone.parent.rotation) * lookRotation;

        // Blend from original animated rotation toward look-at
        Quaternion blendedRotation = Quaternion.Slerp(initialLocalRotation, desiredLocalRotation, weight);

        // Clamp the rotation
        float angle = Quaternion.Angle(bone.localRotation, blendedRotation);
        if (angle > maxAngle)
        {
            blendedRotation = Quaternion.RotateTowards(bone.localRotation, blendedRotation, maxAngle);
        }

        bone.localRotation = Quaternion.Slerp(bone.localRotation, blendedRotation, Time.deltaTime * speed);
    }
}
