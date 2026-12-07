using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 15f;
    public float topDestroyY = 6f;

    void Update()
    {
        transform.Translate(Vector3.up * speed * Time.deltaTime);

        if (transform.position.y > topDestroyY)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(10);
            }
            Destroy(other.gameObject);
            Destroy(gameObject);
        }
    }
}