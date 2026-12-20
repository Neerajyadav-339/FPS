using System;
using UnityEngine;
using UnityEngine.Serialization;
using Unity.Netcode;

public enum TeamType : byte
{
    None = 0,
    TeamRed = 1,
    TeamBlue = 2
}

public struct LobbyPlayerState : INetworkSerializable, IEquatable<LobbyPlayerState>
{
    public ulong ClientId;
    public byte Team;

    public TeamType TeamType => (TeamType)Team;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref Team);
    }

    public bool Equals(LobbyPlayerState other)
    {
        return ClientId == other.ClientId && Team == other.Team;
    }
}

public class TeamLobbyManager : NetworkBehaviour
{
    public static TeamLobbyManager Instance { get; private set; }

    [Header("Team Rules")]
    [SerializeField] private int maxPlayersPerTeam = 4;

    [FormerlySerializedAs("allowSoloTestInEditor")]
    [Tooltip("Lets a single player start solo (1v0) for Unity Play / Editor testing. Uncheck to require at least 1v1.")]
    [SerializeField] private bool allowSoloMatch = true;

    private NetworkList<LobbyPlayerState> lobbyPlayers;

    private readonly NetworkVariable<bool> networkIsMatchStarted = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public NetworkList<LobbyPlayerState> LobbyPlayers => lobbyPlayers;
    public int MaxPlayersPerTeam => maxPlayersPerTeam;
    public bool IsMatchStarted => networkIsMatchStarted.Value;

    public event Action OnLobbyUpdated;
    public event Action OnMatchStarted;

    private void Awake()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Instance = this;
        lobbyPlayers = new NetworkList<LobbyPlayerState>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        lobbyPlayers.OnListChanged += HandleLobbyListChanged;
        networkIsMatchStarted.OnValueChanged += HandleMatchStartedChanged;

        if (IsServer)
        {
            NetworkManager.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;

            if (NetworkManager.SceneManager != null)
            {
                NetworkManager.SceneManager.OnSynchronizeComplete += HandleClientSynchronizeComplete;
                NetworkManager.SceneManager.OnLoadComplete += HandleClientLoadedScene;
            }

            foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
            {
                RegisterPlayerOnServer(clientId);
            }
        }
        else
        {
            RequestRegisterInLobbyRpc();
        }

        OnLobbyUpdated?.Invoke();
        if (networkIsMatchStarted.Value)
        {
            OnMatchStarted?.Invoke();
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        lobbyPlayers.OnListChanged -= HandleLobbyListChanged;
        networkIsMatchStarted.OnValueChanged -= HandleMatchStartedChanged;

        if (IsServer && NetworkManager != null)
        {
            NetworkManager.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;

            if (NetworkManager.SceneManager != null)
            {
                NetworkManager.SceneManager.OnSynchronizeComplete -= HandleClientSynchronizeComplete;
                NetworkManager.SceneManager.OnLoadComplete -= HandleClientLoadedScene;
            }
        }
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        lobbyPlayers?.Dispose();
        if (Instance == this) Instance = null;
    }

    // =========================================================
    // SERVER ROSTER & TEAM ASSIGNMENT
    // =========================================================

    private void HandleClientConnected(ulong clientId)
    {
        if (!IsServer) return;

        RegisterPlayerOnServer(clientId);

        if (networkIsMatchStarted.Value && PlayerSpawner.Instance != null)
        {
            PlayerSpawner.Instance.SpawnPlayerForClient(clientId);
        }
    }

    private void HandleClientSynchronizeComplete(ulong clientId)
    {
        if (!IsServer) return;

        RegisterPlayerOnServer(clientId);

        if (networkIsMatchStarted.Value && PlayerSpawner.Instance != null)
        {
            PlayerSpawner.Instance.SpawnPlayerForClient(clientId);
        }
    }

    private void HandleClientLoadedScene(ulong clientId, string sceneName, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (!IsServer || sceneName != gameObject.scene.name) return;

        RegisterPlayerOnServer(clientId);

        if (networkIsMatchStarted.Value && PlayerSpawner.Instance != null)
        {
            PlayerSpawner.Instance.SpawnPlayerForClient(clientId);
        }
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        if (!IsServer) return;

        for (int i = lobbyPlayers.Count - 1; i >= 0; i--)
        {
            if (lobbyPlayers[i].ClientId == clientId)
            {
                lobbyPlayers.RemoveAt(i);
                break;
            }
        }
    }

    private void RegisterPlayerOnServer(ulong clientId)
    {
        if (!IsServer) return;

        for (int i = 0; i < lobbyPlayers.Count; i++)
        {
            if (lobbyPlayers[i].ClientId == clientId)
                return;
        }

        GetTeamCounts(out int redCount, out int blueCount);

        TeamType assignedTeam;
        if (redCount <= blueCount && redCount < maxPlayersPerTeam)
            assignedTeam = TeamType.TeamRed;
        else if (blueCount < maxPlayersPerTeam)
            assignedTeam = TeamType.TeamBlue;
        else if (redCount < maxPlayersPerTeam)
            assignedTeam = TeamType.TeamRed;
        else
            assignedTeam = TeamType.None;

        lobbyPlayers.Add(new LobbyPlayerState
        {
            ClientId = clientId,
            Team = (byte)assignedTeam
        });

        Debug.Log($"LOBBY: Registered Player {clientId} on {assignedTeam}");
    }

