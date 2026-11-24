using Unity.Netcode;
using UnityEngine;

public class NetworkSpawnDebug : MonoBehaviour
{
    private void Start()
    {
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log("=================================");
        Debug.Log("CLIENT CONNECTED: " + clientId);

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(
            clientId, out NetworkClient client))
        {
            if (client.PlayerObject != null)
            {
                Debug.Log("PLAYER SPAWNED: " + client.PlayerObject.name);
                Debug.Log("PLAYER OBJECT ID: " +
                          client.PlayerObject.NetworkObjectId);
            }
            else
            {
                Debug.LogWarning(
                    "CLIENT CONNECTED BUT PLAYER OBJECT IS NULL!");
            }
        }
        else
        {
            Debug.LogWarning(
                "CLIENT CONNECTED BUT NOT FOUND IN ConnectedClients!");
        }

        Debug.Log("=================================");
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -=
                OnClientConnected;
        }
    }
}