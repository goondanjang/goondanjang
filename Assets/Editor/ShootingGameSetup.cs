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
        Directory.CreateDirectory("docs/game");

        WriteScripts();
        File.WriteAllText("docs/index.html", "<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n  <meta charset=\"utf-8\">\n  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0, user-scalable=no\">\n  <title>Shooting Prototype</title>\n  <style>\n    html, body { margin: 0; padding: 0; width: 100%; height: 100%; background: #141824; overflow: hidden; }\n    #unity-canvas { width: 100%; height: 100%; display: block; touch-action: none; }\n  </style>\n</head>\n<body>\n  <canvas id=\"unity-canvas\" tabindex=\"-1\"></canvas>\n  <script src=\"game/Build/game.loader.js\"></script>\n  <script>\n    createUnityInstance(document.querySelector(\"#unity-canvas\"), {\n      dataUrl: \"game/Build/game.data\",\n      frameworkUrl: \"game/Build/game.framework.js\",\n      codeUrl: \"game/Build/game.wasm\",\n      matchWebGLToCanvasSize: true\n    });\n  </script>\n</body>\n</html>");
        AssetDatabase.Refresh();

        Type playerCtrlType = FindType("PlayerController");
        Type bulletType = FindType("Bullet");
        Type enemyType = FindType("Enemy");
        Type gmType = FindType("GameManager");

        if (playerCtrlType == null || bulletType == null || enemyType == null || gmType == null)
        {
            Debug.LogWarning("Scripts were just written. Waiting for compilation; click Tools -> Build Shooting Prototype once more.");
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

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = "docs/game",
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("Shooting Prototype build succeeded at ./docs/game");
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
        File.WriteAllText("Assets/Scripts/PlayerController.cs", "using UnityEngine;\nusing UnityEngine.InputSystem;\n\npublic class PlayerController : MonoBehaviour\n{\n    public float moveSpeed = 10f;\n    public float xLimit = 2.4f;\n    public GameObject bulletPrefab;\n    public Transform firePoint;\n    public float fireInterval = 0.25f;\n\n    private float fireTimer;\n    private bool isDragging;\n    private float prevPointerX;\n    private Camera mainCam;\n\n    void Start()\n    {\n        mainCam = Camera.main;\n    }\n\n    void Update()\n    {\n        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)\n            return;\n\n        HandleMove();\n        HandleAutoFire();\n    }\n\n    void HandleMove()\n    {\n        float deltaX = 0f;\n        bool pointerPressed = false;\n        bool pointerHeld = false;\n        float pointerX = 0f;\n\n        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)\n        {\n            pointerHeld = true;\n            pointerX = Touchscreen.current.primaryTouch.position.ReadValue().x;\n            pointerPressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;\n        }\n        else if (Mouse.current != null)\n        {\n            pointerHeld = Mouse.current.leftButton.isPressed;\n            pointerX = Mouse.current.position.ReadValue().x;\n            pointerPressed = Mouse.current.leftButton.wasPressedThisFrame;\n        }\n\n        if (pointerPressed)\n        {\n            isDragging = true;\n            prevPointerX = pointerX;\n        }\n        else if (!pointerHeld)\n        {\n            isDragging = false;\n        }\n\n        if (isDragging && pointerHeld)\n        {\n            float diffScreenX = pointerX - prevPointerX;\n            prevPointerX = pointerX;\n\n            if (mainCam != null && Screen.width > 0)\n            {\n                float worldWidth = mainCam.orthographicSize * 2f * mainCam.aspect;\n                deltaX = (diffScreenX / Screen.width) * worldWidth;\n            }\n        }\n        else if (Keyboard.current != null)\n        {\n            float keyInput = 0f;\n            if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)\n                keyInput -= 1f;\n            if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed)\n                keyInput += 1f;\n            deltaX = keyInput * moveSpeed * Time.deltaTime;\n        }\n\n        Vector3 pos = transform.position;\n        pos.x = Mathf.Clamp(pos.x + deltaX, -xLimit, xLimit);\n        transform.position = pos;\n    }\n\n    void HandleAutoFire()\n    {\n        fireTimer += Time.deltaTime;\n        if (fireTimer >= fireInterval && bulletPrefab != null && firePoint != null)\n        {\n            fireTimer = 0f;\n            Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);\n        }\n    }\n}");
        File.WriteAllText("Assets/Scripts/Bullet.cs", "using UnityEngine;\n\npublic class Bullet : MonoBehaviour\n{\n    public float speed = 15f;\n    public float topDestroyY = 6f;\n\n    void Update()\n    {\n        transform.Translate(Vector3.up * speed * Time.deltaTime);\n\n        if (transform.position.y > topDestroyY)\n        {\n            Destroy(gameObject);\n        }\n    }\n\n    void OnTriggerEnter2D(Collider2D other)\n    {\n        if (other.CompareTag(\"Enemy\"))\n        {\n            if (GameManager.Instance != null)\n            {\n                GameManager.Instance.AddScore(10);\n            }\n            Destroy(other.gameObject);\n            Destroy(gameObject);\n        }\n    }\n}");
        File.WriteAllText("Assets/Scripts/Enemy.cs", "using UnityEngine;\n\npublic class Enemy : MonoBehaviour\n{\n    public float speed = 4f;\n    public float bottomDestroyY = -6f;\n\n    void Update()\n    {\n        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)\n            return;\n\n        transform.Translate(Vector3.down * speed * Time.deltaTime);\n\n        if (transform.position.y < bottomDestroyY)\n        {\n            Destroy(gameObject);\n        }\n    }\n\n    void OnTriggerEnter2D(Collider2D other)\n    {\n        if (other.CompareTag(\"Player\"))\n        {\n            if (GameManager.Instance != null)\n            {\n                GameManager.Instance.GameOver();\n            }\n            Destroy(gameObject);\n        }\n    }\n}");
        File.WriteAllText("Assets/Scripts/GameManager.cs", "using UnityEngine;\nusing UnityEngine.SceneManagement;\n\npublic class GameManager : MonoBehaviour\n{\n    public static GameManager Instance;\n\n    public GameObject enemyPrefab;\n    public float spawnInterval = 1.0f;\n    public float spawnXRange = 2.2f;\n    public float spawnY = 5.5f;\n\n    public int Score { get; private set; }\n    public bool IsGameOver { get; private set; }\n\n    private float spawnTimer;\n\n    void Awake()\n    {\n        if (Instance == null)\n        {\n            Instance = this;\n        }\n        else\n        {\n            Destroy(gameObject);\n        }\n    }\n\n    void Update()\n    {\n        if (IsGameOver)\n            return;\n\n        spawnTimer += Time.deltaTime;\n        if (spawnTimer >= spawnInterval && enemyPrefab != null)\n        {\n            spawnTimer = 0f;\n            float randomX = Random.Range(-spawnXRange, spawnXRange);\n            Vector3 spawnPos = new Vector3(randomX, spawnY, 0f);\n            Instantiate(enemyPrefab, spawnPos, Quaternion.identity);\n        }\n    }\n\n    public void AddScore(int amount)\n    {\n        Score += amount;\n    }\n\n    public void GameOver()\n    {\n        IsGameOver = true;\n    }\n\n    void OnGUI()\n    {\n        GUI.Label(new Rect(20, 20, 250, 40), \"Score: \" + Score);\n\n        if (IsGameOver)\n        {\n            if (GUI.Button(new Rect(Screen.width / 2f - 80, Screen.height / 2f - 25, 160, 50), \"Restart\"))\n            {\n                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);\n            }\n        }\n    }\n}");
    }
}