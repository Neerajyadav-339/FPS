using UnityEngine;
using System.Collections;

public class SMG : Weapons
{
    public GameObject bulletPrefab; // Prefab of the bullet to instantiate
/*    public InputSystem_Actions smgControlls;
*/  [SerializeField] private bool isReloading = false;
    [SerializeField] private bool isShooting = false;
    [SerializeField] private Transform bulletFirePos;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        Damage = 15; // damage per shot
        FireRate = 0.07f; // interval between each shot
        MagazineSize = 30; // number of bullets in a magazine
        CurrentAmmo = MagazineSize; // initialize current ammo
        ReloadSpeed = 2.0f; // time taken to reload the SMG
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();
      

       
      


    }
  /*  private void Awake()
    {
        smgControlls = new InputSystem_Actions();
    }
    private void OnEnable()
    {
        smgControlls.Enable();
        Debug.Log(smgControlls.Player.Reload);
    }
    private void OnDisable()
    {
        smgControlls.Disable();
    }
*/
    public override void Shoot()
    {

        if (!isShooting && CurrentAmmo > 0)
        {


            StartCoroutine(enumerator());
            isShooting = true;
        }

        // Debug.Log("Assault Rifle fired!");
    }
    public override void Reload()
    {
  if (CurrentAmmo < MagazineSize && !isReloading)
            {

                base.Reload();
            StartCoroutine(reloadEnumerator());
            isReloading = true;
        }

    }
    IEnumerator reloadEnumerator()
    {
        yield return new WaitForSeconds(ReloadSpeed);

        if (CurrentAmmo < MagazineSize)
        {
            CurrentAmmo = MagazineSize; // refill the magazine
        }

        // Additional reload logic for SMG if needed
        Debug.Log("SMG Rifle reloaded!");
        isReloading = false;
    }
    IEnumerator enumerator()
    {
        yield return new WaitForSeconds(FireRate);
        if (CurrentAmmo > 0)
        {
            Instantiate(bulletPrefab, bulletFirePos.position, transform.rotation * Quaternion.Euler(0, 180, 0));//spanwn the bullet
            CurrentAmmo--;
        }
        isShooting = false;

    }
}
