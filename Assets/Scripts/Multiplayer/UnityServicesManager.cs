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
    public string CurrentJoinCode => CurrentSession?.Code ?? string.Empty;

    public event Action<string> OnJoinCodeUpdated;

    [SerializeField] private string gameplaySceneName = "FPS-Main";
    [SerializeField] private int maxPlayers = 8;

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
            // Inside StartHostSession():
            var options = new SessionOptions
            {
                MaxPlayers = maxPlayers
            }.WithRelayNetwork();

            CurrentSession = await MultiplayerService.Instance.CreateSessionAsync(options);

            OnJoinCodeUpdated?.Invoke(CurrentJoinCode);

            Debug.Log("ONLINE SESSION CREATED | JOIN CODE: " + CurrentJoinCode);

            if (NetworkManager.Singleton.SceneManager == null)
            {
                Debug.LogError("HOST ERROR: Enable Scene Management is turned OFF on NetworkManager!");
                return;
            }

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
            string joinCode = rawJoinCode?.Trim().ToUpperInvariant();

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

            // Inside JoinClientSession():
            CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode);

            OnJoinCodeUpdated?.Invoke(CurrentJoinCode);

            Debug.Log("CLIENT: SESSION JOINED | CODE: " + CurrentJoinCode);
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

        OnJoinCodeUpdated?.Invoke(string.Empty);

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SceneManager.LoadScene(0);
    }
}
