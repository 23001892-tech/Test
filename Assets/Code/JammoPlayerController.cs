using UnityEngine;

public class JammoPlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotateSpeed = 15f;

    [Header("Field Limit")]
    [SerializeField] private Vector3 fieldCenter = Vector3.zero;
    [SerializeField] private Vector3 fieldSize = new Vector3(22f, 0f, 14f);

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string speedParameter = "Speed";

    private Vector3 moveInput;
    private int speedHash;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        speedHash = Animator.StringToHash(speedParameter);

        // Tắt Root Motion để animation không tự kéo model lệch vị trí.
        if (animator != null)
            animator.applyRootMotion = false;
    }

    private void Update()
    {
        ReadInput();
        Move();
        Rotate();
        ClampPosition();
        UpdateAnimation();
    }

    private void ReadInput()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        moveInput = new Vector3(horizontal, 0f, vertical);

        // Tránh đi chéo nhanh hơn đi thẳng.
        if (moveInput.sqrMagnitude > 1f)
            moveInput.Normalize();
    }

    private void Move()
    {
        if (moveInput.sqrMagnitude < 0.01f) return;

        transform.position += moveInput.normalized * moveSpeed * Time.deltaTime;
    }

    private void Rotate()
    {
        if (moveInput.sqrMagnitude < 0.01f) return;

        Quaternion targetRotation = Quaternion.LookRotation(moveInput.normalized);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotateSpeed * Time.deltaTime
        );
    }

    private void ClampPosition()
    {
        Vector3 pos = transform.position;

        pos.x = Mathf.Clamp(
            pos.x,
            fieldCenter.x - fieldSize.x * 0.5f,
            fieldCenter.x + fieldSize.x * 0.5f
        );

        pos.z = Mathf.Clamp(
            pos.z,
            fieldCenter.z - fieldSize.z * 0.5f,
            fieldCenter.z + fieldSize.z * 0.5f
        );

        transform.position = pos;
    }

    private void UpdateAnimation()
    {
        if (animator == null) return;

        animator.SetFloat(speedHash, moveInput.magnitude);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireCube(
            new Vector3(fieldCenter.x, transform.position.y, fieldCenter.z),
            new Vector3(fieldSize.x, 0.1f, fieldSize.z)
        );
    }
}