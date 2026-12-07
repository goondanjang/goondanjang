using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 10f;
    public float xLimit = 2.4f;
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireInterval = 0.25f;

    private float fireTimer;
    private bool isDragging;
    private float prevPointerX;
    private Camera mainCam;

    void Start()
    {
        mainCam = Camera.main;
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            return;

        HandleMove();
        HandleAutoFire();
    }

    void HandleMove()
    {
        float deltaX = 0f;
        bool pointerPressed = false;
        bool pointerHeld = false;
        float pointerX = 0f;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            pointerHeld = true;
            pointerX = Touchscreen.current.primaryTouch.position.ReadValue().x;
            pointerPressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        }
        else if (Mouse.current != null)
        {
            pointerHeld = Mouse.current.leftButton.isPressed;
            pointerX = Mouse.current.position.ReadValue().x;
            pointerPressed = Mouse.current.leftButton.wasPressedThisFrame;
        }

        if (pointerPressed)
        {
            isDragging = true;
            prevPointerX = pointerX;
        }
        else if (!pointerHeld)
        {
            isDragging = false;
        }

        if (isDragging && pointerHeld)
        {
            float diffScreenX = pointerX - prevPointerX;
            prevPointerX = pointerX;

            if (mainCam != null && Screen.width > 0)
            {
                float worldWidth = mainCam.orthographicSize * 2f * mainCam.aspect;
                deltaX = (diffScreenX / Screen.width) * worldWidth;
            }
        }
        else if (Keyboard.current != null)
        {
            float keyInput = 0f;
            if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)
                keyInput -= 1f;
            if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed)
                keyInput += 1f;
            deltaX = keyInput * moveSpeed * Time.deltaTime;
        }

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x + deltaX, -xLimit, xLimit);
        transform.position = pos;
    }

    void HandleAutoFire()
    {
        fireTimer += Time.deltaTime;
        if (fireTimer >= fireInterval && bulletPrefab != null && firePoint != null)
        {
            fireTimer = 0f;
            Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
        }
    }
}