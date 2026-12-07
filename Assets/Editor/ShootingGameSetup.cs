using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ShootingGameSetup
{
    [MenuItem("Tools/Build Shooting Prototype")]
    public static void BuildPrototype()
    {
        EnsureTag("Player");
        EnsureTag("Enemy");

        Directory.CreateDirectory("Assets/Scripts");
        Directory.CreateDirectory("Assets/Prefabs");

        WriteScripts();
        AssetDatabase.Refresh();

        Type playerCtrlType = FindType("PlayerController");
        Type bulletType = FindType("Bullet");
        Type enemyType = FindType("Enemy");
        Type gmType = FindType("GameManager");

        if (playerCtrlType == null || bulletType == null || enemyType == null || gmType == null)
        {
            Debug.LogWarning("Scripts were just written. Waiting for compilation; run Tools -> Build Shooting Prototype once more.");
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(0f, 0f, -10f);
        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.08f, 0.1f, 0.16f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        Sprite squareSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        GameObject bulletPrefab = CreateBulletPrefab(squareSprite, bulletType);
        GameObject enemyPrefab = CreateEnemyPrefab(squareSprite, enemyType);

        GameObject playerObj = new GameObject("Player");
        playerObj.tag = "Player";
        playerObj.transform.position = new Vector3(0f, -3.5f, 0f);
        playerObj.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
        SpriteRenderer playerSr = playerObj.AddComponent<SpriteRenderer>();
        playerSr.sprite = squareSprite;
        playerSr.color = new Color(0.2f, 0.8f, 1f);

        Rigidbody2D playerRb = playerObj.AddComponent<Rigidbody2D>();
        playerRb.bodyType = RigidbodyType2D.Kinematic;

        BoxCollider2D playerCol = playerObj.AddComponent<BoxCollider2D>();
        playerCol.isTrigger = true;

        GameObject firePoint = new GameObject("FirePoint");
        firePoint.transform.SetParent(playerObj.transform);
        firePoint.transform.localPosition = new Vector3(0f, 0.8f, 0f);

        Component playerCtrl = playerObj.AddComponent(playerCtrlType);
        SetField(playerCtrl, "bulletPrefab", bulletPrefab);
        SetField(playerCtrl, "firePoint", firePoint.transform);

        GameObject gmObj = new GameObject("GameManager");
        Component gm = gmObj.AddComponent(gmType);
        SetField(gm, "enemyPrefab", enemyPrefab);

        string scenePath = "Assets/SampleScene.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = "docs",
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("Shooting Prototype build succeeded at ./docs");
        }
        else
        {
            Debug.LogError("Shooting Prototype build failed: " + report.summary.result);
        }
    }

    static Type FindType(string name)
    {
        Type t = Type.GetType(name + ", Assembly-CSharp");
        if (t != null) return t;
        return Type.GetType(name);
    }

    static void SetField(Component target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName);
        if (field != null)
        {
            field.SetValue(target, value);
        }
    }

    static GameObject CreateBulletPrefab(Sprite sprite, Type bulletType)
    {
        GameObject go = new GameObject("Bullet");
        go.transform.localScale = new Vector3(0.18f, 0.45f, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(1f, 0.9f, 0.2f);

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;

        go.AddComponent(bulletType);

        string path = "Assets/Prefabs/Bullet.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject CreateEnemyPrefab(Sprite sprite, Type enemyType)
    {
        GameObject go = new GameObject("Enemy");
        go.tag = "Enemy";
        go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(1f, 0.3f, 0.35f);

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;

        go.AddComponent(enemyType);

        string path = "Assets/Prefabs/Enemy.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    static void EnsureTag(string tag)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                return;
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }

    static void WriteScripts()
    {
        File.WriteAllText("Assets/Scripts/PlayerController.cs", @"using UnityEngine;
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
}");

        File.WriteAllText("Assets/Scripts/Bullet.cs", @"using UnityEngine;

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
        if (other.CompareTag(""Enemy""))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(10);
            }
            Destroy(other.gameObject);
            Destroy(gameObject);
        }
    }
}");

        File.WriteAllText("Assets/Scripts/Enemy.cs", @"using UnityEngine;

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
        if (other.CompareTag(""Player""))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameOver();
            }
            Destroy(gameObject);
        }
    }
}");

        File.WriteAllText("Assets/Scripts/GameManager.cs", @"using UnityEngine;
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
        GUI.Label(new Rect(20, 20, 250, 40), ""Score: "" + Score);

        if (IsGameOver)
        {
            if (GUI.Button(new Rect(Screen.width / 2f - 80, Screen.height / 2f - 25, 160, 50), ""Restart""))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}");
    }
}
