using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum RunState { Ready, Running, Lost }

// One owner of run state — everything (UI, audio, feel) hangs off it.
public class Game : MonoBehaviour
{
    static Game _instance;
    public static Game Instance => _instance != null ? _instance : (_instance = FindFirstObjectByType<Game>());

    public RunState State { get; private set; } = RunState.Ready;
    public int Score { get; private set; }
    public int Best { get; private set; }

    // tunables — exposed for live eval tuning
    public float PipeSpeed = 3.2f;
    public float GapSize = 2.6f;
    public float SpawnInterval = 1.7f;
    public float GravityScale = 2.8f;

    const float BirdX = -2.2f;
    const float BirdStartY = 0.5f;

    Bird _bird;
    GameUI _ui;
    Camera _cam;
    Vector3 _camBase;
    Coroutine _spawnCo, _overCo;
    float _shake, _bobT, _promptT, _lostAt;

    void Awake()
    {
        _instance = this;
        Time.timeScale = 1f;
        Best = PlayerPrefs.GetInt("wingit.best", 0);
        Build();
    }

    // ---------------- world construction ----------------

    void Build()
    {
        _cam = Camera.main;
        _cam.orthographic = true;
        _cam.orthographicSize = 5f;
        _cam.transform.position = new Vector3(0f, 0f, -10f);
        _cam.backgroundColor = Palette.SkyTop;
        _cam.clearFlags = CameraClearFlags.SolidColor;
        _camBase = _cam.transform.position;

        // sky gradient backdrop
        var sky = new GameObject("Sky");
        var ssr = sky.AddComponent<SpriteRenderer>();
        ssr.sprite = Sprites.Gradient(Palette.SkyTop, Palette.SkyBottom);
        ssr.sharedMaterial = Sprites.DefaultMaterial;
        ssr.sortingOrder = -20;
        sky.transform.position = Vector3.zero;
        float w = _cam.orthographicSize * 2f * _cam.aspect;
        sky.transform.localScale = new Vector3(w + 2f, _cam.orthographicSize * 2f, 1f);

        // drifting clouds — the 2D parallax layer
        var rng = new System.Random();
        for (int i = 0; i < 6; i++)
        {
            var c = new GameObject("Cloud" + i);
            var sr = c.AddComponent<SpriteRenderer>();
            sr.sprite = Sprites.SoftCircle;
            sr.color = Palette.Cloud;
            sr.sharedMaterial = Sprites.DefaultMaterial;
            sr.sortingOrder = -15 - i % 3;
            c.transform.position = new Vector3(
                Mathf.Lerp(-10f, 14f, (float)rng.NextDouble()),
                Mathf.Lerp(-1f, 4.2f, (float)rng.NextDouble()), 0f);
            float s = Mathf.Lerp(1.6f, 4f, (float)rng.NextDouble());
            c.transform.localScale = new Vector3(s * 1.6f, s * 0.62f, 1f);
            var drift = c.AddComponent<CloudDrift>();
            drift.Speed = Mathf.Lerp(0.25f, 0.7f, (float)rng.NextDouble());
        }

        // ground: grass band + soil + kill collider; ceiling collider
        Rect(-5f, 0.9f, Palette.Grass, "Grass", 1, addCollider: true, extraW: 4f);
        Rect(-6.6f, 2.4f, Palette.Soil, "Soil", 0, addCollider: false, extraW: 4f);
        ColliderOnly("Ceiling", 5.6f, 1f);

        _bird = Bird.Create(BirdX, BirdStartY);
        _ui = GameUI.Create();
        Sfx.Init(gameObject);

        _ui.ShowTitle(true);
        _ui.SetFade(1f);
        StartCoroutine(Ease.Tween(0.5f, e => _ui.SetFade(1f - e)));
    }

