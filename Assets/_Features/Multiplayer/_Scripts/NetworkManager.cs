using System;
using System.Collections.Generic;
using UnityEngine;
using NativeWebSocket;
using Newtonsoft.Json;
using CustomInspector;

/// <summary>
/// Manages network connections and synchronization with the Node.js server.
/// Handles player spawning, transform updates, and network messages.
/// </summary>
public class NetworkManager : MonoBehaviour
{
    public static NetworkManager Instance { get; private set; }

    [Header("Network Settings")]
    [SerializeField] private string serverUrl = "ws://localhost:3000";
    [SerializeField] private float sendRate = 20f; // Updates per second
    [SerializeField] private float interpolationDelay = 0.1f;
    [SerializeField] private bool devMode = false;
    [SerializeField, ShowIf(nameof(devMode))] private string devServerUrl = "ws://localhost:3000";

    [Header("Prefabs")]
    [SerializeField] private GameObject localPlayerPrefab;
    [SerializeField] private GameObject remotePlayerPrefab;

    private WebSocket websocket;
    private Dictionary<string, NetworkPlayer> networkPlayers = new Dictionary<string, NetworkPlayer>();
    private GameObject localPlayerObject;
    private string localPlayerId;
    private float sendTimer;
    private bool isConnected = false;

    public bool IsConnected => isConnected;
    public string LocalPlayerId => localPlayerId;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private async void Start()
    {
        await ConnectToServer();
    }

    /// <summary>
    /// Establishes WebSocket connection to the Node.js server.
    /// </summary>
    private async System.Threading.Tasks.Task ConnectToServer()
    {
        websocket = new WebSocket(devMode ? devServerUrl : serverUrl);

        websocket.OnOpen += () =>
        {
            Debug.Log("Connected to server!");
            isConnected = true;
        };

        websocket.OnError += (e) =>
        {
            Debug.LogError($"WebSocket Error: {e}");
            isConnected = false;
        };

        websocket.OnClose += (e) =>
        {
            Debug.Log($"Connection closed: {e}");
            isConnected = false;
        };

        websocket.OnMessage += (bytes) =>
        {
            string message = System.Text.Encoding.UTF8.GetString(bytes);
            HandleServerMessage(message);
        };

        await websocket.Connect();
    }

    private void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        websocket?.DispatchMessageQueue();
#endif

