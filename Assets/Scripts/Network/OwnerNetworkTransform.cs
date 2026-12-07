using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class OwnerNetworkTransform : NetworkTransform
{
    protected override bool OnIsServerAuthoritative()
    {
        return false;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        Debug.Log(
            "NETWORK TRANSFORM CHECK | " +
            "OwnerID: " + NetworkObject.OwnerClientId +
            " | IsOwner: " + IsOwner +
            " | IsServer: " + IsServer +
            " | ServerAuthoritative: " + OnIsServerAuthoritative()
        );
    }
}