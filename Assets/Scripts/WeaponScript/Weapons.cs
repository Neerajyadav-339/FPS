using System;
using UnityEngine;
using Unity.Netcode;

public abstract class Weapons : NetworkBehaviour
{
    [SerializeField] private string weaponName;
    [SerializeField] private Sprite weaponIcon;

    public Sprite WeaponIcon => weaponIcon;
    [SerializeField] private float damage;
    [SerializeField] private float fireRate;
    [SerializeField] private int magazineSize;
    [SerializeField] private float reloadSpeed;
    [SerializeField] private int currentAmmo;

    [SerializeField] private bool isFriendly;
    [SerializeField] private bool isEnemy;

    private readonly NetworkVariable<int> networkCurrentAmmo = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<ulong> networkWeaponHolderClientId = new NetworkVariable<ulong>(
        ulong.MaxValue,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public event Action<int, int> OnAmmoChanged;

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
            currentAmmo = value;
            if (IsSpawned && IsServer)
            {
                networkCurrentAmmo.Value = value;
            }
        }
    }
  
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            networkCurrentAmmo.Value = currentAmmo;
        }

        networkCurrentAmmo.OnValueChanged += HandleAmmoChanged;
        currentAmmo = networkCurrentAmmo.Value;
        OnAmmoChanged?.Invoke(currentAmmo, magazineSize);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        networkCurrentAmmo.OnValueChanged -= HandleAmmoChanged;
    }

    private void HandleAmmoChanged(int previousValue, int newValue)
    {
        currentAmmo = newValue;
        OnAmmoChanged?.Invoke(newValue, magazineSize);
    }

    public abstract void Shoot(Vector3 aimPoint);

    public virtual void Reload()
    {
        // Base reload hook
    }

    protected virtual void Start()
    {
        // Initialize weapon stats in subclasses
    }

    protected virtual void Update()
    {
        // Base update hook
    }

    // =========================================================
    // NETWORK WEAPON HOLDER
    // =========================================================

    public bool IsBeingHeld()
    {
        return networkWeaponHolderClientId.Value != ulong.MaxValue;

    }
    public ulong CurrentHolderClientId => networkWeaponHolderClientId.Value;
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