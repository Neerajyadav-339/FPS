using UnityEngine;

public abstract class Weapons : MonoBehaviour
{
    [SerializeField] private string weaponName;
    [SerializeField] private float damage;
    [SerializeField] private float fireRate;
    [SerializeField] private int magazineSize;
    [SerializeField] private float reloadSpeed;
    [SerializeField] private int currentAmmo;


    [SerializeField] private bool isFriendly;// will just push back the friendly player/NPCs and not deal demage to them
    [SerializeField] private bool isEnemy; // will deal demage to enemy 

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
        weaponName = "Reloading" + weaponName;
        
    }
    protected virtual void Start()
    {
        // to initialize the weapon status
        if (magazineSize==0/* Press R to  reload will add leter*/)
        { 
            Reload(); 
            Debug.Log("to check if the weapon is reloaded or not");
        }
    }
    protected virtual void Update()
    {
        // to update the weapon status

    }
    public virtual void Throw()
    {
        // to throw grenadde 


    }

}
