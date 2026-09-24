using System.Collections;
using UnityEngine;

public class AssaultRifle : Weapons
{
    public GameObject bulletPrefab; // Prefab of the bullet to instantiate
    public InputSystem_Actions arControlls;
    [SerializeField] private bool isReloading = false;
    [SerializeField] private bool isShooting = false;
    [SerializeField] private Transform bulletFirePos; // Reference to the instantiated bullet

    // Start is called once before the first execution of Update after the MonoBehaviour is created


    protected override void Start()
    {
        base.Start();
        // Additional initialization for AssaultRifle if needed
        Damage = 25; // damage per shor 
        FireRate = 0.1f;// interval between each shot
        MagazineSize = 40; // number of bullets in a magazine
        CurrentAmmo = MagazineSize; // initialize current ammo
        ReloadSpeed = 2.5f; // time taken to reload the assolt rifel



    }
    protected override void Update()
    {
        base.Update();
        // Additional update logic for AssaultRifle if needed
      
       if ((!isShooting && arControlls.Player.Attack.IsPressed()) && CurrentAmmo > 0)
        {
            Shoot();
        }
        if ((arControlls.Player.Reload.triggered || CurrentAmmo == 0) && !isReloading)
        {
            Reload();
        }


    }
    private void Awake()
    {
        arControlls = new InputSystem_Actions();
    }
    private void OnEnable()
    {
        arControlls.Enable();
        Debug.Log(arControlls.Player.Reload);
    }
    private void OnDisable()
    {
        arControlls.Disable();
    }
  
    public override void Shoot()
    {
       
      
            StartCoroutine(enumerator());
            isShooting = true;
        
        
        // Debug.Log("Assault Rifle fired!");
    }
    public override void Reload()
    {
        base.Reload();
        StartCoroutine(reloadEnumerator());
        isReloading = true;


    }

    IEnumerator reloadEnumerator()
    {
        yield return new WaitForSeconds(ReloadSpeed);

        if (CurrentAmmo < MagazineSize)
        {
            CurrentAmmo = MagazineSize; // refill the magazine
        }

        // Additional reload logic for AssaultRifle if needed
        Debug.Log("Assault Rifle reloaded!");
        isReloading = false;
    }
    IEnumerator enumerator()
    {
        yield return new WaitForSeconds(FireRate);
        if (CurrentAmmo > 0)
        {
            Instantiate(bulletPrefab, bulletFirePos.position, transform.rotation  * Quaternion.Euler(0,180,0));//spanwn the bullet
            CurrentAmmo--;
        }
        isShooting = false;

    }
}
