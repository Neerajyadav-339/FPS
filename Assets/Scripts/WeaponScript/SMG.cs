using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class SMG : Weapons
{
    public GameObject bulletPrefab;

    [SerializeField] private bool isShooting = false;
    [SerializeField] private Transform bulletFirePos;

    protected override void Awake()
    {
        base.Awake();

        Damage = 20;
        FireRate = 0.04f;
        MagazineSize = 30;
        CurrentAmmo = MagazineSize;
        ReloadSpeed = 2.0f;
    }

    public override void Shoot(Vector3 aimPoint)
    {
        if (!IsServer) return;
        if (isShooting || IsReloading || CurrentAmmo <= 0) return;

        if (bulletPrefab == null || bulletFirePos == null)
        {
            Debug.LogError("SMG: bulletPrefab or bulletFirePos is not assigned!");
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
            Debug.LogError("SMG bullet prefab is missing a NetworkObject!");
            Destroy(bullet);
            return;
        }

        ConsumeAmmoAndCheckAutoReload();
        StartCoroutine(FireCooldownCoroutine());
    }

    private IEnumerator FireCooldownCoroutine()
    {
        isShooting = true;
        yield return new WaitForSeconds(FireRate);
        isShooting = false;
    }
}