using UnityEngine;
using System.Collections;
using Unity.Netcode;

public class SMG : Weapons
{
    public GameObject bulletPrefab; // Prefab of the bullet to instantiate

    [SerializeField] private bool isReloading = false;
    [SerializeField] private bool isShooting = false;
    [SerializeField] private Transform bulletFirePos;

    protected override void Start()
    {
        base.Start();

        Damage = 15;
        FireRate = 0.07f;
        MagazineSize = 30;
        CurrentAmmo = MagazineSize;
        ReloadSpeed = 2.0f;
    }

    protected override void Update()
    {
        base.Update();
    }

    public override void Shoot()
    {
        if (!isShooting && CurrentAmmo > 0)
        {
            StartCoroutine(enumerator());
            isShooting = true;
        }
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
            CurrentAmmo = MagazineSize;
        }

        Debug.Log("SMG Rifle reloaded!");
        isReloading = false;
    }

    IEnumerator enumerator()
    {
        yield return new WaitForSeconds(FireRate);

        if (CurrentAmmo > 0)
        {
            GameObject bullet = Instantiate(
                bulletPrefab,
                bulletFirePos.position,
                transform.rotation * Quaternion.Euler(0, 180, 0)
            );

            NetworkObject bulletNetworkObject =
                bullet.GetComponent<NetworkObject>();

            if (bulletNetworkObject != null)
            {
                bulletNetworkObject.Spawn();
            }
            else
            {
                Debug.LogError(
                    "SMG bullet prefab does not have a NetworkObject!"
                );
            }

            CurrentAmmo--;
        }

        isShooting = false;
    }
}