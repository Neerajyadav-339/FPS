using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;

public class TeamLobbyUI : MonoBehaviour
{
    [Header("Lobby Root & Optional Background Camera")]
    [SerializeField] private GameObject lobbyPanelRoot;
    [SerializeField] private Camera lobbyCamera;

    [Header("Matchup Header")]
    [SerializeField] private TMP_Text matchupHeaderText;
    [SerializeField] private TMP_Text statusHintText;

    [Header("Team Red UI")]
    [SerializeField] private TMP_Text redTeamHeaderText;
    [SerializeField] private TMP_Text redRosterText;
    [SerializeField] private Button joinRedButton;

    [Header("Team Blue UI")]
    [SerializeField] private TMP_Text blueTeamHeaderText;
    [SerializeField] private TMP_Text blueRosterText;
    [SerializeField] private Button joinBlueButton;

    [Header("Host Controls")]
    [SerializeField] private Button startMatchButton;

    private bool hasHandledMatchStart;

    private void Update()
    {
        if (!hasHandledMatchStart &&
            TeamLobbyManager.Instance != null &&
            TeamLobbyManager.Instance.IsMatchStarted)
        {
            HandleMatchStarted();
        }
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void Start()
    {
        TrySubscribe();
        RefreshUI();
    }

    private void OnDisable()
    {
        if (TeamLobbyManager.Instance != null)
        {
            TeamLobbyManager.Instance.OnLobbyUpdated -= RefreshUI;
            TeamLobbyManager.Instance.OnMatchStarted -= HandleMatchStarted;
        }
    }

    private void TrySubscribe()
    {
        if (TeamLobbyManager.Instance == null) return;

        TeamLobbyManager.Instance.OnLobbyUpdated -= RefreshUI;
        TeamLobbyManager.Instance.OnLobbyUpdated += RefreshUI;

        TeamLobbyManager.Instance.OnMatchStarted -= HandleMatchStarted;
        TeamLobbyManager.Instance.OnMatchStarted += HandleMatchStarted;
    }
    public void OnJoinRedClicked()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) return;
        TeamLobbyManager.Instance?.RequestSwitchTeamRpc((byte)TeamType.TeamRed);
    }

    public void OnJoinBlueClicked()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) return;
        TeamLobbyManager.Instance?.RequestSwitchTeamRpc((byte)TeamType.TeamBlue);
    }

    public void OnStartMatchClicked()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) return;
        TeamLobbyManager.Instance?.StartMatchAsHost();
    }

    private void HandleMatchStarted()
    {
        if (hasHandledMatchStart) return;
        hasHandledMatchStart = true;

        Debug.Log("LOBBY UI: Match started — closing lobby panel and disabling LobbyCamera.");

        if (lobbyPanelRoot != null)
            lobbyPanelRoot.SetActive(false);
        else
            gameObject.SetActive(false);

        if (lobbyCamera != null)
        {
            lobbyCamera.enabled = false;
            lobbyCamera.gameObject.SetActive(false);
        }
    }

    private void RefreshUI()
    {
        if (TeamLobbyManager.Instance == null) return;

        if (TeamLobbyManager.Instance.IsMatchStarted)
        {
            HandleMatchStarted();
            return;
        }

        if (lobbyPanelRoot != null) lobbyPanelRoot.SetActive(true);
        if (lobbyCamera != null) lobbyCamera.enabled = true;

        var players = TeamLobbyManager.Instance.LobbyPlayers;
        int maxPerTeam = TeamLobbyManager.Instance.MaxPlayersPerTeam;
        ulong localId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : ulong.MaxValue;

        TeamLobbyManager.Instance.GetTeamCounts(out int redCount, out int blueCount);

        StringBuilder redSb = new StringBuilder();
        StringBuilder blueSb = new StringBuilder();

        for (int i = 0; i < players.Count; i++)
        {
            LobbyPlayerState p = players[i];
            string label = p.ClientId == localId ? $"Player {p.ClientId} (You)" : $"Player {p.ClientId}";
            if (p.ClientId == NetworkManager.ServerClientId)
                label += " [Host]";

            if (p.TeamType == TeamType.TeamRed)
                redSb.AppendLine("• " + label);
            else if (p.TeamType == TeamType.TeamBlue)
                blueSb.AppendLine("• " + label);
        }

        if (matchupHeaderText != null)
            matchupHeaderText.text = $"VS MATCH: {redCount}v{blueCount}";

        if (redTeamHeaderText != null)
            redTeamHeaderText.text = $"TEAM RED ({redCount}/{maxPerTeam})";

        if (blueTeamHeaderText != null)
            blueTeamHeaderText.text = $"TEAM BLUE ({blueCount}/{maxPerTeam})";

        if (redRosterText != null)
            redRosterText.text = redCount > 0 ? redSb.ToString() : "Waiting for players...";

        if (blueRosterText != null)
            blueRosterText.text = blueCount > 0 ? blueSb.ToString() : "Waiting for players...";

        TeamType localTeam = TeamLobbyManager.Instance.GetLocalPlayerTeam();

        if (joinRedButton != null)
            joinRedButton.interactable = localTeam != TeamType.TeamRed && redCount < maxPerTeam;

        if (joinBlueButton != null)
            joinBlueButton.interactable = localTeam != TeamType.TeamBlue && blueCount < maxPerTeam;

        bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
        bool canStart = TeamLobbyManager.Instance.CanStartMatch();

        if (startMatchButton != null)
        {
            startMatchButton.gameObject.SetActive(isHost);
            startMatchButton.interactable = canStart;
        }

        if (statusHintText != null)
        {
            if (isHost)
            {
                statusHintText.text = canStart
                    ? $"Ready to start {redCount}v{blueCount} match!"
                    : "Need at least 1 player on each team to start.";
            }
            else
            {
                statusHintText.text = "Waiting for Host to start the match...";
            }
        }
    }

}
