using UnityEngine;
using CustomInspector;
using DG.Tweening;
using System.Collections;

/// <summary>
/// Simple player controller for networked multiplayer.
/// This is an example - adapt to your existing PlayerController style.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class NetworkPlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField, Range(0f, 10f)] private float moveSpeed = 5f;
    [SerializeField, Range(0f, 10f)] private float rotationSpeed = 5f;
    [SerializeField, Range(0f, 10f)] private float jumpVelocity = 2f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float groundedOffset = -0.1f;
    [SerializeField] private float groundedCheckRadius = 0.3f;
    [SerializeField] private float movementAnimSmooting = 2f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Animator anim;
    [SerializeField] private LayerMask groundLayer;

    [Header("Network Info")]
    [SerializeField, ReadOnly] private bool isLocalPlayer = true;

    private CharacterController controller;
    private Vector3 velocity;
    private bool isGrounded;
    Vector3 move;

    private bool groundCheckDisabled = false;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (!isLocalPlayer)
            return;

        GroundCheck();
        Jump();
        HandleMovement();
        ApplyGravity();
    }

    private void GroundCheck()
    {
        if (groundCheckDisabled) return;

        Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y + groundedOffset, transform.position.z);
        isGrounded = Physics.CheckSphere(spherePosition, groundedCheckRadius, groundLayer, QueryTriggerInteraction.Ignore);

        anim.SetBool(PlayerConstants.GROUNDED, isGrounded);

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
    }

    private void HandleMovement()
    {
        Vector2 movement = InputManager.Instance.GetPlayerMovement();

        float horizontal = movement.x;
        float vertical = movement.y;

        move = cameraTransform.forward * vertical + cameraTransform.right * horizontal;
        move.y = 0f;

        var animMovement = anim.GetFloat(PlayerConstants.MOVEMENT);

        if (movement == Vector2.zero)
        {
            anim.SetFloat(PlayerConstants.MOVEMENT, Mathf.MoveTowards(animMovement, 0f, Time.deltaTime * movementAnimSmooting));
        }
        else
        {
            anim.SetFloat(PlayerConstants.MOVEMENT, Mathf.MoveTowards(animMovement, 1f, Time.deltaTime * movementAnimSmooting));
        }

        if (move != Vector3.zero)
        {
            move = move.normalized;

            // Rotate player to face movement direction
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Lerp(
                transform.rotation,
                targetRotation,
                Time.deltaTime * rotationSpeed
            );
        }

        controller.Move(move * moveSpeed * Time.deltaTime);
    }

    private void Jump()
    {
        if (InputManager.Instance.GetPlayerJump() && isGrounded)
        {
            StartCoroutine(JumpCoroutine());
        }
    }

    private IEnumerator JumpCoroutine()
    {
        anim.SetTrigger(PlayerConstants.JUMP);
        isGrounded = false;
        groundCheckDisabled = true;
        anim.SetBool(PlayerConstants.GROUNDED, false);

        yield return new WaitForSeconds(0.2f);
        velocity.y = jumpVelocity;

        yield return new WaitForSeconds(0.2f);
        groundCheckDisabled = false;
    }

    private void ApplyGravity()
    {
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    public void SetIsLocalPlayer(bool local)
    {
        isLocalPlayer = local;

        if (!isLocalPlayer)
        {
            enabled = false;
        }
    }

    public Animator GetAnimator() => anim;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y + groundedOffset, transform.position.z);
        Gizmos.DrawWireSphere(spherePosition, groundedCheckRadius);
    }
}
