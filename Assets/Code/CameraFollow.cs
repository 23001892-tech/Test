using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Follow")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 18f, -0.1f);
    [SerializeField] private float followSpeed = 10f;

    [Header("Rotation")]
    [SerializeField] private bool useFixedRotation = true;
    [SerializeField] private Vector3 fixedRotation = new Vector3(90f, 0f, 0f);

    [Header("Start")]
    [SerializeField] private bool snapOnStart = true;

    private void Start()
    {
        if (snapOnStart)
        {
            SnapToTarget();
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        FollowTarget();
        UpdateRotation();
    }

    private void FollowTarget()
    {
        Vector3 targetPosition = target.position + offset;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            followSpeed * Time.deltaTime
        );
    }

    private void UpdateRotation()
    {
        if (useFixedRotation)
        {
            transform.rotation = Quaternion.Euler(fixedRotation);
            return;
        }

        transform.LookAt(target);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void SnapToTarget()
    {
        if (target == null)
        {
            return;
        }

        transform.position = target.position + offset;
        UpdateRotation();
    }
}