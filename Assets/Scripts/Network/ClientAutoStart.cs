using System;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

public class ClientAutoStart : MonoBehaviour
{
#if !UNITY_EDITOR
    private async void Start()
    {
        try
        {
            string joinCode = GetJoinCode();

            if (string.IsNullOrWhiteSpace(joinCode))
            {
                Debug.LogError("CLIENT: JOIN CODE NOT PROVIDED");
                return;
            }

            await UnityServices.InitializeAsync();

            Debug.Log("CLIENT: UNITY SERVICES INITIALIZED");

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            Debug.Log("CLIENT: AUTHENTICATION SUCCESS");

            var session =
                await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode);

            Debug.Log("CLIENT: SESSION JOINED");
            Debug.Log("CLIENT: SESSION ID: " + session.Id);
            Debug.Log("CLIENT: JOIN CODE: " + session.Code);
        }
        catch (Exception e)
        {
            Debug.LogError("CLIENT: JOIN ERROR: " + e);
        }
    }

    private string GetJoinCode()
    {
        string[] args = Environment.GetCommandLineArgs();

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-joinCode")
            {
                return args[i + 1].Trim();
            }
        }

        return null;
    }
#endif
}