        if (isConnected && localPlayerObject != null)
        {
            sendTimer += Time.deltaTime;
            if (sendTimer >= 1f / sendRate)
            {
                SendPlayerTransform();
                sendTimer = 0f;
            }
        }
    }

    /// <summary>
    /// Handles incoming messages from the server.
    /// </summary>
    private void HandleServerMessage(string message)
    {
        // try
        // {
        NetworkMessage netMsg = JsonConvert.DeserializeObject<NetworkMessage>(message);

        Debug.Log($"Received message: {netMsg.type}");

        switch (netMsg.type)
        {
            case "init":
                HandleInit(netMsg.data);
                break;
            case "playerJoined":
                HandlePlayerJoined(netMsg.data);
                break;
            case "playerLeft":
                HandlePlayerLeft(netMsg.data);
                break;
            case "playerUpdate":
                HandlePlayerUpdate(netMsg.data);
                break;
            case "existingPlayers":
                HandleExistingPlayers(netMsg.data);
                break;
            case "doorStateChanged":
                HandleDoorStateChanged(netMsg.data);
                break;
        }
        // }
        // catch (Exception e)
        // {
        //     Debug.LogError($"Error parsing message: {e.Message}");
        // }
    }

    /// <summary>
    /// Handles initialization message from server, spawns local player.
    /// </summary>
    private void HandleInit(string data)
    {
        InitData initData = JsonConvert.DeserializeObject<InitData>(data);
        localPlayerId = initData.playerId;

        Vector3 spawnPos = new Vector3(
            initData.position.x,
            initData.position.y,
            initData.position.z
        );

        localPlayerObject = Instantiate(localPlayerPrefab, spawnPos, Quaternion.identity);
        localPlayerObject.name = $"LocalPlayer_{localPlayerId}";
        localPlayerObject.SetActive(true);

        ConnectingUI.Instance.Hide();

        Debug.Log($"Local player spawned with ID: {localPlayerId}");
    }

    /// <summary>
    /// Handles new player joining the game.
    /// </summary>
    private void HandlePlayerJoined(string data)
    {
        PlayerData playerData = JsonConvert.DeserializeObject<PlayerData>(data);

        if (playerData.playerId == localPlayerId)
            return;

        SpawnRemotePlayer(playerData);
    }

    /// <summary>
    /// Handles player leaving the game.
    /// </summary>
    private void HandlePlayerLeft(string data)
    {
        PlayerLeftData leftData = JsonConvert.DeserializeObject<PlayerLeftData>(data);

        if (networkPlayers.TryGetValue(leftData.playerId, out NetworkPlayer player))
        {
            Destroy(player.gameObject);
            networkPlayers.Remove(leftData.playerId);
            Debug.Log($"Player {leftData.playerId} left the game");
        }
    }

    /// <summary>
    /// Handles existing players data when joining a game in progress.
    /// </summary>
    private void HandleExistingPlayers(string data)
    {
        ExistingPlayersData existingData = JsonConvert.DeserializeObject<ExistingPlayersData>(data);

        foreach (var playerData in existingData.players)
        {
            if (playerData.playerId != localPlayerId)
            {
                SpawnRemotePlayer(playerData);
            }
        }
    }

    /// <summary>
    /// Spawns a remote player in the scene.
    /// </summary>
    private void SpawnRemotePlayer(PlayerData playerData)
    {
        Vector3 position = new Vector3(
            playerData.position.x,
            playerData.position.y,
            playerData.position.z
        );

        Quaternion rotation = Quaternion.Euler(
            playerData.rotation.x,
            playerData.rotation.y,
            playerData.rotation.z
        );

        GameObject remotePlayer = Instantiate(remotePlayerPrefab, position, rotation);
        remotePlayer.name = $"RemotePlayer_{playerData.playerId}";
        remotePlayer.SetActive(true);

        NetworkPlayer networkPlayer = remotePlayer.GetComponentInChildren<NetworkPlayer>();

        networkPlayer.Initialize(playerData.playerId, interpolationDelay);
        networkPlayers[playerData.playerId] = networkPlayer;

        Debug.Log($"Remote player {playerData.playerId} spawned");
    }

    /// <summary>
    /// Handles transform updates from other players.
    /// </summary>
    private void HandlePlayerUpdate(string data)
    {
        PlayerData playerData = JsonConvert.DeserializeObject<PlayerData>(data);

        if (playerData.playerId == localPlayerId)
            return;

        if (networkPlayers.TryGetValue(playerData.playerId, out NetworkPlayer player))
        {
            Vector3 position = new Vector3(
                playerData.position.x,
                playerData.position.y,
                playerData.position.z
            );

            Quaternion rotation = Quaternion.Euler(
                playerData.rotation.x,
                playerData.rotation.y,
                playerData.rotation.z
            );

            AnimatorState animState = new AnimatorState
            {
                grounded = playerData.animState.grounded,
                movement = playerData.animState.movement
            };

            player.UpdateTargetTransform(position, rotation, animState);
        }
    }

    /// <summary>
    /// Handles door state changes from the server.
    /// </summary>
    private void HandleDoorStateChanged(string data)
    {
        DoorStateData doorData = JsonConvert.DeserializeObject<DoorStateData>(data);

        // Find the door in the scene and update its state
        NetworkDoor[] doors = FindObjectsOfType<NetworkDoor>();
        foreach (var door in doors)
        {
            if (door.DoorId == doorData.doorId)
            {
                door.SetDoorState(doorData.isOpen, false); // false = don't send to server
                break;
            }
        }
    }

    /// <summary>
    /// Sends local player transform to the server.
    /// </summary>
    private async void SendPlayerTransform()
    {
        if (localPlayerObject == null)
            return;


        NetworkPlayerController localController = localPlayerObject.GetComponentInChildren<NetworkPlayerController>();
        Transform playerTransform = localController.transform;

        var localAnimator = localController.GetAnimator();

        var updateData = new
        {
            type = "playerUpdate",
            data = new
            {
                playerId = localPlayerId,
                position = new
                {
                    x = playerTransform.position.x,
                    y = playerTransform.position.y,
                    z = playerTransform.position.z
                },
                rotation = new
                {
                    x = playerTransform.eulerAngles.x,
                    y = playerTransform.eulerAngles.y,
                    z = playerTransform.eulerAngles.z
                },
                animState = new
                {
                    movement = localAnimator.GetFloat(PlayerConstants.MOVEMENT),
                    grounded = localAnimator.GetBool(PlayerConstants.GROUNDED)
                }
            }
        };

        string json = JsonConvert.SerializeObject(updateData);
        await SendMessage(json);
    }

    /// <summary>
    /// Sends a door interaction to the server.
    /// </summary>
    public async void SendDoorInteraction(string doorId, bool isOpen)
    {
        var doorData = new
        {
            type = "doorInteraction",
            data = new
            {
                doorId = doorId,
                playerId = localPlayerId,
                isOpen = isOpen
            }
        };

        string json = JsonConvert.SerializeObject(doorData);
        await SendMessage(json);
    }

    /// <summary>
    /// Sends a message to the server.
    /// </summary>
    private async System.Threading.Tasks.Task SendMessage(string message)
    {
        if (websocket != null && websocket.State == WebSocketState.Open)
        {
            await websocket.SendText(message);
        }
    }

    private async void OnApplicationQuit()
    {
        if (websocket != null)
        {
            await websocket.Close();
        }
    }

    private void OnDestroy()
    {
        if (websocket != null)
        {
            websocket.CancelConnection();
        }
    }
}

// Network Message Structures
[Serializable]
public class NetworkMessage
{
    public string type;
    public string data;
}

[Serializable]
public class InitData
{
    public string playerId;
    public PositionData position;
}

[Serializable]
public class PlayerData
{
    public string playerId;
    public PositionData position;
    public RotationData rotation;
    public AnimatorState animState;
}

[Serializable]
public class PositionData
{
    public float x;
    public float y;
    public float z;
}

[Serializable]
public class RotationData
{
    public float x;
    public float y;
    public float z;
}

[Serializable]
public class AnimatorState
{
    public float movement;
    public bool grounded;
}

[Serializable]
public class PlayerLeftData
{
    public string playerId;
}

[Serializable]
public class ExistingPlayersData
{
    public List<PlayerData> players;
}

[Serializable]
public class DoorStateData
{
    public string doorId;
    public bool isOpen;
    public string playerId;
}
