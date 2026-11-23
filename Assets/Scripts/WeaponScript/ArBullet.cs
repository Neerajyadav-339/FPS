using UnityEngine;
using System.Collections;
using Unity.Netcode;

public class ArBullet : NetworkBehaviour
{
    public float bulletSpeed = 20.0f;
    public float bulletLifeSP = 8.0f;

    void Start()
    {
        StartCoroutine(BulletDestroy());
    }

    void Update()
    {
        BulletMovement();
    }

    public void OnCollisionEnter(Collision collision)
    {
        if (!IsServer)
            return;

        if (collision.gameObject.CompareTag("WildAnimal"))
        {
            Destroy(collision.gameObject);

            NetworkObject networkObject =
                GetComponent<NetworkObject>();

            if (networkObject != null && networkObject.IsSpawned)
            {
                networkObject.Despawn();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        if (collision.gameObject.CompareTag("Ground"))
        {
            NetworkObject networkObject =
                GetComponent<NetworkObject>();

            if (networkObject != null && networkObject.IsSpawned)
            {
                networkObject.Despawn();
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    public void BulletMovement()
    {
        transform.Translate(
            Vector3.forward *
            bulletSpeed *
            Time.deltaTime);
    }

    IEnumerator BulletDestroy()
    {
        yield return new WaitForSeconds(bulletLifeSP);

        if (IsServer)
        {
            NetworkObject networkObject =
                GetComponent<NetworkObject>();

            if (networkObject != null && networkObject.IsSpawned)
            {
                networkObject.Despawn();
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}