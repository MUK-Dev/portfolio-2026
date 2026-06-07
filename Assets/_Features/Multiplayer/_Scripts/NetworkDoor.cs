using System;
using UnityEngine;
using CustomInspector;

/// <summary>
/// Handles networked door interactions.
/// Synchronizes door state across all connected clients.
/// </summary>
public class NetworkDoor : MonoBehaviour
{
    [Header("Door Settings")]
    [SerializeField] private string doorId;
    [SerializeField] private Transform doorTransform;
    [SerializeField, Range(0f, 5f)] private float openSpeed = 2f;
    [SerializeField] private Vector3 openRotation = new Vector3(0, 90, 0);
    [SerializeField] private Vector3 closedRotation = new Vector3(0, 0, 0);

    [Header("Interaction")]
    [SerializeField, Range(0f, 10f)] private float interactionDistance = 3f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("State")]
    [SerializeField, ReadOnly] private bool isOpen = false;
    [SerializeField, ReadOnly] private bool isInteractable = false;

    private Quaternion targetRotation;
    private Transform playerTransform;

    public string DoorId => doorId;

    private void Awake()
    {
        if (string.IsNullOrEmpty(doorId))
        {
            doorId = Guid.NewGuid().ToString();
        }

        targetRotation = Quaternion.Euler(closedRotation);
        if (doorTransform == null)
        {
            doorTransform = transform;
        }
    }

    private void Start()
    {
        // Try to find the local player
        GameObject localPlayer = GameObject.Find($"LocalPlayer_{NetworkManager.Instance.LocalPlayerId}");
        if (localPlayer != null)
        {
            playerTransform = localPlayer.transform;
        }
    }

    private void Update()
    {
        // Smooth door movement
        doorTransform.localRotation = Quaternion.Lerp(
            doorTransform.localRotation,
            targetRotation,
            Time.deltaTime * openSpeed
        );

        // Check if player is in range
        CheckPlayerInteraction();
    }

    /// <summary>
    /// Checks if the player is in range and handles interaction input.
    /// </summary>
    private void CheckPlayerInteraction()
    {
        if (playerTransform == null)
            return;

        float distance = Vector3.Distance(transform.position, playerTransform.position);
        isInteractable = distance <= interactionDistance;

        if (isInteractable && Input.GetKeyDown(interactKey))
        {
            ToggleDoor();
        }
    }

    /// <summary>
    /// Toggles the door state and sends to server.
    /// </summary>
    private void ToggleDoor()
    {
        bool newState = !isOpen;
        SetDoorState(newState, true);
    }

    /// <summary>
    /// Sets the door state.
    /// </summary>
    /// <param name="open">Whether the door should be open or closed.</param>
    /// <param name="sendToServer">Whether to send this state change to the server.</param>
    public void SetDoorState(bool open, bool sendToServer = true)
    {
        isOpen = open;
        targetRotation = isOpen ? Quaternion.Euler(openRotation) : Quaternion.Euler(closedRotation);

        if (sendToServer && NetworkManager.Instance != null)
        {
            NetworkManager.Instance.SendDoorInteraction(doorId, isOpen);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isInteractable ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
