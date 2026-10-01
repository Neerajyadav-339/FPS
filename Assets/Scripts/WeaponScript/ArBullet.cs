using UnityEngine;

public class ArBullet : MonoBehaviour
{
    public float bulletSpeed = 20.0f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        BulletMovement();
    }
    public void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("WildAnimal"))
        {
            Destroy(collision.gameObject);
            Destroy(gameObject);
        }
        if (collision.gameObject.CompareTag("Ground"))
        {
            Destroy(gameObject);
        }
    }
    public void BulletMovement()
    {
        transform.Translate(Vector3.forward * bulletSpeed * Time.deltaTime);
    }
}
