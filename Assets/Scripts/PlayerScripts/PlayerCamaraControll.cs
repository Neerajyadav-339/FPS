using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class PlayerCamaraControll : NetworkBehaviour
{
    private InputSystem_Actions playerCamaraControlles;

    private Camera playerCamera;
    private AudioListener playerAudioListener;

    public float mouseSensitivity = 100f;
    public float touchSensitivity = 0.2f;
    public float heightCamara = 5f;
    public float distanceCamara = 2f;

    private Transform player;

    public float xRotation = 0f;
    public float yRotation = 0f;

    private int activeLookTouchId = -1;
    private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

    private void Awake()
    {
        playerCamaraControlles = new InputSystem_Actions();

        playerCamera = GetComponent<Camera>();
        playerAudioListener = GetComponent<AudioListener>();

        if (playerCamera != null)
            playerCamera.enabled = false;

        if (playerAudioListener != null)
            playerAudioListener.enabled = false;
    }

    public override void OnNetworkSpawn()
    {
        bool isLocalPlayer = IsOwner;

        if (playerCamera != null)
            playerCamera.enabled = isLocalPlayer;

        if (playerAudioListener != null)
            playerAudioListener.enabled = isLocalPlayer;

        if (isLocalPlayer)
        {
            player = NetworkObject.transform;
            playerCamaraControlles.Enable();
        }
        else
        {
            playerCamaraControlles.Disable();
        }
    }

    public override void OnNetworkDespawn()
    {
        playerCamaraControlles.Disable();
        activeLookTouchId = -1;

        if (playerCamera != null)
            playerCamera.enabled = false;

        if (playerAudioListener != null)
            playerAudioListener.enabled = false;
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        playerCamaraControlles?.Dispose();
    }

    private void LateUpdate()
    {
        if (!IsOwner || player == null)
            return;

        LookMovement();
    }

    public void LookMovement()
    {
        float lookX = 0f;
        float lookY = 0f;
        bool anyTouchActive = false;

        if (Touchscreen.current != null)
        {
            bool foundActiveLookTouch = false;

            foreach (var touch in Touchscreen.current.touches)
            {
                var phase = touch.phase.ReadValue();
                bool isTouchActive = touch.press.isPressed ||
                                     phase == UnityEngine.InputSystem.TouchPhase.Began ||
                                     phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                                     phase == UnityEngine.InputSystem.TouchPhase.Stationary;

                if (!isTouchActive)
                    continue;

                anyTouchActive = true;
                int touchId = touch.touchId.ReadValue();

                // Only claim a touch for camera rotation if it starts on the right side and NOT on a UI button
                if (activeLookTouchId == -1 && phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    Vector2 startPos = touch.position.ReadValue();
                    if (startPos.x > Screen.width * 0.4f && !IsPositionOverUI(startPos))
                    {
                        activeLookTouchId = touchId;
                    }
                }

                if (touchId == activeLookTouchId)
                {
                    foundActiveLookTouch = true;

                    if (phase == UnityEngine.InputSystem.TouchPhase.Moved)
                    {
                        Vector2 delta = touch.delta.ReadValue();
                        lookX = delta.x * touchSensitivity;
                        lookY = delta.y * touchSensitivity;
                    }
                }
            }

            if (!foundActiveLookTouch)
            {
                activeLookTouchId = -1;
            }
        }

        if (!anyTouchActive)
        {
            Vector2 lookInput = playerCamaraControlles.Player.Look.ReadValue<Vector2>();
            lookX = lookInput.x * mouseSensitivity * Time.deltaTime;
            lookY = lookInput.y * mouseSensitivity * Time.deltaTime;
        }

        player.Rotate(Vector3.up * lookX);

        xRotation -= lookY;
        xRotation = Mathf.Clamp(xRotation, -40f, 60f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.localPosition = new Vector3(0f, heightCamara, -distanceCamara);
    }

    private bool IsPositionOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPos
        };

        uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, uiRaycastResults);
        return uiRaycastResults.Count > 0;
    }
}