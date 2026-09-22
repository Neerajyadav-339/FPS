using UnityEngine;

public class ShotgunAmmo : MonoBehaviour
{
    [SerializeField] private GameObject shotgunShall;
    [SerializeField] private GameObject shotgunPellet;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("WildAnimal") && collision.gameObject.CompareTag("Ammo"))
        {
            Destroy(collision.gameObject);
            Destroy(gameObject);
        }
    }
}
