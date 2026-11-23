using System.Collections;
using UnityEngine;

public class ShotgunAmmo : MonoBehaviour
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

    void Start()
    {
        if (ammoPart == Ammoparts.Shell)
        {
            StartCoroutine(ShellDestroy());
            AmmoShell();
        }
        else if (ammoPart == Ammoparts.Pellet)
        {
            StartCoroutine(PelletsDestroy());
            AmmoPellet();
        }
    }

    void Update()
    {
    }

    public void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("WildAnimal"))
        {
            Destroy(collision.gameObject);
            Destroy(gameObject);
        }

        if (gameObject.CompareTag("Ammo") &&
            collision.gameObject.CompareTag("Ground"))
        {
            Destroy(gameObject);
        }
    }

    public void AmmoShell()
    {
        shellRB.AddForce(
            transform.right * shellSpeed * Time.deltaTime,
            ForceMode.Impulse);

        transform.Rotate(
            Vector3.up * shellSpeed * Time.deltaTime);
    }

    public void AmmoPellet()
    {
        pelletRB.AddForce(
            -transform.forward * pelletForce,
            ForceMode.Impulse);
    }

    IEnumerator ShellDestroy()
    {
        yield return new WaitForSeconds(shellLifeSP);
        Destroy(gameObject);
    }

    IEnumerator PelletsDestroy()
    {
        yield return new WaitForSeconds(pelletLifeSP);
        Destroy(gameObject);
    }
}