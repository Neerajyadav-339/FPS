using UnityEngine;

public class ThrowScript : MonoBehaviour
{
    public GameObject throwablePrefab; // Prefab of the throwable object to instantiate
    public Rigidbody throwableRigidbody; // Reference to the instantiated throwable object
    public float damage = 50f; // Damage dealt by the throwable object   
    public float throwForce = 10f; // Force applied to the throwable object when thrown
    public float throwSpeed = 20f; // Speed at which the throwable object moves
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
