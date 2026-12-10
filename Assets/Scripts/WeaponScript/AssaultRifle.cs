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

    public override void Shoot(Vector3 aimPoint)
    {
        if (!IsServer) return;
        if (isShooting || isReloading || CurrentAmmo <= 0) return;

        if (bulletPrefab == null || bulletFirePos == null)
        {
            Debug.LogError("AssaultRifle: bulletPrefab or bulletFirePos is not assigned!");
            return;
        }

        Vector3 shootDir = (aimPoint - bulletFirePos.position).normalized;
        if (shootDir.sqrMagnitude < 0.0001f) shootDir = transform.forward;

        GameObject bullet = Instantiate(
            bulletPrefab,
            bulletFirePos.position,
            Quaternion.LookRotation(shootDir)
        );

        NetworkObject shooterObj = NetworkManager.SpawnManager.GetPlayerNetworkObject(CurrentHolderClientId);
        ArBullet arBullet = bullet.GetComponent<ArBullet>();
        if (arBullet != null)
        {
            arBullet.InitBullet(Damage, CurrentHolderClientId, shooterObj != null ? shooterObj.gameObject : null);
        }

        NetworkObject bulletNetworkObject = bullet.GetComponent<NetworkObject>();
        if (bulletNetworkObject != null)
        {
            bulletNetworkObject.Spawn();
        }
        else
        {
            Debug.LogError("Assault Rifle bullet prefab is missing a NetworkObject!");
            Destroy(bullet);
            return;
        }

        CurrentAmmo--;
        StartCoroutine(FireCooldownCoroutine());
    }

    public override void Reload()
    {
        if (!IsServer) return;
        if (CurrentAmmo < MagazineSize && !isReloading)
        {
            base.Reload();
            StartCoroutine(ReloadCoroutine());
        }
    }

    private IEnumerator FireCooldownCoroutine()
    {
        isShooting = true;
        yield return new WaitForSeconds(FireRate);
        isShooting = false;
    }

    private IEnumerator ReloadCoroutine()
    {
        isReloading = true;
        yield return new WaitForSeconds(ReloadSpeed);
        CurrentAmmo = MagazineSize;
        isReloading = false;
    }
}