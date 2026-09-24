using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class Shotgun : Weapons
{
    [SerializeField] public Transform bulletFirePos;

    [SerializeField] private GameObject shotgunShall;
    [SerializeField] private GameObject shotgunPellet;
    [SerializeField] public Transform shellEjection;

    [SerializeField] private float pelletPosx;
    [SerializeField] private bool isReloading = false;
    [SerializeField] private bool isShooting = false;
    [SerializeField] private InputSystem_Actions shotgunInput;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        // Additional initialization for Shotgun if needed
        Damage = 50; // damage per shot
        FireRate = 1.0f; // interval between each shot
        MagazineSize = 7; // number of bullets in a magazine
        CurrentAmmo = MagazineSize; // initialize current ammo
        ReloadSpeed = 4.4f; // time taken to reload the Shotgun
    }

    protected override void Update()
    {
        base.Update();
        if (shotgunInput.Player.Attack.IsPressed() &&!isShooting)
        {
            Shoot();
        }
        if((shotgunInput.Player.Reload.triggered || CurrentAmmo == 0 )&& !isReloading)
        {
            Reload();
        }
       
    }
    public void Awake()
    {
        shotgunInput = new InputSystem_Actions();
    }
    public void OnEnable()
    {
        shotgunInput.Enable();
    }
    public void OnDisable()
    {
        shotgunInput.Disable();
    }
    public override void Shoot()
    {
        StartCoroutine(ShootEnumerator());
        isShooting = true;
    }
    public override void Reload()
    {
        base.Reload();
       StartCoroutine(ReloadEnumerator());
        isReloading = true;

    }
    IEnumerator ShootEnumerator()
    {
        

        yield return new WaitForSeconds (FireRate);
        pelletPosx = Random.Range(-0.2f,0.2f);
        if (CurrentAmmo > 0) 
        {
            Instantiate(shotgunShall, shellEjection.position, transform.rotation * Quaternion.Euler(0, 180, 0));

            Instantiate(shotgunPellet,bulletFirePos.position, transform.rotation * Quaternion.Euler(-pelletPosx,pelletPosx,0));

            

            CurrentAmmo--;
        }
        isShooting = false;
    }
    IEnumerator ReloadEnumerator()
    {
        yield return new WaitForSeconds(ReloadSpeed);
      if(CurrentAmmo < MagazineSize)
        {
            CurrentAmmo = MagazineSize;
        }
        isReloading = false;
    }
}
   

