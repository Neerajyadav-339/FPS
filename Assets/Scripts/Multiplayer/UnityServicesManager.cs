using System;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

public class UnityServicesManager : MonoBehaviour
{
#if UNITY_EDITOR

    private async void Start()
    {
        try
        {
            await UnityServices.InitializeAsync();

            Debug.Log("UNITY SERVICES INITIALIZED");

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            Debug.Log("AUTHENTICATION SUCCESS");

            var options = new SessionOptions
            {
                MaxPlayers = 10
            }.WithRelayNetwork();

            var session =
                await MultiplayerService.Instance.CreateSessionAsync(options);

            Debug.Log("ONLINE SESSION CREATED");
            Debug.Log("JOIN CODE: " + session.Code);
            Debug.Log("SESSION ID: " + session.Id);
            Debug.Log("IS HOST: " + session.IsHost);

            Debug.Log("SESSION NETWORK STATE: " + session.Network.State);
        }
        catch (Exception e)
        {
            Debug.LogError("HOST SESSION ERROR: " + e);
        }
    }

#endif
}