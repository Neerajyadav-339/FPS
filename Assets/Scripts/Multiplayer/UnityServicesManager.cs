using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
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

    [Header("Transport Protocol")]
    [Tooltip("Keep ON for WebGL / Unity Play (and when joining WebGL from Editor). Turn OFF for native UDP/DTLS on Android.")]
    [SerializeField] private bool useWebSockets = true;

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

    private bool ShouldUseWebSockets()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return true;
#else
        return useWebSockets;
#endif
    }

    private void ConfigureTransportProtocol(bool enableWebSockets)
    {
        if (NetworkManager.Singleton == null) return;

        UnityTransport transport =
            NetworkManager.Singleton.NetworkConfig?.NetworkTransport as UnityTransport ??
            NetworkManager.Singleton.GetComponent<UnityTransport>();

        if (transport != null)
        {
            transport.UseWebSockets = enableWebSockets;
        }
    }

    private async Task EnsureServicesInitializedAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            LoadingScreenManager.Instance?.UpdateStatus("Initializing Multiplayer Services", 0.2f);
            await UnityServices.InitializeAsync();
            Debug.Log("UNITY SERVICES INITIALIZED");
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            LoadingScreenManager.Instance?.UpdateStatus("Signing In", 0.4f);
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
                LoadingScreenManager.Instance?.ShowErrorAndHide("NetworkManager missing in Start-Menu.");
                return;
            }

            LoadingScreenManager.Instance?.Show("Starting Match", 0.1f);

            await EnsureServicesInitializedAsync();

            bool wss = ShouldUseWebSockets();
            ConfigureTransportProtocol(wss);

            LoadingScreenManager.Instance?.UpdateStatus("Creating Room & Relay Server", 0.65f);

            var options = new SessionOptions
            {
                MaxPlayers = maxPlayers
            }.WithRelayNetwork();

            if (wss)
            {
                options = options.WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.WSS });
            }

            CurrentSession = await MultiplayerService.Instance.CreateSessionAsync(options);
            OnJoinCodeUpdated?.Invoke(CurrentJoinCode);

            Debug.Log("ONLINE SESSION CREATED | JOIN CODE: " + CurrentJoinCode);

            if (NetworkManager.Singleton.SceneManager == null)
            {
                Debug.LogError("HOST ERROR: Enable Scene Management is turned OFF on NetworkManager!");
                LoadingScreenManager.Instance?.ShowErrorAndHide("Scene Management is disabled on NetworkManager.");
                return;
            }

            LoadingScreenManager.Instance?.UpdateStatus($"Loading Arena (Code: {CurrentJoinCode})", 0.88f);
            NetworkManager.Singleton.SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);
        }
        catch (Exception e)
        {
            Debug.LogError("HOST SESSION ERROR: " + e);
            LoadingScreenManager.Instance?.ShowErrorAndHide(GetFriendlyErrorMessage(e, isHost: true));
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
                LoadingScreenManager.Instance?.ShowErrorAndHide("Please enter a room code.", 1.6f);
                return;
            }

            if (NetworkManager.Singleton == null)
            {
                Debug.LogError("CLIENT ERROR: NetworkManager is missing in Start-Menu scene!");
                LoadingScreenManager.Instance?.ShowErrorAndHide("NetworkManager missing in Start-Menu.");
                return;
            }

            LoadingScreenManager.Instance?.Show($"Connecting to Room {joinCode}", 0.1f);

            await EnsureServicesInitializedAsync();

            bool wss = ShouldUseWebSockets();
            ConfigureTransportProtocol(wss);

            LoadingScreenManager.Instance?.UpdateStatus($"Joining Room {joinCode}", 0.65f);

            if (wss)
            {
                var joinOptions = new JoinSessionOptions()
                    .WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.WSS });

                CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode, joinOptions);
            }
            else
            {
                CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode);
            }

            OnJoinCodeUpdated?.Invoke(CurrentJoinCode);
            Debug.Log("CLIENT: SESSION JOINED | CODE: " + CurrentJoinCode);

            // Safety net in case scene already finished syncing before JoinSessionByCodeAsync returned
            if (SceneManager.GetActiveScene().name == gameplaySceneName)
            {
                LoadingScreenManager.Instance?.Hide(0.2f);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("CLIENT: JOIN ERROR: " + e);
            LoadingScreenManager.Instance?.ShowErrorAndHide(GetFriendlyErrorMessage(e, isHost: false));
        }
        finally
        {
            isBusy = false;
        }
    }

    public async void LeaveSessionAndReturnToMenu()
    {
        LoadingScreenManager.Instance?.Show("Returning to Menu", 0.4f);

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

    private string GetFriendlyErrorMessage(Exception e, bool isHost)
    {
        string msg = e?.Message?.ToLowerInvariant() ?? string.Empty;

        if (msg.Contains("not found") || msg.Contains("404") || msg.Contains("invalid"))
            return "Room code not found. Double-check the code.";

        if (msg.Contains("full"))
            return "Room is full (max 8 players).";

        if (msg.Contains("network") || msg.Contains("timeout") || msg.Contains("cancel"))
            return "Connection timed out. Check your internet and try again.";

        return isHost
            ? "Failed to create match. Please try again."
            : "Failed to join match. Please try again.";
    }
}
