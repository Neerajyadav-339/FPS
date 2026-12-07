using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

public class ClientAutoStart : MonoBehaviour
{
    [SerializeField] private TMP_InputField joinCodeInput;

    public async void JoinSession()
    {
#if !UNITY_EDITOR

        try
        {
            string joinCode = joinCodeInput.text.Trim();

            if (string.IsNullOrWhiteSpace(joinCode))
            {
                Debug.LogError("CLIENT: JOIN CODE IS EMPTY");
                return;
            }

            await UnityServices.InitializeAsync();

            Debug.Log("CLIENT: UNITY SERVICES INITIALIZED");

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            Debug.Log("CLIENT: AUTHENTICATION SUCCESS");

            var session = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode);

            Debug.Log("CLIENT: SESSION JOINED");
            Debug.Log("CLIENT: SESSION ID: " + session.Id);
            Debug.Log("CLIENT: JOIN CODE: " + session.Code);

            Debug.Log("CLIENT: SESSION NETWORK STATE: " + session.Network.State);

            SceneManager.LoadScene(1);
        }
        catch (Exception e)
        {
            Debug.LogError("CLIENT: JOIN ERROR: " + e);
        }

#else

        Debug.Log("CLIENT: JoinSession is disabled in the Unity Editor. Use the Development Client.");

#endif
    }
}