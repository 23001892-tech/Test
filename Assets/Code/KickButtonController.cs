using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class KickButtonController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private CameraFollow cameraFollow;

    [Header("Balls")]
    [SerializeField] private List<Transform> balls = new List<Transform>();
    [SerializeField] private float kickRange = 2f;

    [Header("Goals")]
    [SerializeField] private List<Transform> goalTargets = new List<Transform>();

    [Header("Kick Settings")]
    [SerializeField] private float flyDuration = 1.2f;
    [SerializeField] private float arcHeight = 2.5f;
    [SerializeField] private float cameraBackDelay = 2f;

    [Header("UI")]
    [SerializeField] private Button kickButton;

    [Header("Effect")]
    [SerializeField] private GameObject confettiPrefab;
    [SerializeField] private float destroyEffectAfter = 4f;

    private Transform nearestBall;

    public static bool IsBallFlying { get; private set; }
    public static bool IsSystemBusy { get; private set; }
    public static readonly HashSet<Transform> KickedBalls = new HashSet<Transform>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        ResetKickState();
    }

    public static void ResetKickState()
    {
        IsBallFlying = false;
        IsSystemBusy = false;
        KickedBalls.Clear();
    }

    public static void SetSystemBusy(bool busy)
    {
        IsSystemBusy = busy;
    }

    private void OnEnable()
    {
        if (kickButton == null) return;

        kickButton.onClick.RemoveListener(KickNearestBall);
        kickButton.onClick.AddListener(KickNearestBall);
    }

    private void OnDisable()
    {
        if (kickButton == null) return;

        kickButton.onClick.RemoveListener(KickNearestBall);
    }

    private void Start()
    {
        ResetKickState();
        SetKickButton(false);
    }

    private void Update()
    {
        if (kickButton == null || player == null || IsBallFlying || IsSystemBusy)
        {
            SetKickButton(false);
            return;
        }

        nearestBall = GetNearestBallInRange();
        SetKickButton(nearestBall != null);
    }

    private Transform GetNearestBallInRange()
    {
        Transform result = null;
        float bestDistance = Mathf.Infinity;

        foreach (Transform ball in balls)
        {
            if (ball == null || KickedBalls.Contains(ball)) continue;

            float distance = Vector3.Distance(player.position, ball.position);

            if (distance <= kickRange && distance < bestDistance)
            {
                bestDistance = distance;
                result = ball;
            }
        }

        return result;
    }

    private void KickNearestBall()
    {
        if (nearestBall == null || IsBallFlying || IsSystemBusy) return;

        Transform targetGoal = GetGoalByPlayerDirection(nearestBall);

        if (targetGoal == null)
        {
            Debug.LogWarning("Kick failed: Goal target is missing.");
            return;
        }

        StartCoroutine(FlyBallToGoal(
            nearestBall,
            targetGoal,
            player,
            cameraFollow,
            confettiPrefab,
            flyDuration,
            arcHeight,
            cameraBackDelay,
            destroyEffectAfter,
            kickButton
        ));
    }

    private Transform GetGoalByPlayerDirection(Transform ball)
    {
        Vector3 kickDir = player.forward;
        kickDir.y = 0f;

        if (kickDir.sqrMagnitude < 0.01f)
            return GetNearestGoal(ball);

        kickDir.Normalize();

        Transform bestGoal = null;
        float bestScore = -999f;

        foreach (Transform goal in goalTargets)
        {
            if (goal == null) continue;

            Vector3 goalDir = goal.position - ball.position;
            goalDir.y = 0f;

            if (goalDir.sqrMagnitude < 0.01f) continue;

            goalDir.Normalize();

            // Dot lớn hơn nghĩa là goal nằm đúng hướng nhìn hơn.
            float score = Vector3.Dot(kickDir, goalDir);

            if (score > bestScore)
            {
                bestScore = score;
                bestGoal = goal;
            }
        }

        return bestGoal != null ? bestGoal : GetNearestGoal(ball);
    }

    private Transform GetNearestGoal(Transform ball)
    {
        Transform result = null;
        float bestDistance = Mathf.Infinity;

        foreach (Transform goal in goalTargets)
        {
            if (goal == null) continue;

            float distance = Vector3.Distance(ball.position, goal.position);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                result = goal;
            }
        }

        return result;
    }

    public static IEnumerator FlyBallToGoal(
        Transform ball,
        Transform goal,
        Transform player,
        CameraFollow cameraFollow,
        GameObject confettiPrefab,
        float duration,
        float arcHeight,
        float cameraBackDelay,
        float destroyEffectAfter,
        Button buttonToHide = null
    )
    {
        if (ball == null || goal == null) yield break;

        IsBallFlying = true;

        if (buttonToHide != null)
            buttonToHide.gameObject.SetActive(false);

        StopBallPhysics(ball);

        if (cameraFollow != null)
            cameraFollow.SetTarget(ball);

        Vector3 start = ball.position;
        Vector3 end = goal.position;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);

            Vector3 pos = Vector3.Lerp(start, end, t);

            // Tạo đường cong cho bóng bay.
            pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            ball.position = pos;
            yield return null;
        }

        ball.position = end;
        KickedBalls.Add(ball);

        SpawnConfetti(confettiPrefab, end, destroyEffectAfter);

        yield return new WaitForSeconds(cameraBackDelay);

        if (cameraFollow != null && player != null)
            cameraFollow.SetTarget(player);

        IsBallFlying = false;
    }

    private static void StopBallPhysics(Transform ball)
    {
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb == null) return;

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.isKinematic = true;
    }

    private static void SpawnConfetti(GameObject prefab, Vector3 position, float destroyAfter)
    {
        if (prefab == null)
        {
            Debug.LogWarning("Confetti Prefab is not assigned.");
            return;
        }

        GameObject effect = Instantiate(
            prefab,
            position + Vector3.up * 1.2f,
            Quaternion.identity
        );

        effect.SetActive(true);

        // Phòng trường hợp prefab chưa bật Play On Awake.
        foreach (ParticleSystem particle in effect.GetComponentsInChildren<ParticleSystem>())
        {
            particle.Clear();
            particle.Play();
        }

        Destroy(effect, destroyAfter);
    }

    private void SetKickButton(bool active)
    {
        if (kickButton != null)
            kickButton.gameObject.SetActive(active);
    }
}