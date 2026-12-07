using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class PlayerSpawner : MonoBehaviour
{
    [Header("Player Prefab")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Spawn Settings")]
    [Tooltip("Optional: Assign empty GameObjects in FPS-Main. If empty, fallback positions using Default Spawn Y are used.")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float defaultSpawnY = 2.5f;
    [SerializeField] private float fallbackSpacing = 3f;

    private int nextSpawnIndex = 0;

    private void OnEnable()
    {
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsServer &&
            NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadComplete += HandleClientSceneLoaded;
        }
    }

    private void Start()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        // Catches the Host (or any client) that finished loading before Start() ran
        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            SpawnPlayerForClient(clientId);
        }
    }

    private void OnDisable()
    {
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadComplete -= HandleClientSceneLoaded;
        }
    }

    private void HandleClientSceneLoaded(ulong clientId, string sceneName, LoadSceneMode loadSceneMode)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        if (sceneName != gameObject.scene.name)
            return;

        SpawnPlayerForClient(clientId);
    }

    private void SpawnPlayerForClient(ulong clientId)
    {
        if (playerPrefab == null)
        {
            Debug.LogError("PlayerSpawner: Player Prefab is not assigned in the Inspector!");
            return;
        }

        // Prevent double-spawning if this client already has an active player
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
            client.PlayerObject != null)
        {
            return;
        }

        Vector3 spawnPos;
        Quaternion spawnRot = Quaternion.identity;

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Transform point = spawnPoints[nextSpawnIndex % spawnPoints.Length];
            spawnPos = point.position;
            spawnRot = point.rotation;
        }
        else
        {
            // Fallback: spaces players 3 units apart on X at y = 2.5
            spawnPos = new Vector3(nextSpawnIndex * fallbackSpacing, defaultSpawnY, 0f);
        }

        nextSpawnIndex++;

        GameObject playerInstance = Instantiate(playerPrefab, spawnPos, spawnRot);
        NetworkObject networkObject = playerInstance.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError("PlayerSpawner: Player Prefab is missing a NetworkObject component!");
            Destroy(playerInstance);
            return;
        }

        // destroyWithScene = true cleans up players automatically if returning to Start-Menu
        networkObject.SpawnAsPlayerObject(clientId, destroyWithScene: true);

        Debug.Log($"SPAWNED PLAYER | ClientId: {clientId} | Pos: {spawnPos}");
    }
}