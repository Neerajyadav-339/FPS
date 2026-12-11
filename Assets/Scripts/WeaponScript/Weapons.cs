using System;
using System.Collections;
using UnityEngine;
using Unity.Netcode;

public abstract class Weapons : NetworkBehaviour
{
    [SerializeField] private string weaponName;
    [SerializeField] private Sprite weaponIcon;
    [SerializeField] private float damage;
    [SerializeField] private float fireRate;
    [SerializeField] private int magazineSize;
    [SerializeField] private float reloadSpeed;
    [SerializeField] private int currentAmmo;

    [Header("Auto Reload")]
    [SerializeField] private bool autoReloadWhenEmpty = true;
    [SerializeField] private float autoReloadDelay = 0.2f;

    [SerializeField] private bool isFriendly;
    [SerializeField] private bool isEnemy;

    private readonly NetworkVariable<int> networkCurrentAmmo = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<bool> networkIsReloading = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<ulong> networkWeaponHolderClientId = new NetworkVariable<ulong>(
        ulong.MaxValue,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public event Action<int, int> OnAmmoChanged;
    public event Action<bool> OnReloadStateChanged;

    private Coroutine reloadCoroutine;
    private Coroutine autoReloadCoroutine;

    public Sprite WeaponIcon => weaponIcon;

    public string WeaponName
    {
        get => string.IsNullOrWhiteSpace(weaponName) ? gameObject.name : weaponName;
        set => weaponName = value;
    }

    public float Damage
    {
        get => damage;
        set => damage = value;
    }

    public float FireRate
    {
        get => fireRate;
        set => fireRate = value;
    }

    public int MagazineSize
    {
        get => magazineSize;
        set => magazineSize = value;
    }

    public float ReloadSpeed
    {
        get => reloadSpeed;
        set => reloadSpeed = value;
    }

    public int CurrentAmmo
    {
        get => IsSpawned ? networkCurrentAmmo.Value : currentAmmo;
        set
        {
            currentAmmo = Mathf.Clamp(value, 0, Mathf.Max(magazineSize, value));
            if (IsSpawned && IsServer)
            {
                networkCurrentAmmo.Value = currentAmmo;
            }
        }
    }

    public bool IsReloading => IsSpawned && networkIsReloading.Value;

    public ulong CurrentHolderClientId => networkWeaponHolderClientId.Value;

    protected virtual void Awake()
    {
        // Subclasses initialize weapon stats here so values are ready before OnNetworkSpawn
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            if (currentAmmo <= 0 && magazineSize > 0)
            {
                currentAmmo = magazineSize;
            }

            networkCurrentAmmo.Value = currentAmmo;
            networkIsReloading.Value = false;
        }

        networkCurrentAmmo.OnValueChanged += HandleAmmoChanged;
        networkIsReloading.OnValueChanged += HandleReloadStateChanged;

        currentAmmo = networkCurrentAmmo.Value;
        OnAmmoChanged?.Invoke(currentAmmo, magazineSize);
        OnReloadStateChanged?.Invoke(networkIsReloading.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        networkCurrentAmmo.OnValueChanged -= HandleAmmoChanged;
        networkIsReloading.OnValueChanged -= HandleReloadStateChanged;
        StopReloadCoroutines();
    }

    private void HandleAmmoChanged(int previousValue, int newValue)
    {
        currentAmmo = newValue;
        OnAmmoChanged?.Invoke(newValue, magazineSize);
    }

    private void HandleReloadStateChanged(bool previousValue, bool newValue)
    {
        OnReloadStateChanged?.Invoke(newValue);
    }

    public abstract void Shoot(Vector3 aimPoint);

    protected void ConsumeAmmoAndCheckAutoReload()
    {
        if (!IsServer) return;

        CurrentAmmo = Mathf.Max(0, CurrentAmmo - 1);

        if (autoReloadWhenEmpty && CurrentAmmo <= 0 && !networkIsReloading.Value)
        {
            if (autoReloadCoroutine != null) StopCoroutine(autoReloadCoroutine);
            autoReloadCoroutine = StartCoroutine(AutoReloadDelayRoutine());
        }
    }

    private IEnumerator AutoReloadDelayRoutine()
    {
        yield return new WaitForSeconds(autoReloadDelay);
        autoReloadCoroutine = null;

        if (IsServer && IsSpawned && IsBeingHeld() && CurrentAmmo <= 0 && !networkIsReloading.Value)
        {
            Reload();
        }
    }

    public virtual void Reload()
    {
        if (!IsServer || !IsSpawned) return;
        if (networkIsReloading.Value || CurrentAmmo >= MagazineSize) return;

        if (autoReloadCoroutine != null)
        {
            StopCoroutine(autoReloadCoroutine);
            autoReloadCoroutine = null;
        }

        if (reloadCoroutine != null) StopCoroutine(reloadCoroutine);
        reloadCoroutine = StartCoroutine(ServerReloadRoutine());
    }

    public void CancelReload()
    {
        if (!IsServer) return;

        StopReloadCoroutines();
        if (IsSpawned && networkIsReloading.Value)
        {
            networkIsReloading.Value = false;
        }
    }

    private IEnumerator ServerReloadRoutine()
    {
        networkIsReloading.Value = true;
        Debug.Log($"SERVER: Reloading {WeaponName} ({ReloadSpeed}s)...");

        yield return new WaitForSeconds(Mathf.Max(ReloadSpeed, 0.25f));

        if (IsServer && IsSpawned && IsBeingHeld())
        {
            CurrentAmmo = MagazineSize;
            Debug.Log($"SERVER: {WeaponName} reloaded! Ammo: {CurrentAmmo}/{MagazineSize}");
        }

        if (IsServer && IsSpawned)
        {
            networkIsReloading.Value = false;
        }

        reloadCoroutine = null;
    }

    private void StopReloadCoroutines()
    {
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }

        if (autoReloadCoroutine != null)
        {
            StopCoroutine(autoReloadCoroutine);
            autoReloadCoroutine = null;
        }
    }

    protected virtual void Start() { }
    protected virtual void Update() { }

    // =========================================================
    // NETWORK WEAPON HOLDER
    // =========================================================

    public bool IsBeingHeld()
    {
        return networkWeaponHolderClientId.Value != ulong.MaxValue;
    }

    public void SetWeaponHolder(ulong clientId)
    {
        if (IsServer)
        {
            networkWeaponHolderClientId.Value = clientId;
        }
    }

    public bool IsHeldBy(ulong clientId)
    {
        return networkWeaponHolderClientId.Value == clientId;
    }
}