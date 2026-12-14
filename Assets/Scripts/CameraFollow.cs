using UnityEngine;

// Smoothly follows the rocket from the side, keeping the same offset it starts with.
public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 3f, -22f);
    [SerializeField] float smoothTime = 0.25f;

    Vector3 velocity;

    void Start()
    {
        if (target == null)
        {
            var rocket = FindAnyObjectByType<Movement>();
            if (rocket != null) target = rocket.transform;
        }
        if (target != null) transform.position = target.position + offset;
    }

    // LateUpdate so the camera moves after the rocket's physics for the frame.
    void LateUpdate()
    {
        if (target == null) return;
        transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref velocity, smoothTime);
    }
}