    [Rpc(SendTo.Server)]
    public void RequestSwitchTeamRpc(byte requestedTeamByte, RpcParams rpcParams = default)
    {
        if (networkIsMatchStarted.Value) return;

        ulong senderId = rpcParams.Receive.SenderClientId;
        TeamType requestedTeam = (TeamType)requestedTeamByte;

        if (requestedTeam != TeamType.TeamRed && requestedTeam != TeamType.TeamBlue)
            return;

        int playerIndex = -1;
        for (int i = 0; i < lobbyPlayers.Count; i++)
        {
            if (lobbyPlayers[i].ClientId == senderId)
            {
                playerIndex = i;
                break;
            }
        }

        if (playerIndex == -1) return;
        if (lobbyPlayers[playerIndex].TeamType == requestedTeam) return;

        GetTeamCounts(out int redCount, out int blueCount);
        int targetTeamCount = requestedTeam == TeamType.TeamRed ? redCount : blueCount;

        if (targetTeamCount >= maxPlayersPerTeam)
        {
            Debug.LogWarning($"Cannot switch Player {senderId}: {requestedTeam} is full ({maxPlayersPerTeam}/{maxPlayersPerTeam}).");
            return;
        }

        LobbyPlayerState updated = lobbyPlayers[playerIndex];
        updated.Team = (byte)requestedTeam;
        lobbyPlayers[playerIndex] = updated;
    }

    public bool CanStartMatch()
    {
        if (networkIsMatchStarted.Value) return false;

        GetTeamCounts(out int redCount, out int blueCount);

        if (allowSoloMatch && (redCount + blueCount) >= 1)
            return true;

        return redCount >= 1 && blueCount >= 1;
    }

    public void StartMatchAsHost()
    {
        if (!IsServer || !CanStartMatch()) return;

        networkIsMatchStarted.Value = true;
        NotifyMatchStartedRpc();

        // Spawn players first so all clients enter gameplay immediately
        PlayerSpawner.Instance?.SpawnAllLobbyPlayers();

        // Spawn map weapons staggered over time so the transport buffer never spikes
        WeaponSpawner.Instance?.SpawnAllWeapons();
    }

    [Rpc(SendTo.Everyone)]
    private void NotifyMatchStartedRpc()
    {
        OnMatchStarted?.Invoke();
    }

    // =========================================================
    // QUERIES & HELPERS
    // =========================================================

    public void GetTeamCounts(out int redCount, out int blueCount)
    {
        redCount = 0;
        blueCount = 0;

        if (lobbyPlayers == null) return;

        for (int i = 0; i < lobbyPlayers.Count; i++)
        {
            if (lobbyPlayers[i].TeamType == TeamType.TeamRed) redCount++;
            else if (lobbyPlayers[i].TeamType == TeamType.TeamBlue) blueCount++;
        }
    }

    public string GetMatchupLabel()
    {
        GetTeamCounts(out int redCount, out int blueCount);
        return $"{redCount}v{blueCount}";
    }

    public TeamType GetPlayerTeam(ulong clientId)
    {
        if (lobbyPlayers == null) return TeamType.None;

        for (int i = 0; i < lobbyPlayers.Count; i++)
        {
            if (lobbyPlayers[i].ClientId == clientId)
                return lobbyPlayers[i].TeamType;
        }

        return TeamType.None;
    }

    public TeamType GetLocalPlayerTeam()
    {
        if (NetworkManager.Singleton == null) return TeamType.None;
        return GetPlayerTeam(NetworkManager.Singleton.LocalClientId);
    }

    public bool AreTeammates(ulong clientA, ulong clientB)
    {
        if (clientA == clientB) return true;

        TeamType teamA = GetPlayerTeam(clientA);
        TeamType teamB = GetPlayerTeam(clientB);

        return teamA != TeamType.None && teamA == teamB;
    }

    private void HandleLobbyListChanged(NetworkListEvent<LobbyPlayerState> changeEvent)
    {
        OnLobbyUpdated?.Invoke();
    }

    private void HandleMatchStartedChanged(bool previousValue, bool newValue)
    {
        if (newValue)
        {
            OnMatchStarted?.Invoke();
        }
    }

    [Rpc(SendTo.Server)]
    private void RequestRegisterInLobbyRpc(RpcParams rpcParams = default)
    {
        ulong senderId = rpcParams.Receive.SenderClientId;
        RegisterPlayerOnServer(senderId);

        if (networkIsMatchStarted.Value && PlayerSpawner.Instance != null)
        {
            PlayerSpawner.Instance.SpawnPlayerForClient(senderId);
        }
    }
}
