using UnityEngine;

public abstract class Weapons : MonoBehaviour
{
    [SerializeField] private string weaponName;
    [SerializeField] private float damage;
    [SerializeField] private float fireRate;
    [SerializeField] private int magazineSize;
    [SerializeField] private float reloadSpeed;
    [SerializeField] private int currentAmmo;

    private ulong weaponHolderClientId = ulong.MaxValue;

    [SerializeField] private bool isFriendly;
    [SerializeField] private bool isEnemy;

    public string WeaponName
    {
        get { return weaponName; }
        set { weaponName = value; }
    }

    public float Damage
    {
        get { return damage; }
        set { damage = value; }
    }

    public float FireRate
    {
        get { return fireRate; }
        set { fireRate = value; }
    }

    public int MagazineSize
    {
        get { return magazineSize; }
        set { magazineSize = value; }
    }

    public float ReloadSpeed
    {
        get { return reloadSpeed; }
        set { reloadSpeed = value; }
    }

    public int CurrentAmmo
    {
        get { return currentAmmo; }
        set { currentAmmo = value; }
    }

    public abstract void Shoot();

    public virtual void Reload()
    {
        // to reload weapon and name
    }

    protected virtual void Start()
    {
        // to initialize the weapon status
    }

    protected virtual void Update()
    {
        // to update the weapon status
    }

    // =========================================================
    // NETWORK WEAPON HOLDER
    // =========================================================

    public bool IsBeingHeld()
    {
        return weaponHolderClientId != ulong.MaxValue;
    }

    public void SetWeaponHolder(ulong clientId)
    {
        weaponHolderClientId = clientId;
    }

    public bool IsHeldBy(ulong clientId)
    {
        return weaponHolderClientId == clientId;
    }
}