    void Rect(float centerY, float height, Color c, string name, int order, bool addCollider, float extraW)
    {
        var go = new GameObject(name);
        go.transform.position = new Vector3(0f, centerY, 0f);
        float w = _cam.orthographicSize * 2f * _cam.aspect + extraW;
        go.transform.localScale = new Vector3(w, height, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprites.Pixel;
        sr.color = c;
        sr.sharedMaterial = Sprites.DefaultMaterial;
        sr.sortingOrder = order;
        if (addCollider) go.AddComponent<BoxCollider2D>();
    }

    void ColliderOnly(string name, float centerY, float height)
    {
        var go = new GameObject(name);
        go.transform.position = new Vector3(0f, centerY, 0f);
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(40f, height);
    }

    // ---------------- run state ----------------

    public void StartRun()
    {
        State = RunState.Running;
        _ui.ShowTitle(false);
        _bird.GetComponent<Rigidbody2D>().gravityScale = GravityScale;
        _spawnCo = StartCoroutine(SpawnLoop());
    }

    public void OnPass()
    {
        if (State != RunState.Running) return;
        Score++;
        _ui.SetScore(Score);
        if (Score % 10 == 0)
        {
            Sfx.Sting();
            _ui.FlashScreen(0.18f);
        }
        else Sfx.Score();
    }

    public void OnBirdDied()
    {
        if (State != RunState.Running) return;
        State = RunState.Lost;
        _lostAt = Time.unscaledTime;
        if (_spawnCo != null) StopCoroutine(_spawnCo);
        _bird.SetDead();
        Sfx.Die();
        _shake = 0.5f;
        _ui.FlashScreen(0.55f);

        if (Score > Best)
        {
            Best = Score;
            PlayerPrefs.SetInt("wingit.best", Best);
            PlayerPrefs.Save();
        }
        StartCoroutine(HitStop());
        _overCo = StartCoroutine(ShowOverDelayed());
    }

    IEnumerator HitStop()
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(0.07f);
        Time.timeScale = 1f;
    }

    IEnumerator ShowOverDelayed()
    {
        yield return new WaitForSecondsRealtime(0.75f);
        _ui.ShowGameOver(Score, Best);
    }

    public void Restart()
    {
        StartCoroutine(RestartCo());
    }

    IEnumerator RestartCo()
    {
        yield return Ease.Tween(0.3f, e => _ui.SetFade(e));
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(1.0f);
        while (State == RunState.Running)
        {
            float gy = Random.Range(-2.1f, 2.5f);
            float x = _cam.orthographicSize * _cam.aspect + 2.5f;
            float speed = PipeSpeed + Mathf.Min(Score * 0.04f, 1.6f);
            PipePair.Spawn(x, gy, GapSize, speed);
            yield return new WaitForSeconds(SpawnInterval);
        }
    }

    // ---------------- input + per-frame ----------------

    bool PressedFlap()
    {
        var kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame))
            return true;
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) return true;
        var t = Touchscreen.current;
        if (t != null && t.primaryTouch.press.wasPressedThisFrame) return true;
        return false;
    }

    bool PressedRestart()
    {
        var kb = Keyboard.current;
        return kb != null && (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
    }

    void Update()
    {
        // ready-state life: bobbing bird + pulsing prompt
        if (State == RunState.Ready)
        {
            _bobT += Time.deltaTime;
            var p = _bird.transform.position;
            p.y = BirdStartY + Mathf.Sin(_bobT * 2.2f) * 0.22f;
            _bird.transform.position = p;

            _promptT += Time.deltaTime;
            _ui.SetPromptPulse(0.5f + 0.5f * Mathf.Sin(_promptT * 3.2f));
        }

        if (State == RunState.Ready && PressedFlap())
        {
            StartRun();
            _bird.Flap();
        }
        else if (State == RunState.Running && PressedFlap())
        {
            _bird.Flap();
        }
        else if (State == RunState.Lost && Time.unscaledTime - _lostAt > 0.9f && (PressedFlap() || PressedRestart()))
        {
            Restart();
        }
    }

    void LateUpdate()
    {
        if (_shake > 0f && _cam != null)
        {
            _cam.transform.position = _camBase + (Vector3)(Random.insideUnitCircle * _shake * 0.35f);
            _shake = Mathf.Max(0f, _shake - Time.unscaledDeltaTime * 2.4f);
            if (_shake <= 0f) _cam.transform.position = _camBase;
        }
    }
}

public class CloudDrift : MonoBehaviour
{
    public float Speed = 0.4f;
    void Update()
    {
        transform.position += Vector3.left * (Speed * Time.deltaTime);
        if (transform.position.x < -14f) transform.position += new Vector3(28f, 0f, 0f);
    }
}
