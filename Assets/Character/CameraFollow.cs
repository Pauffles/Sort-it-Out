using SortItOut.Interaction;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public bool lockToTarget = true;
    public float smoothSpeed = 6f;
    public Vector3 offset = new Vector3(0f, 0f, -10f);
    public float snapDistanceThreshold = 16f;

    private void Start()
    {
        ResolveTargetIfNeeded();
        if (target != null)
        {
            SnapToTarget();
        }
    }

    private void LateUpdate()
    {
        ResolveTargetIfNeeded();
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        desiredPosition.z = offset.z;

        // Strictly locked to the character every frame (zero camera lag or drift)
        if (lockToTarget)
        {
            transform.position = desiredPosition;
            return;
        }

        // Optional smooth-follow mode if lockToTarget is manually disabled in Inspector
        float distSq = ((Vector2)transform.position - (Vector2)desiredPosition).sqrMagnitude;
        if (distSq >= snapDistanceThreshold * snapDistanceThreshold)
        {
            transform.position = desiredPosition;
            return;
        }

        float t = Mathf.Clamp01(smoothSpeed * Time.deltaTime);
        Vector3 next = Vector3.Lerp(transform.position, desiredPosition, t);
        next.z = offset.z;
        transform.position = next;
    }

    public void SnapToTarget()
    {
        ResolveTargetIfNeeded();
        if (target == null) return;

        Vector3 desired = target.position + offset;
        desired.z = offset.z;
        transform.position = desired;
    }

    private void ResolveTargetIfNeeded()
    {
        if (target == null)
        {
            target = PlayerDetectorUtility.FindPlayerTransform();
        }

        if (target != null)
        {
            Rigidbody2D rb = target.GetComponent<Rigidbody2D>();
            if (rb != null && rb.interpolation == RigidbodyInterpolation2D.None)
            {
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            }
        }
    }
}
