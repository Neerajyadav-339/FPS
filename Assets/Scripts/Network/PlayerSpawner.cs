using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class PlayerSpawner : MonoBehaviour
{
    public static PlayerSpawner Instance { get; private set; }

    [Header("Player Prefab")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float defaultSpawnY = 2.5f;
    [SerializeField] private float fallbackSpacing = 3f;

    private int nextSpawnIndex = 0;

    private void Awake()
    {
        Instance = this;
    }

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

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void HandleClientSceneLoaded(ulong clientId, string sceneName, LoadSceneMode loadSceneMode)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (sceneName != gameObject.scene.name) return;

        SpawnPlayerForClient(clientId);
    }

    public void GetSpawnPositionAndRotation(out Vector3 spawnPos, out Quaternion spawnRot)
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Transform point = spawnPoints[nextSpawnIndex % spawnPoints.Length];
            spawnPos = point.position;
            spawnRot = point.rotation;
        }
        else
        {
            spawnPos = new Vector3((nextSpawnIndex % 6) * fallbackSpacing, defaultSpawnY, 0f);
            spawnRot = Quaternion.identity;
        }

        nextSpawnIndex++;
    }

    private void SpawnPlayerForClient(ulong clientId)
    {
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

        GetSpawnPositionAndRotation(out Vector3 spawnPos, out Quaternion spawnRot);

        GameObject playerInstance = Instantiate(playerPrefab, spawnPos, spawnRot);
        NetworkObject networkObject = playerInstance.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError("PlayerSpawner: Player Prefab is missing a NetworkObject!");
            Destroy(playerInstance);
            return;
        }

        networkObject.SpawnAsPlayerObject(clientId, destroyWithScene: true);
    }
}