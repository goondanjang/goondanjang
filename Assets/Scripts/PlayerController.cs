using UnityEngine;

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

        if (Input.GetMouseButtonDown(0))
        {
            isDragging = true;
            prevPointerX = Input.mousePosition.x;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            float currX = Input.mousePosition.x;
            float diffScreenX = currX - prevPointerX;
            prevPointerX = currX;

            float worldWidth = mainCam.orthographicSize * 2f * mainCam.aspect;
            deltaX = (diffScreenX / Screen.width) * worldWidth;
        }
        else
        {
            float keyInput = Input.GetAxisRaw("Horizontal");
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