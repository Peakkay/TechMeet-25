using UnityEngine;

public class SmoothCameraFollow : MonoBehaviour
{
    [SerializeField] private Vector3 offset;
    [SerializeField] private float dampening;
    public Transform target;

    private Vector3 velocity = Vector3.zero;

    private void FixedUpdate()
    {
        // 1. Define the target position with the offset [00:02:37]
        Vector3 targetPosition = target.position + offset;

        // 2. Keep the camera's Z position constant to prevent depth issues [00:05:01]
        targetPosition.z = transform.position.z;

        // 3. Smoothly move the camera to the target position [00:02:49]
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, dampening);
    }
}