using System.Collections;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public class ArBullet : NetworkBehaviour
{
    public float bulletSpeed = 20.0f;
    public float bulletLifeSP = 8.0f;

    [Header("Hit Detection (No Rigidbody Needed)")]
    [SerializeField] private float hitRadius = 0.08f;
    [SerializeField] private LayerMask hitLayers = ~0;

    private float bulletDamage = 20f;
    private ulong shooterClientId = ulong.MaxValue;
    private Transform shooterRootTransform;

    private NetworkTransform networkTransform;
    private bool isDespawning = false;

    private void Awake()
    {
        networkTransform = GetComponent<NetworkTransform>();

        // Force bullet colliders to Trigger so they never physically push players
        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            if (col != null)
            {
                col.isTrigger = true;
            }
        }
    }

    public void InitBullet(float damage, ulong attackerClientId, GameObject shooterRoot = null)
    {
        bulletDamage = damage;
        shooterClientId = attackerClientId;
        shooterRootTransform = shooterRoot != null ? shooterRoot.transform : null;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            StartCoroutine(BulletDestroy());
        }
    }

    private void Update()
    {
        if (isDespawning)
            return;

        if (networkTransform != null && !IsServer)
            return;

        float stepDistance = bulletSpeed * Time.deltaTime;

        if (IsServer)
        {
            CheckPathForHits(stepDistance);
            if (isDespawning)
                return;
        }

        BulletMovement(stepDistance);
    }

    private void CheckPathForHits(float stepDistance)
    {
        // 1. Catch point-blank shots where the bullet spawns already touching a target
        Collider[] overlaps = Physics.OverlapSphere(
            transform.position,
            hitRadius,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider col in overlaps)
        {
            if (TryHandleHit(col))
                return;
        }

        // 2. Sweep along this frame's travel path so fast bullets never skip through players
        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position,
            hitRadius,
            transform.forward,
            stepDistance,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        if (hits.Length > 1)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        }

        foreach (RaycastHit hit in hits)
        {
            if (TryHandleHit(hit.collider))
                return;
        }
    }

    private bool TryHandleHit(Collider col)
    {
        if (col == null || isDespawning)
            return false;

        // Ignore self, shooter (and shooter's held weapon), and other bullets
        if (col.transform.root == transform)
            return false;

        if (shooterRootTransform != null && col.transform.root == shooterRootTransform)
            return false;

        if (col.GetComponentInParent<ArBullet>() != null)
            return false;

        PlayerHealth hitPlayer = col.GetComponentInParent<PlayerHealth>();
        if (hitPlayer != null)
        {
            if (hitPlayer.OwnerClientId == shooterClientId || hitPlayer.IsDead)
                return false;
            if (TeamLobbyManager.Instance != null && TeamLobbyManager.Instance.AreTeammates(shooterClientId, hitPlayer.OwnerClientId))
            {
                return false;
            }

            Debug.Log($"BULLET HIT | Shooter: Player {shooterClientId} -> Target: Player {hitPlayer.OwnerClientId} | Damage: {bulletDamage}");
            hitPlayer.TakeDamage(bulletDamage, shooterClientId);
            DespawnBullet();
            return true;
        }

        if (col.CompareTag("WildAnimal"))
        {
            DespawnTarget(col.gameObject);
            DespawnBullet();
            return true;
        }

        if (col.CompareTag("Ground"))
        {
            DespawnBullet();
            return true;
        }

        return false;
    }

    public void BulletMovement(float stepDistance)
    {
        transform.Translate(Vector3.forward * stepDistance);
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