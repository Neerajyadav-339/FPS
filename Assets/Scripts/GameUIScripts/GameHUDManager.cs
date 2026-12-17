using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;

public class GameHUDManager : MonoBehaviour
{
    public static GameHUDManager Instance { get; private set; }

    [Header("Health UI")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image damageFlashOverlay;
    [SerializeField] private float flashDuration = 0.25f;

    [Header("Score & Kill Feed UI")]
    [SerializeField] private TMP_Text killsText;
    [SerializeField] private TMP_Text leaderText;
    [SerializeField] private TMP_Text killFeedText;
    [SerializeField] private float killFeedDuration = 3f;

    [Header("Death / Respawn UI")]
    [SerializeField] private GameObject respawnPanel;

    [Header("Match Over UI")]
    [SerializeField] private GameObject matchOverPanel;
    [SerializeField] private TMP_Text winnerTitleText;
    [SerializeField] private TMP_Text winnerSubtitleText;
    [SerializeField] private GameObject hostRestartButton;

    private Coroutine flashCoroutine;
    private Coroutine killFeedCoroutine;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (respawnPanel != null) respawnPanel.SetActive(false);
        if (matchOverPanel != null) matchOverPanel.SetActive(false);
        if (killFeedText != null) killFeedText.text = string.Empty;

        if (damageFlashOverlay != null)
        {
            Color c = damageFlashOverlay.color;
            c.a = 0f;
            damageFlashOverlay.color = c;
            damageFlashOverlay.raycastTarget = false;
        }

        // Sync UI immediately if LocalPlayer or MatchManager spawned before Start()
        if (PlayerHealth.LocalPlayer != null)
        {
            UpdateHealthUI(PlayerHealth.LocalPlayer.CurrentHealth, PlayerHealth.LocalPlayer.MaxHealth);
            SetRespawnBannerVisible(PlayerHealth.LocalPlayer.IsDead);
        }

        if (MatchManager.Instance != null)
        {
            UpdateTeamScoreUI(
                MatchManager.Instance.TeamRedKills,
                MatchManager.Instance.TeamBlueKills,
                MatchManager.Instance.LocalPlayerKills,
                MatchManager.Instance.KillsToWin
            );
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void UpdateHealthUI(float currentHealth, float maxHealth)
    {
        if (healthText != null)
        {
            healthText.text = $"Health: {Mathf.CeilToInt(currentHealth)}";
        }

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
    }

    public void UpdateKillsUI(int localKills, int killsToWin, ulong leaderClientId, int leaderKills)
    {
        if (killsText != null)
        {
            killsText.text = $"Kills: {localKills} / {killsToWin}";
        }

        if (leaderText != null)
        {
            if (leaderKills <= 0 || leaderClientId == ulong.MaxValue)
            {
                leaderText.text = $"Leader: None (0/{killsToWin})";
            }
            else
            {
                bool localIsLeader = NetworkManager.Singleton != null &&
                                     leaderClientId == NetworkManager.Singleton.LocalClientId;
                string leaderName = localIsLeader ? "You" : $"Player {leaderClientId}";
                leaderText.text = $"Leader: {leaderName} ({leaderKills}/{killsToWin})";
            }
        }
    }

    public void ShowKillFeedMessage(string message)
    {
        if (killFeedText == null) return;

        if (killFeedCoroutine != null) StopCoroutine(killFeedCoroutine);
        killFeedCoroutine = StartCoroutine(KillFeedRoutine(message));
    }

    public void SetRespawnBannerVisible(bool visible)
    {
        if (respawnPanel != null)
        {
            respawnPanel.SetActive(visible);
        }
    }

    public void FlashDamageEffect()
    {
        if (damageFlashOverlay == null) return;

        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(DamageFlashRoutine());
    }

    public void ShowMatchOverUI(ulong winnerClientId)
    {
        if (respawnPanel != null) respawnPanel.SetActive(false);
        if (matchOverPanel != null) matchOverPanel.SetActive(true);

        bool isLocalWinner = NetworkManager.Singleton != null &&
                             winnerClientId == NetworkManager.Singleton.LocalClientId;

        if (winnerTitleText != null)
        {
            winnerTitleText.text = isLocalWinner ? "VICTORY!" : "DEFEAT";
        }

        if (winnerSubtitleText != null)
        {
            int targetKills = MatchManager.Instance != null ? MatchManager.Instance.KillsToWin : 10;
            winnerSubtitleText.text = isLocalWinner
                ? $"You reached {targetKills} kills!"
                : $"Player {winnerClientId} reached {targetKills} kills!";
        }

        // Only the Host can trigger a network scene reload for everyone
        if (hostRestartButton != null)
        {
            bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
            hostRestartButton.SetActive(isHost);
        }
    }

    private IEnumerator DamageFlashRoutine()
    {
        Color c = damageFlashOverlay.color;
        float elapsed = 0f;

        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(0.45f, 0f, elapsed / flashDuration);
            damageFlashOverlay.color = c;
            yield return null;
        }

        c.a = 0f;
        damageFlashOverlay.color = c;
    }

    private IEnumerator KillFeedRoutine(string message)
    {
        killFeedText.text = message;
        yield return new WaitForSeconds(killFeedDuration);
        killFeedText.text = string.Empty;
    }
    public void UpdateTeamScoreUI(int redKills, int blueKills, int localKills, int killsToWin)
    {
        if (killsText != null)
        {
            killsText.text = $"Your Kills: {localKills}";
        }

        if (leaderText != null)
        {
            string matchup = TeamLobbyManager.Instance != null
                ? $" ({TeamLobbyManager.Instance.GetMatchupLabel()})"
                : string.Empty;
            leaderText.text = $"RED {redKills} - {blueKills} BLUE  |  Goal: {killsToWin}{matchup}";
        }
    }

    public void ShowTeamMatchOverUI(TeamType winnerTeam)
    {
        if (respawnPanel != null) respawnPanel.SetActive(false);
        if (matchOverPanel != null) matchOverPanel.SetActive(true);

        TeamType localTeam = TeamLobbyManager.Instance != null
            ? TeamLobbyManager.Instance.GetLocalPlayerTeam()
            : TeamType.None;

        bool isLocalWinner = localTeam != TeamType.None && localTeam == winnerTeam;
        string winnerName = winnerTeam == TeamType.TeamRed ? "TEAM RED" : "TEAM BLUE";

        if (winnerTitleText != null)
        {
            winnerTitleText.text = isLocalWinner ? "VICTORY!" : "DEFEAT";
        }

        if (winnerSubtitleText != null)
        {
            int targetKills = MatchManager.Instance != null ? MatchManager.Instance.KillsToWin : 10;
            winnerSubtitleText.text = $"{winnerName} reached {targetKills} kills!";
        }

        if (hostRestartButton != null)
        {
            bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
            hostRestartButton.SetActive(isHost);
        }
    }

}