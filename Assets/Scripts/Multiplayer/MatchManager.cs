using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class MatchManager : NetworkBehaviour
{
    public static MatchManager Instance { get; private set; }

    [Header("Match Rules")]
    [SerializeField] private int killsToWin = 10;

    public int KillsToWin => killsToWin;
    public bool IsMatchOver => networkIsMatchOver.Value;
    public ulong WinnerClientId => networkWinnerClientId.Value;

    public event Action<ulong, int> OnMatchEnded;

    private readonly Dictionary<ulong, int> serverKillsByClient = new Dictionary<ulong, int>();

    private readonly NetworkVariable<bool> networkIsMatchOver = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<ulong> networkWinnerClientId = new NetworkVariable<ulong>(
        ulong.MaxValue,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<ulong> networkLeaderClientId = new NetworkVariable<ulong>(
        ulong.MaxValue,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<int> networkLeaderKills = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public int LocalPlayerKills { get; private set; }
    public ulong LeaderClientId => networkLeaderClientId.Value;
    public int LeaderKills => networkLeaderKills.Value;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        networkLeaderKills.OnValueChanged += HandleLeaderChanged;
        networkLeaderClientId.OnValueChanged += HandleLeaderIdChanged;
        networkIsMatchOver.OnValueChanged += HandleMatchOverChanged;

        if (GameHUDManager.Instance != null)
        {
            GameHUDManager.Instance.UpdateKillsUI(LocalPlayerKills, killsToWin, LeaderClientId, LeaderKills);
            if (IsMatchOver)
            {
                GameHUDManager.Instance.ShowMatchOverUI(WinnerClientId);
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        networkLeaderKills.OnValueChanged -= HandleLeaderChanged;
        networkLeaderClientId.OnValueChanged -= HandleLeaderIdChanged;
        networkIsMatchOver.OnValueChanged -= HandleMatchOverChanged;
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        if (Instance == this) Instance = null;
    }

    public void RegisterKill(ulong killerClientId, ulong victimClientId)
    {
        if (!IsServer || networkIsMatchOver.Value) return;
        if (killerClientId == ulong.MaxValue || killerClientId == victimClientId) return;

        if (!serverKillsByClient.ContainsKey(killerClientId))
        {
            serverKillsByClient[killerClientId] = 0;
        }

        serverKillsByClient[killerClientId]++;
        int killerKills = serverKillsByClient[killerClientId];

        Debug.Log($"KILL REGISTERED | Killer: Player {killerClientId} ({killerKills}/{killsToWin}) | Victim: Player {victimClientId}");

        if (killerKills > networkLeaderKills.Value)
        {
            networkLeaderKills.Value = killerKills;
            networkLeaderClientId.Value = killerClientId;
        }

        UpdatePlayerKillsClientRpc(
            killerKills,
            RpcTarget.Single(killerClientId, RpcTargetUse.Temp)
        );

        BroadcastKillFeedRpc(killerClientId, victimClientId, killerKills);

        if (killerKills >= killsToWin)
        {
            networkWinnerClientId.Value = killerClientId;
            networkIsMatchOver.Value = true;
            AnnounceWinnerRpc(killerClientId, killerKills);
        }
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void UpdatePlayerKillsClientRpc(int newLocalKills, RpcParams rpcParams = default)
    {
        LocalPlayerKills = newLocalKills;
        GameHUDManager.Instance?.UpdateKillsUI(LocalPlayerKills, killsToWin, LeaderClientId, LeaderKills);
    }

    [Rpc(SendTo.Everyone)]
    private void BroadcastKillFeedRpc(ulong killerClientId, ulong victimClientId, int killerKills)
    {
        GameHUDManager.Instance?.ShowKillFeedMessage($"Player {killerClientId} eliminated Player {victimClientId} ({killerKills}/{killsToWin})");
    }

    [Rpc(SendTo.Everyone)]
    private void AnnounceWinnerRpc(ulong winnerClientId, int finalKills)
    {
        OnMatchEnded?.Invoke(winnerClientId, finalKills);
        GameHUDManager.Instance?.ShowMatchOverUI(winnerClientId);
    }

    private void HandleLeaderChanged(int previousValue, int newValue)
    {
        GameHUDManager.Instance?.UpdateKillsUI(LocalPlayerKills, killsToWin, LeaderClientId, newValue);
    }

    private void HandleLeaderIdChanged(ulong previousValue, ulong newValue)
    {
        GameHUDManager.Instance?.UpdateKillsUI(LocalPlayerKills, killsToWin, newValue, LeaderKills);
    }

    private void HandleMatchOverChanged(bool previousValue, bool newValue)
    {
        if (newValue)
        {
            GameHUDManager.Instance?.ShowMatchOverUI(WinnerClientId);
        }
    }
}