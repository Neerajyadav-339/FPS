
using UnityEngine;
using Unity.Netcode;

public class ClientAutoStart : MonoBehaviour
{
    void Start()
    {
#if !UNITY_EDITOR
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.StartClient();
            Debug.Log("Starting as Client...");
        }
        else
        {
            Debug.LogError("NetworkManager not found!");
        }
#endif
    }
}
