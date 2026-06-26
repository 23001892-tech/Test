using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AutoKickButtonController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private MonoBehaviour playerMovementScript;

    [Header("Balls")]
    [SerializeField] private List<Transform> balls = new List<Transform>();

    [Header("Goals")]
    [SerializeField] private List<Transform> goalTargets = new List<Transform>();

    [Header("Auto Move")]
    [SerializeField] private float autoMoveSpeed = 5f;
    [SerializeField] private float rotateSpeed = 12f;
    [SerializeField] private float stopDistanceToBall = 1.2f;

    [Header("Kick Settings")]
    [SerializeField] private float flyDuration = 1.2f;
    [SerializeField] private float arcHeight = 2.5f;
    [SerializeField] private float cameraBackDelay = 2f;

    [Header("UI")]
    [SerializeField] private Button autoKickButton;

    [Header("Effect")]
    [SerializeField] private GameObject confettiPrefab;
    [SerializeField] private float destroyEffectAfter = 4f;

    [Header("Animation")]
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private string speedParameter = "Speed";

    private bool isAutoKicking;
    private int speedHash;

    private void Awake()
    {
        speedHash = Animator.StringToHash(speedParameter);

        if (playerAnimator == null && player != null)
            playerAnimator = player.GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        if (autoKickButton == null) return;

        autoKickButton.onClick.RemoveListener(StartAutoKick);
        autoKickButton.onClick.AddListener(StartAutoKick);
    }

    private void OnDisable()
    {
        if (autoKickButton == null) return;

        autoKickButton.onClick.RemoveListener(StartAutoKick);
    }

    private void StartAutoKick()
    {
        if (isAutoKicking || KickButtonController.IsBallFlying || player == null) return;

        Transform ball = GetFarthestBall();
        if (ball == null)
        {
            Debug.LogWarning("Auto Kick failed: No available ball.");
            return;
        }

        Transform goal = GetNearestGoal(ball);
        if (goal == null)
        {
            Debug.LogWarning("Auto Kick failed: Goal target is missing.");
            return;
        }

        StartCoroutine(AutoKickRoutine(ball, goal));
    }

    private IEnumerator AutoKickRoutine(Transform ball, Transform goal)
    {
        isAutoKicking = true;
        KickButtonController.SetSystemBusy(true);

        if (autoKickButton != null)
            autoKickButton.interactable = false;

        // Tạm tắt điều khiển tay khi Jammo tự chạy.
        if (playerMovementScript != null)
            playerMovementScript.enabled = false;

        yield return MovePlayerToBall(ball);

        SetRunAnimation(0f);
        LookAt(goal);

        yield return new WaitForSeconds(0.15f);

        yield return KickButtonController.FlyBallToGoal(
            ball,
            goal,
            player,
            cameraFollow,
            confettiPrefab,
            flyDuration,
            arcHeight,
            cameraBackDelay,
            destroyEffectAfter
        );

        if (playerMovementScript != null)
            playerMovementScript.enabled = true;

        if (autoKickButton != null)
            autoKickButton.interactable = true;

        KickButtonController.SetSystemBusy(false);
        isAutoKicking = false;
    }

    private IEnumerator MovePlayerToBall(Transform ball)
    {
        while (ball != null)
        {
            Vector3 direction = ball.position - player.position;
            direction.y = 0f;

            if (direction.magnitude <= stopDistanceToBall)
                break;

            Vector3 moveDir = direction.normalized;

            player.position += moveDir * autoMoveSpeed * Time.deltaTime;
            RotateTo(moveDir);
            SetRunAnimation(1f);

            yield return null;
        }
    }

    private Transform GetFarthestBall()
    {
        Transform result = null;
        float farthestDistance = -1f;

        foreach (Transform ball in balls)
        {
            if (ball == null || KickButtonController.KickedBalls.Contains(ball)) continue;

            float distance = Vector3.Distance(player.position, ball.position);

            if (distance > farthestDistance)
            {
                farthestDistance = distance;
                result = ball;
            }
        }

        return result;
    }

    private Transform GetNearestGoal(Transform ball)
    {
        Transform result = null;
        float nearestDistance = Mathf.Infinity;

        foreach (Transform goal in goalTargets)
        {
            if (goal == null) continue;

            float distance = Vector3.Distance(ball.position, goal.position);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                result = goal;
            }
        }

        return result;
    }

    private void RotateTo(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.01f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);

        player.rotation = Quaternion.Slerp(
            player.rotation,
            targetRotation,
            rotateSpeed * Time.deltaTime
        );
    }

    private void LookAt(Transform target)
    {
        if (target == null) return;

        Vector3 direction = target.position - player.position;
        direction.y = 0f;

        RotateTo(direction);
    }

    private void SetRunAnimation(float speed)
    {
        if (playerAnimator != null)
            playerAnimator.SetFloat(speedHash, speed);
    }
}