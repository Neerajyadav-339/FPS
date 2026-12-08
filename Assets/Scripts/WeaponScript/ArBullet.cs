using System.Collections;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public class ArBullet : NetworkBehaviour
{
    public float bulletSpeed = 20.0f;
    public float bulletLifeSP = 8.0f;

    private float bulletDamage = 20f;
    private ulong shooterClientId = ulong.MaxValue;

    private NetworkTransform networkTransform;
    private Rigidbody bulletRb;
    private bool isDespawning = false;

    private void Awake()
    {
        networkTransform = GetComponent<NetworkTransform>();
        bulletRb = GetComponent<Rigidbody>();
    }

    public void InitBullet(float damage, ulong attackerClientId, GameObject shooterRoot = null)
    {
        bulletDamage = damage;
        shooterClientId = attackerClientId;

        if (shooterRoot != null)
        {
            Collider[] bulletColliders = GetComponentsInChildren<Collider>();
            Collider[] shooterColliders = shooterRoot.GetComponentsInChildren<Collider>();

            foreach (var bCol in bulletColliders)
            {
                foreach (var sCol in shooterColliders)
                {
                    if (bCol != null && sCol != null)
                    {
                        Physics.IgnoreCollision(bCol, sCol, true);
                    }
                }
            }
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsServer && bulletRb != null && networkTransform != null)
        {
            bulletRb.isKinematic = true;
        }

        if (IsServer)
        {
            StartCoroutine(BulletDestroy());
        }
    }

    private void Update()
    {
        if (networkTransform != null && !IsServer)
            return;

        BulletMovement();
    }

    public void OnCollisionEnter(Collision collision)
    {
        if (!IsServer || isDespawning)
            return;

        PlayerHealth hitPlayer = collision.gameObject.GetComponentInParent<PlayerHealth>();
        if (hitPlayer != null)
        {
            if (hitPlayer.OwnerClientId == shooterClientId)
                return;

            hitPlayer.TakeDamage(bulletDamage, shooterClientId);
            DespawnBullet();
            return;
        }

        if (collision.gameObject.CompareTag("WildAnimal"))
        {
            DespawnTarget(collision.gameObject);
            DespawnBullet();
            return;
        }

        if (collision.gameObject.CompareTag("Ground"))
        {
            DespawnBullet();
        }
    }

    public void BulletMovement()
    {
        transform.Translate(Vector3.forward * bulletSpeed * Time.deltaTime);
    }

    private IEnumerator BulletDestroy()
    {
        yield return new WaitForSeconds(bulletLifeSP);
        DespawnBullet();
    }

    private void DespawnTarget(GameObject target)
    {
        NetworkObject targetNetObj = target.GetComponentInParent<NetworkObject>();
        if (targetNetObj != null && targetNetObj.IsSpawned)
        {
            targetNetObj.Despawn();
        }
        else
        {
            Destroy(target);
        }
    }

    private void DespawnBullet()
    {
        if (isDespawning) return;
        isDespawning = true;

        if (NetworkObject != null && NetworkObject.IsSpawned)
        {
            NetworkObject.Despawn();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}