using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class PlayerHealth : NetworkBehaviour
{
    public static PlayerHealth LocalPlayer { get; private set; }

    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float respawnDelay = 3f;

    [Header("Optional References (Auto-Found if Empty)")]
    [SerializeField] private GameObject visualRoot;

    private readonly NetworkVariable<float> networkHealth = new NetworkVariable<float>(
        100f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<bool> networkIsDead = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public float CurrentHealth => networkHealth.Value;
    public float MaxHealth => maxHealth;
    public bool IsDead => networkIsDead.Value;

    private PlayerMovementScript movementScript;
    private PlayerWeaponContraroll weaponController;
    private OwnerNetworkTransform ownerNetworkTransform;
    private Rigidbody playerRb;
    private Collider playerCollider;
    private Animator playerAnimator;

    private void Awake()
    {
        movementScript = GetComponent<PlayerMovementScript>();
        weaponController = GetComponent<PlayerWeaponContraroll>();
        ownerNetworkTransform = GetComponent<OwnerNetworkTransform>();
        playerRb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        playerAnimator = GetComponent<Animator>();

        if (visualRoot == null)
        {
            Transform geo = transform.Find("Geo");
            if (geo != null) visualRoot = geo.gameObject;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            networkHealth.Value = maxHealth;
            networkIsDead.Value = false;
        }

        networkHealth.OnValueChanged += HandleHealthChanged;
        networkIsDead.OnValueChanged += HandleDeadStateChanged;

        if (IsOwner)
        {
            LocalPlayer = this;
            GameHUDManager.Instance?.UpdateHealthUI(networkHealth.Value, maxHealth);
            GameHUDManager.Instance?.SetRespawnBannerVisible(networkIsDead.Value);
        }

        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.OnMatchEnded += HandleMatchEnded;
        }

        ApplyAliveOrDeadState(networkIsDead.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        networkHealth.OnValueChanged -= HandleHealthChanged;
        networkIsDead.OnValueChanged -= HandleDeadStateChanged;

        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.OnMatchEnded -= HandleMatchEnded;
        }

        if (IsOwner && LocalPlayer == this)
        {
            LocalPlayer = null;
        }
    }

    // Called ONLY on the Server by bullets
    public void TakeDamage(float damageAmount, ulong attackerClientId)
    {
        if (!IsServer || networkIsDead.Value || damageAmount <= 0f) return;
        if (MatchManager.Instance != null && MatchManager.Instance.IsMatchOver) return;

        // Prevent self-damage
        if (attackerClientId == OwnerClientId) return;
        if (TeamLobbyManager.Instance != null &&
    TeamLobbyManager.Instance.AreTeammates(attackerClientId, OwnerClientId))
        {
            return;
        }


        float updatedHealth = Mathf.Max(0f, networkHealth.Value - damageAmount);
        networkHealth.Value = updatedHealth;

        PlayDamageFeedbackClientRpc(RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        ShowAttackerHitmarkerClientRpc(RpcTarget.Single(attackerClientId, RpcTargetUse.Temp));


        if (updatedHealth <= 0f)
        {
            DieOnServer(attackerClientId);
        }
    }

    private void DieOnServer(ulong killerClientId)
    {
        networkIsDead.Value = true;

        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.RegisterKill(killerClientId, OwnerClientId);
        }

        // Only respawn if the match hasn't been won yet
        if (MatchManager.Instance == null || !MatchManager.Instance.IsMatchOver)
        {
            StartCoroutine(RespawnCoroutine());
        }
    }

    private IEnumerator RespawnCoroutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        if (!IsSpawned) yield break;
        if (MatchManager.Instance != null && MatchManager.Instance.IsMatchOver) yield break;

        Vector3 spawnPos = new Vector3(0f, 2.5f, 0f);
        Quaternion spawnRot = Quaternion.identity;

        if (PlayerSpawner.Instance != null)
        {
            TeamType myTeam = TeamLobbyManager.Instance != null
                ? TeamLobbyManager.Instance.GetPlayerTeam(OwnerClientId)
                : TeamType.TeamRed;
            PlayerSpawner.Instance.GetSpawnPositionAndRotation(myTeam, out spawnPos, out spawnRot);
        }


        networkHealth.Value = maxHealth;
        networkIsDead.Value = false;

        // OwnerNetworkTransform requires the owning client to perform the teleport
        TeleportOwnerClientRpc(
            spawnPos,
            spawnRot,
            RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp)
        );
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void PlayDamageFeedbackClientRpc(RpcParams rpcParams = default)
    {
        GameHUDManager.Instance?.FlashDamageEffect();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void ShowAttackerHitmarkerClientRpc(RpcParams rpcParams = default)
    {
        CrosshairUI.Instance?.ShowHitmarker();
    }


    [Rpc(SendTo.SpecifiedInParams)]
    private void TeleportOwnerClientRpc(Vector3 spawnPos, Quaternion spawnRot, RpcParams rpcParams = default)
    {
        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

        if (ownerNetworkTransform != null)
        {
            ownerNetworkTransform.Teleport(spawnPos, spawnRot, transform.localScale);
        }
        else
        {
            transform.SetPositionAndRotation(spawnPos, spawnRot);
        }
    }

    private void HandleHealthChanged(float previousHealth, float newHealth)
    {
        if (IsOwner)
        {
            GameHUDManager.Instance?.UpdateHealthUI(newHealth, maxHealth);
        }
    }

    private void HandleDeadStateChanged(bool wasDead, bool isNowDead)
    {
        ApplyAliveOrDeadState(isNowDead);

        if (IsOwner)
        {
            GameHUDManager.Instance?.SetRespawnBannerVisible(isNowDead);
        }
    }

    private void HandleMatchEnded(TeamType winnerTeam, int winnerKills)
    {
        if (IsOwner)
        {
            SetLocalControlsEnabled(false);
        }
    }


    private void ApplyAliveOrDeadState(bool isNowDead)
    {
        if (visualRoot != null)
        {
            visualRoot.SetActive(!isNowDead);
        }

        if (playerCollider != null)
        {
            playerCollider.enabled = !isNowDead;
        }

        if (playerRb != null && IsOwner)
        {
            playerRb.isKinematic = isNowDead;
            if (isNowDead)
            {
                playerRb.linearVelocity = Vector3.zero;
            }
        }

        if (IsOwner)
        {
            bool matchActive = MatchManager.Instance == null || !MatchManager.Instance.IsMatchOver;
            SetLocalControlsEnabled(!isNowDead && matchActive);

            if (isNowDead && playerAnimator != null)
            {
                playerAnimator.SetFloat("Speed_f", 0f);
                playerAnimator.SetBool("IsShooting", false);
            }
        }
    }

    private void SetLocalControlsEnabled(bool enabledState)
    {
        if (movementScript != null) movementScript.enabled = enabledState;
        if (weaponController != null) weaponController.enabled = enabledState;
    }
}