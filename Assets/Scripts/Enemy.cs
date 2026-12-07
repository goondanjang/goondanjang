using UnityEngine;

public class Enemy : MonoBehaviour
{
    public float speed = 4f;
    public float bottomDestroyY = -6f;

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            return;

        transform.Translate(Vector3.down * speed * Time.deltaTime);

        if (transform.position.y < bottomDestroyY)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameOver();
            }
            Destroy(gameObject);
        }
    }
}