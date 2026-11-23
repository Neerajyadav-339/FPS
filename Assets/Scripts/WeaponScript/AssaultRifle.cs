using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class AssaultRifle : Weapons
{
    public GameObject bulletPrefab;

    [SerializeField] private bool isReloading = false;
    [SerializeField] private bool isShooting = false;
    [SerializeField] private Transform bulletFirePos;

    protected override void Start()
    {
        base.Start();

        Damage = 25;
        FireRate = 0.1f;
        MagazineSize = 40;
        CurrentAmmo = MagazineSize;
        ReloadSpeed = 2.5f;
    }

    protected override void Update()
    {
        base.Update();
    }

    public override void Shoot()
    {
        if ((!isShooting && CurrentAmmo > 0) && !isReloading)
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

        Debug.Log("Assault Rifle reloaded!");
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
                    "Assault Rifle bullet prefab does not have a NetworkObject!"
                );
            }

            CurrentAmmo--;
        }

        isShooting = false;
    }
}