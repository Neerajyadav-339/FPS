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
    public int TeamRedKills => networkTeamRedKills.Value;
    public int TeamBlueKills => networkTeamBlueKills.Value;
    public TeamType WinnerTeam => (TeamType)networkWinnerTeam.Value;
    public int LocalPlayerKills { get; private set; }

    public event Action<TeamType, int> OnMatchEnded;

    private readonly Dictionary<ulong, int> serverKillsByClient = new Dictionary<ulong, int>();

    private readonly NetworkVariable<bool> networkIsMatchOver = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<byte> networkWinnerTeam = new NetworkVariable<byte>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<int> networkTeamRedKills = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<int> networkTeamBlueKills = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        networkTeamRedKills.OnValueChanged += HandleTeamScoreChanged;
        networkTeamBlueKills.OnValueChanged += HandleTeamScoreChanged;
        networkIsMatchOver.OnValueChanged += HandleMatchOverChanged;

        PushScoresToHUD();

        if (IsMatchOver)
        {
            GameHUDManager.Instance?.ShowTeamMatchOverUI(WinnerTeam);
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        networkTeamRedKills.OnValueChanged -= HandleTeamScoreChanged;
        networkTeamBlueKills.OnValueChanged -= HandleTeamScoreChanged;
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

        TeamType killerTeam = TeamLobbyManager.Instance != null
            ? TeamLobbyManager.Instance.GetPlayerTeam(killerClientId)
            : TeamType.TeamRed;

        TeamType victimTeam = TeamLobbyManager.Instance != null
            ? TeamLobbyManager.Instance.GetPlayerTeam(victimClientId)
            : TeamType.TeamBlue;

        // Ignore team kills
        if (killerTeam == TeamType.None || killerTeam == victimTeam)
            return;

        if (!serverKillsByClient.ContainsKey(killerClientId))
            serverKillsByClient[killerClientId] = 0;

        serverKillsByClient[killerClientId]++;
        int killerPersonalKills = serverKillsByClient[killerClientId];

        int updatedTeamScore;
        if (killerTeam == TeamType.TeamRed)
        {
            networkTeamRedKills.Value++;
            updatedTeamScore = networkTeamRedKills.Value;
        }
        else
        {
            networkTeamBlueKills.Value++;
            updatedTeamScore = networkTeamBlueKills.Value;
        }

        UpdatePlayerKillsClientRpc(
            killerPersonalKills,
            RpcTarget.Single(killerClientId, RpcTargetUse.Temp)
        );

        string killerTag = killerTeam == TeamType.TeamRed ? "[RED]" : "[BLUE]";
        string victimTag = victimTeam == TeamType.TeamRed ? "[RED]" : "[BLUE]";
        BroadcastKillFeedRpc($"{killerTag} Player {killerClientId} eliminated {victimTag} Player {victimClientId}");

        if (updatedTeamScore >= killsToWin)
        {
            networkWinnerTeam.Value = (byte)killerTeam;
            networkIsMatchOver.Value = true;
            AnnounceWinnerRpc((byte)killerTeam, updatedTeamScore);
        }
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void UpdatePlayerKillsClientRpc(int newLocalKills, RpcParams rpcParams = default)
    {
        LocalPlayerKills = newLocalKills;
        PushScoresToHUD();
    }

    [Rpc(SendTo.Everyone)]
    private void BroadcastKillFeedRpc(string message)
    {
        GameHUDManager.Instance?.ShowKillFeedMessage(message);
    }

    [Rpc(SendTo.Everyone)]
    private void AnnounceWinnerRpc(byte winnerTeamByte, int finalTeamKills)
    {
        TeamType winner = (TeamType)winnerTeamByte;
        OnMatchEnded?.Invoke(winner, finalTeamKills);
        GameHUDManager.Instance?.ShowTeamMatchOverUI(winner);
    }

    private void HandleTeamScoreChanged(int previousValue, int newValue)
    {
        PushScoresToHUD();
    }

    private void HandleMatchOverChanged(bool previousValue, bool newValue)
    {
        if (newValue)
        {
            GameHUDManager.Instance?.ShowTeamMatchOverUI(WinnerTeam);
        }
    }

    private void PushScoresToHUD()
    {
        GameHUDManager.Instance?.UpdateTeamScoreUI(
            networkTeamRedKills.Value,
            networkTeamBlueKills.Value,
            LocalPlayerKills,
            killsToWin
        );
    }
}
