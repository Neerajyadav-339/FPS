using UnityEngine;

public class GateScript : MonoBehaviour
{
    public GameObject gateRefLeft;
    public GameObject gateRefRight;
    public InputSystem_Actions inputActions;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    void Awake()
    {
        inputActions = new InputSystem_Actions();
        
    }
    void OnEnable()
    {
        inputActions.Player.Enable();
    }
    void OnDisable()
    {
        inputActions.Player.Disable();
    }
    // Update is called once per frame
    void Update()
    {
        if (inputActions.Player.Interaction.IsPressed())
        {
            OpenGate();
        }
    }
    public void OpenGate()
    {
        gateRefLeft.transform.rotation = Quaternion.Euler(0, 90, 0);
        gateRefRight.transform.rotation = Quaternion.Euler(0, -90, 0);
    }
}
