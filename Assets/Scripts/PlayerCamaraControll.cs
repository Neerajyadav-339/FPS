using UnityEngine;

public class PlayerCamaraControll : MonoBehaviour
{
    private InputSystem_Actions playerCamaraControlles;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        playerCamaraControlles = new InputSystem_Actions();
    }

    public void OnEnable()
    {
        playerCamaraControlles.Enable();
    }
    void Update()
    {
        LookMovement();
    }
    public void LookMovement()
    {
        Vector2 lookInput = playerCamaraControlles.Player.Look.ReadValue<Vector2>();
        float mouseX = lookInput.x;
        float mouseY = lookInput.y;
        transform.Rotate(Vector3.up * mouseX * Time.deltaTime);
        transform.Rotate(Vector3.left * mouseY * Time.deltaTime);

    }
}
