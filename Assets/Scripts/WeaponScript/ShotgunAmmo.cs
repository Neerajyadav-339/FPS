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
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        pelletRB=GetComponent<Rigidbody>(); 

        if (ammoPart == Ammoparts.Shell)
        {
            AmmoShell();
        }
        else if (ammoPart == Ammoparts.Pellet)
        {
            AmmoPellet();
        }

    }

    // Update is called once per frame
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
    }
    public void AmmoShell()
    {

        transform.Rotate(Vector3.left * shellSpeed * Time.deltaTime);
    }
    public void AmmoPellet()
    {

      pelletRB.AddForce(Vector3.forward * pelletForce , ForceMode.Impulse);  
    }
}
