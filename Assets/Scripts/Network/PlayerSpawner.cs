using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    public static PlayerSpawner Instance { get; private set; }

    [Header("Player Prefab")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Team Spawn Points")]
    [SerializeField] private Transform[] teamRedSpawnPoints;
    [SerializeField] private Transform[] teamBlueSpawnPoints;

    [Header("Fallback Settings (Used if Spawn Arrays Are Empty)")]
    [SerializeField] private float defaultSpawnY = 2.5f;
    [SerializeField] private float fallbackTeamOffsetX = 15f;
    [SerializeField] private float fallbackSpacingZ = 3f;

    private int nextRedIndex = 0;
    private int nextBlueIndex = 0;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Only auto-spawn immediately if no TeamLobbyManager exists in the scene
        if (TeamLobbyManager.Instance == null &&
            NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsServer)
        {
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                SpawnPlayerForClient(clientId);
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SpawnAllLobbyPlayers()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        List<ulong> clientIds = new List<ulong>(NetworkManager.Singleton.ConnectedClientsIds);
        Debug.Log($"SERVER: SpawnAllLobbyPlayers called for {clientIds.Count} connected client(s).");

        foreach (ulong clientId in clientIds)
        {
            try
            {
                SpawnPlayerForClient(clientId);
            }
            catch (Exception e)
            {
                Debug.LogError($"PlayerSpawner: Failed to spawn Client {clientId}: {e}");
            }
        }
    }
    public void GetSpawnPositionAndRotation(TeamType team, out Vector3 spawnPos, out Quaternion spawnRot)
    {
        if (team == TeamType.TeamRed)
        {
            if (teamRedSpawnPoints != null && teamRedSpawnPoints.Length > 0)
            {
                Transform pt = teamRedSpawnPoints[nextRedIndex % teamRedSpawnPoints.Length];
                spawnPos = pt.position;
                spawnRot = pt.rotation;
            }
            else
            {
                spawnPos = new Vector3(-fallbackTeamOffsetX, defaultSpawnY, (nextRedIndex % 4) * fallbackSpacingZ);
                spawnRot = Quaternion.Euler(0f, 90f, 0f);
            }
            nextRedIndex++;
        }
        else
        {
            if (teamBlueSpawnPoints != null && teamBlueSpawnPoints.Length > 0)
            {
                Transform pt = teamBlueSpawnPoints[nextBlueIndex % teamBlueSpawnPoints.Length];
                spawnPos = pt.position;
                spawnRot = pt.rotation;
            }
            else
            {
                spawnPos = new Vector3(fallbackTeamOffsetX, defaultSpawnY, (nextBlueIndex % 4) * fallbackSpacingZ);
                spawnRot = Quaternion.Euler(0f, -90f, 0f);
            }
            nextBlueIndex++;
        }
    }

    // Backwards-compatible overload
    public void GetSpawnPositionAndRotation(out Vector3 spawnPos, out Quaternion spawnRot)
    {
        GetSpawnPositionAndRotation(TeamType.TeamRed, out spawnPos, out spawnRot);
    }

    public void SpawnPlayerForClient(ulong clientId)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        if (playerPrefab == null)
        {
            Debug.LogError("PlayerSpawner: Player Prefab is not assigned!");
            return;
        }

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
            client.PlayerObject != null)
        {
            return;
        }

        TeamType assignedTeam = TeamLobbyManager.Instance != null
            ? TeamLobbyManager.Instance.GetPlayerTeam(clientId)
            : TeamType.TeamRed;

        if (assignedTeam == TeamType.None)
        {
            assignedTeam = clientId == NetworkManager.ServerClientId ? TeamType.TeamRed : TeamType.TeamBlue;
        }

        GetSpawnPositionAndRotation(assignedTeam, out Vector3 spawnPos, out Quaternion spawnRot);

        GameObject playerInstance = Instantiate(playerPrefab, spawnPos, spawnRot);
        NetworkObject networkObject = playerInstance.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError("PlayerSpawner: Player Prefab is missing a NetworkObject!");
            Destroy(playerInstance);
            return;
        }

        networkObject.SpawnAsPlayerObject(clientId, destroyWithScene: true);
        Debug.Log($"SERVER: Spawned Player for Client {clientId} on {assignedTeam} at {spawnPos}");

        PlayerTeam playerTeam = playerInstance.GetComponent<PlayerTeam>();
        if (playerTeam != null)
        {
            playerTeam.SetTeamOnServer(assignedTeam);
        }
    }
}
