using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public GameObject enemyPrefab;
    public float spawnInterval = 1.0f;
    public float spawnXRange = 2.2f;
    public float spawnY = 5.5f;

    public int Score { get; private set; }
    public bool IsGameOver { get; private set; }

    private float spawnTimer;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        if (IsGameOver)
            return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval && enemyPrefab != null)
        {
            spawnTimer = 0f;
            float randomX = Random.Range(-spawnXRange, spawnXRange);
            Vector3 spawnPos = new Vector3(randomX, spawnY, 0f);
            Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
        }
    }

    public void AddScore(int amount)
    {
        Score += amount;
    }

    public void GameOver()
    {
        IsGameOver = true;
    }

    void OnGUI()
    {
        GUI.Label(new Rect(20, 20, 250, 40), "Score: " + Score);

        if (IsGameOver)
        {
            if (GUI.Button(new Rect(Screen.width / 2f - 80, Screen.height / 2f - 25, 160, 50), "Restart"))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}