using UnityEngine;

/// <summary>
/// Handles smooth interpolation for remote players.
/// Buffers network updates and smoothly transitions between positions.
/// </summary>
public class NetworkPlayer : MonoBehaviour
{
    [SerializeField] private Animator anim;
    private string playerId;
    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private AnimatorState animState = new AnimatorState
    {
        grounded = true,
        movement = 0
    };
    private float interpolationSpeed;

    private bool hasTarget = false;

    /// <summary>
    /// Initializes the network player with ID and interpolation settings.
    /// </summary>
    public void Initialize(string id, float interpolationDelay)
    {
        playerId = id;
        interpolationSpeed = 1f / interpolationDelay;
        targetPosition = transform.position;
        targetRotation = transform.rotation;
    }

    /// <summary>
    /// Updates the target transform received from the server.
    /// </summary>
    public void UpdateTargetTransform(Vector3 position, Quaternion rotation, AnimatorState animState)
    {
        // Debug.Log($"animState: {animState.grounded}, {animState.movement}");
        Debug.Log($"UpdateTargetTransform: {position}, {rotation}");

        targetPosition = position;
        targetRotation = rotation;
        this.animState = animState;
        hasTarget = true;
    }

    private void Update()
    {
        if (!hasTarget)
            return;

        // Smooth interpolation to target position and rotation
        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            Time.deltaTime * interpolationSpeed
        );

        transform.rotation = Quaternion.Lerp(
            transform.rotation,
            targetRotation,
            Time.deltaTime * interpolationSpeed
        );

        // Debug.Log($"animStateUpdate: {animState.grounded}, {animState.movement}");

        anim.SetBool(PlayerConstants.GROUNDED, animState.grounded);
        anim.SetFloat(PlayerConstants.MOVEMENT, animState.movement);
    }

    public string GetPlayerId() => playerId;
}
