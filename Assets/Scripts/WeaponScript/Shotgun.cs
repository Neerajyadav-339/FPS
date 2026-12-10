using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class Shotgun : Weapons
{
    [SerializeField] public Transform bulletFirePos;

    [SerializeField] private GameObject shotgunShall;
    [SerializeField] private GameObject shotgunPellet;
    [SerializeField] public Transform shellEjection;

    [Header("Spread Settings")]
    [SerializeField] private int pelletsPerShot = 1;
    [SerializeField] private float spreadAngle = 2.0f;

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

    public override void Shoot(Vector3 aimPoint)
    {
        if (!IsServer) return;
        if (isShooting || isReloading || CurrentAmmo <= 0) return;

        if (shotgunPellet == null || bulletFirePos == null)
        {
            Debug.LogError("Shotgun: shotgunPellet or bulletFirePos is not assigned!");
            return;
        }

        Vector3 baseDir = (aimPoint - bulletFirePos.position).normalized;
        if (baseDir.sqrMagnitude < 0.0001f) baseDir = transform.forward;

        NetworkObject shooterObj = NetworkManager.SpawnManager.GetPlayerNetworkObject(CurrentHolderClientId);
        int count = Mathf.Max(1, pelletsPerShot);
        float damagePerPellet = Damage / count;

        for (int i = 0; i < count; i++)
        {
            Quaternion spreadRot = Quaternion.Euler(
                Random.Range(-spreadAngle, spreadAngle),
                Random.Range(-spreadAngle, spreadAngle),
                0f
            );

            Vector3 pelletDir = (spreadRot * baseDir).normalized;

            // ShotgunAmmo applies force along -transform.forward, so face -pelletDir
            Quaternion pelletRot = Quaternion.LookRotation(-pelletDir);

            GameObject pellet = Instantiate(shotgunPellet, bulletFirePos.position, pelletRot);

            ShotgunAmmo pelletScript = pellet.GetComponent<ShotgunAmmo>();
            if (pelletScript != null)
            {
                pelletScript.InitPellet(damagePerPellet, CurrentHolderClientId, shooterObj != null ? shooterObj.gameObject : null);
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
            }
        }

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
        isReloading = false;
    }
}