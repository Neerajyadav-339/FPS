using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

public class UnityServicesManager : MonoBehaviour
{
    public static UnityServicesManager Instance { get; private set; }
    public ISession CurrentSession { get; private set; }

    [SerializeField] private string gameplaySceneName = "FPS-Main";
    [SerializeField] private int maxPlayers = 10;

    private bool isBusy;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private async Task EnsureServicesInitializedAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
            Debug.Log("UNITY SERVICES INITIALIZED");
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log("AUTHENTICATION SUCCESS");
        }
    }

    public async void StartHostSession()
    {
        if (isBusy) return;
        isBusy = true;

        try
        {
            if (NetworkManager.Singleton == null)
            {
                Debug.LogError("HOST ERROR: NetworkManager is missing in Start-Menu scene!");
                return;
            }

            await EnsureServicesInitializedAsync();

            var options = new SessionOptions
            {
                MaxPlayers = maxPlayers
            }.WithRelayNetwork();

            CurrentSession = await MultiplayerService.Instance.CreateSessionAsync(options);

            Debug.Log("ONLINE SESSION CREATED");
            Debug.Log("JOIN CODE: " + CurrentSession.Code);
            Debug.Log("SESSION ID: " + CurrentSession.Id);

            if (NetworkManager.Singleton.SceneManager == null)
            {
                Debug.LogError("HOST ERROR: Enable Scene Management is turned OFF on NetworkManager!");
                return;
            }

            // Netcode loads FPS-Main on Host AND automatically syncs all joining Clients to FPS-Main
            NetworkManager.Singleton.SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);
        }
        catch (Exception e)
        {
            Debug.LogError("HOST SESSION ERROR: " + e);
        }
        finally
        {
            isBusy = false;
        }
    }

    public async void JoinClientSession(string rawJoinCode)
    {
        if (isBusy) return;
        isBusy = true;

        try
        {
            string joinCode = rawJoinCode?.Trim();

            if (string.IsNullOrWhiteSpace(joinCode))
            {
                Debug.LogError("CLIENT: JOIN CODE IS EMPTY");
                return;
            }

            if (NetworkManager.Singleton == null)
            {
                Debug.LogError("CLIENT ERROR: NetworkManager is missing in Start-Menu scene!");
                return;
            }

            await EnsureServicesInitializedAsync();

            // Automatically configures Relay and starts NetworkManager.StartClient().
            // DO NOT call SceneManager.LoadScene(1) here; Netcode syncs the scene automatically.
            CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode);

            Debug.Log("CLIENT: SESSION JOINED | CODE: " + CurrentSession.Code);
        }
        catch (Exception e)
        {
            Debug.LogError("CLIENT: JOIN ERROR: " + e);
        }
        finally
        {
            isBusy = false;
        }
    }

    public async void LeaveSessionAndReturnToMenu()
    {
        try
        {
            if (CurrentSession != null)
            {
                await CurrentSession.LeaveAsync();
                CurrentSession = null;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("LEAVE SESSION WARNING: " + e);
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SceneManager.LoadScene(0);
    }
}