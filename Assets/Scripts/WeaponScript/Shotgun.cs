using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class Shotgun : Weapons
{
    [SerializeField] public Transform bulletFirePos;

    [SerializeField] private GameObject shotgunShall;
    [SerializeField] private GameObject shotgunPellet;
    [SerializeField] public Transform shellEjection;

    [SerializeField] private float pelletPosx;
    [SerializeField] private bool isReloading = false;
    [SerializeField] private bool isShooting = false;

    protected override void Start()
    {
        base.Start();

        Damage = 50;
        FireRate = 1.0f;
        MagazineSize = 7;
        CurrentAmmo = MagazineSize;
        ReloadSpeed = 4.4f;
    }

    public override void Shoot()
    {
        if (!IsServer) return;
        if (isShooting || isReloading || CurrentAmmo <= 0) return;

        if (shotgunPellet == null || bulletFirePos == null)
        {
            Debug.LogError("Shotgun: shotgunPellet or bulletFirePos is not assigned!");
            return;
        }

        pelletPosx = Random.Range(-0.2f, 0.2f);
        Quaternion pelletRot = transform.rotation * Quaternion.Euler(-pelletPosx, pelletPosx, 0f);

        GameObject pellet = Instantiate(shotgunPellet, bulletFirePos.position, pelletRot);
        NetworkObject shooterObj = NetworkManager.SpawnManager.GetPlayerNetworkObject(CurrentHolderClientId);
        ShotgunAmmo pelletScript = pellet.GetComponent<ShotgunAmmo>();
        if (pelletScript != null)
        {
            pelletScript.InitPellet(Damage, CurrentHolderClientId, shooterObj != null ? shooterObj.gameObject : null);
        }
        NetworkObject pelletNetObj = pellet.GetComponent<NetworkObject>();
        if (pelletNetObj != null)
        {
            pelletNetObj.Spawn();
        }
        else
        {
            Debug.LogError("Shotgun pellet prefab is missing a NetworkObject!");
            Destroy(pellet);
            return;
        }

        // Cosmetic shell casing spawns locally on Host and all Clients
        if (shotgunShall != null && shellEjection != null)
        {
            SpawnShellVisualRpc(shellEjection.position, transform.rotation * Quaternion.Euler(0f, 180f, 0f));
        }

        CurrentAmmo--;
        StartCoroutine(ShootEnumerator());
    }

    [Rpc(SendTo.Everyone)]
    private void SpawnShellVisualRpc(Vector3 spawnPos, Quaternion spawnRot)
    {
        if (shotgunShall != null)
        {
            Instantiate(shotgunShall, spawnPos, spawnRot);
        }
    }

    public override void Reload()
    {
        if (!IsServer) return;
        if (CurrentAmmo < MagazineSize && !isReloading)
        {
            base.Reload();
            StartCoroutine(ReloadEnumerator());
        }
    }

    private IEnumerator ShootEnumerator()
    {
        isShooting = true;
        yield return new WaitForSeconds(FireRate);
        isShooting = false;
    }

    private IEnumerator ReloadEnumerator()
    {
        isReloading = true;
        yield return new WaitForSeconds(ReloadSpeed);
        CurrentAmmo = MagazineSize;
        Debug.Log("Shotgun reloaded!");
        isReloading = false;
    }
}