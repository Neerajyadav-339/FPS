using UnityEngine;

public class PlayerMovementScript : MonoBehaviour
{
    private InputSystem_Actions playerControlles;
    public float moveSpeed = 5f;
    void Awake()
    {
        playerControlles = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        playerControlles    .Enable();
        Debug.Log(playerControlles.Player.Move);
    }

    void Update()
    {
        CharMovement();
      


    }
    public void CharMovement()
    {         
        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();
        float horizontalInput = playerInput.x;
        float verticalInput = playerInput.y;
        transform.Translate(new Vector3(horizontalInput, 0, verticalInput) * Time.deltaTime * moveSpeed);
    }
   
}
