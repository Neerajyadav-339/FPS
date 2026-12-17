using System.Collections;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public class ShotgunAmmo : NetworkBehaviour
{
    public enum Ammoparts
    {
        Shell,
        Pellet
    }

    [SerializeField] private Ammoparts ammoPart;
    [SerializeField] private float shellSpeed;
    [SerializeField] private float pelletForce;
    [SerializeField] private Rigidbody pelletRB;
    [SerializeField] private Rigidbody shellRB;
    [SerializeField] private float shellLifeSP = 5.0f;
    [SerializeField] private float pelletLifeSP = 8.0f;

    private float pelletDamage = 50f;
    private ulong shooterClientId = ulong.MaxValue;

    private NetworkTransform networkTransform;
    private bool isDespawning = false;

    private void Awake()
    {
        networkTransform = GetComponent<NetworkTransform>();

        if (pelletRB == null && ammoPart == Ammoparts.Pellet)
            pelletRB = GetComponent<Rigidbody>();

        if (shellRB == null && ammoPart == Ammoparts.Shell)
            shellRB = GetComponent<Rigidbody>();
    }

    public void InitPellet(float damage, ulong attackerClientId, GameObject shooterRoot = null)
    {
        pelletDamage = damage;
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

    private void Start()
    {
        if (ammoPart == Ammoparts.Shell && !IsSpawned)
        {
            AmmoShell();
            StartCoroutine(ShellDestroy());
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (ammoPart == Ammoparts.Pellet)
        {
            if (IsServer)
            {
                if (pelletRB != null) pelletRB.isKinematic = false;
                AmmoPellet();
                StartCoroutine(PelletsDestroy());
            }
            else if (networkTransform != null && pelletRB != null)
            {
                pelletRB.isKinematic = true;
            }
            else
            {
                AmmoPellet();
            }
        }
        else if (ammoPart == Ammoparts.Shell)
        {
            if (IsServer)
            {
                AmmoShell();
                StartCoroutine(ShellDestroy());
            }
            else if (networkTransform != null && shellRB != null)
            {
                shellRB.isKinematic = true;
            }
        }
    }

    public void OnCollisionEnter(Collision collision)
    {
        if (ammoPart == Ammoparts.Shell)
            return;

        if (!IsServer || isDespawning)
            return;

        PlayerHealth hitPlayer = collision.gameObject.GetComponentInParent<PlayerHealth>();
        if (hitPlayer != null)
        {
            if (hitPlayer.OwnerClientId == shooterClientId)
                return;
            if (TeamLobbyManager.Instance != null && TeamLobbyManager.Instance.AreTeammates(shooterClientId, hitPlayer.OwnerClientId))
            {
                return;
            }


            hitPlayer.TakeDamage(pelletDamage, shooterClientId);
            DespawnSelf();
            return;
        }

        if (collision.gameObject.CompareTag("WildAnimal"))
        {
            DespawnTarget(collision.gameObject);
            DespawnSelf();
            return;
        }

        if (gameObject.CompareTag("Ammo") && collision.gameObject.CompareTag("Ground"))
        {
            DespawnSelf();
        }
    }

    public void AmmoShell()
    {
        if (shellRB == null) return;

        shellRB.AddForce(transform.right * shellSpeed, ForceMode.Impulse);
        shellRB.AddTorque(Vector3.up * shellSpeed, ForceMode.Impulse);
    }

    public void AmmoPellet()
    {
        if (pelletRB == null) return;

        pelletRB.AddForce(-transform.forward * pelletForce, ForceMode.Impulse);
    }

    private IEnumerator ShellDestroy()
    {
        yield return new WaitForSeconds(shellLifeSP);
        DespawnSelf();
    }

    private IEnumerator PelletsDestroy()
    {
        yield return new WaitForSeconds(pelletLifeSP);
        DespawnSelf();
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

    private void DespawnSelf()
    {
        if (isDespawning) return;
        isDespawning = true;

        if (NetworkObject != null && NetworkObject.IsSpawned)
        {
            if (IsServer)
            {
                NetworkObject.Despawn();
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }
}