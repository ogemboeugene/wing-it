using System.Collections;
using System.Collections.Generic;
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
    public bool Paused { get; private set; }
    public bool Muted { get; private set; }
    public float CurrentSpeed { get; private set; }
    public Palette.Theme Theme { get; private set; } = Palette.Day;

    // tunables — exposed for live eval tuning
    public float PipeSpeed = 3.2f;
    public float GapSize = 2.6f;
    public float SpawnInterval = 1.7f;
    public float GravityScale = 2.8f;

    const float BirdX = -2.2f;
    const float BirdStartY = 0.5f;
    const float ThemeFadeSeconds = 1.4f;

    Bird _bird;
    GameUI _ui;
    Camera _cam;
    Vector3 _camBase;
    Coroutine _spawnCo, _overCo;
    float _shake, _bobT, _promptT, _lostAt;

    // world refs for theme crossfades
    SpriteRenderer _grassSr, _soilSr;
    readonly List<SpriteRenderer> _cloudSrs = new List<SpriteRenderer>();
    int _themeIdx;
    Palette.Theme _themeFrom, _themeTo;
    float _themeLerp = 1f;

    void Awake()
    {
        _instance = this;
        Time.timeScale = 1f;
        Best = PlayerPrefs.GetInt("wingit.best", 0);
        Muted = PlayerPrefs.GetInt("wingit.muted", 0) == 1;
        AudioListener.volume = Muted ? 0f : 1f;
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

        // sky gradient backdrop — texture repaints live during theme fades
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
            _cloudSrs.Add(sr);
        }

        // ground: flat color bands (kill collider on grass) + scrolling strip
        _grassSr = Rect(-5f, 0.9f, Palette.Grass, "Grass", 0, addCollider: true, extraW: 4f);
        _soilSr = Rect(-6.6f, 2.4f, Palette.Soil, "Soil", 0, addCollider: false, extraW: 4f);
        // no ceiling — overshooting the top just costs you altitude, like classic flappy
        GroundScroll.Create(w + 4f, -5.55f);

        _bird = Bird.Create(BirdX, BirdStartY);
        _ui = GameUI.Create();
        Sfx.Init(gameObject);
        _ui.SetMuted(Muted);

        _ui.ShowTitle(true);
        _ui.SetFade(1f);
        StartCoroutine(Ease.Tween(0.5f, e => _ui.SetFade(1f - e)));
    }

    SpriteRenderer Rect(float centerY, float height, Color c, string name, int order, bool addCollider, float extraW)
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
        return sr;
    }

    // ---------------- themes ----------------

    void AdvanceTheme()
    {
        _themeFrom = Theme;
        _themeIdx = (_themeIdx + 1) % Palette.Themes.Length;
        _themeTo = Palette.Themes[_themeIdx];
        _themeLerp = 0f;
    }

    void ApplyTheme(Palette.Theme th)
    {
        Sprites.RepaintGradient(th.SkyTop, th.SkyBottom);
        _cam.backgroundColor = th.SkyTop;
        if (_grassSr != null) _grassSr.color = th.Grass;
        if (_soilSr != null) _soilSr.color = th.Soil;
        foreach (var c in _cloudSrs) if (c != null) c.color = th.Cloud;
        foreach (var p in FindObjectsByType<PipePair>(FindObjectsSortMode.None))
            p.ApplyTheme(th.Pipe, th.PipeCap);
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
            Fx.Burst(_bird.transform.position + Vector3.right * 0.3f, Palette.Bird, 18, 5f);
            AdvanceTheme();
        }
        else
        {
            Sfx.Score();
            Fx.Burst(_bird.transform.position + Vector3.right * 0.3f, Palette.Bird, 8, 3f);
        }
    }

    public void OnBirdDied()
    {
        if (State != RunState.Running) return;
        State = RunState.Lost;
        CurrentSpeed = 0f;
        _lostAt = Time.unscaledTime;
        if (_spawnCo != null) StopCoroutine(_spawnCo);
        _bird.SetDead();
        Sfx.Die();
        _shake = 0.5f;
        _ui.FlashScreen(0.55f);
        Fx.Burst(_bird.transform.position, Palette.BirdAccent, 16, 5.5f, soft: false);
        Fx.Burst(_bird.transform.position, Palette.Bird, 10, 4f);

        bool newBest = Score > 0 && Score > Best;
        if (newBest)
        {
            Best = Score;
            PlayerPrefs.SetInt("wingit.best", Best);
            PlayerPrefs.Save();
        }
        StartCoroutine(HitStop());
        _overCo = StartCoroutine(ShowOverDelayed(newBest));
    }

    IEnumerator HitStop()
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(0.07f);
        if (!Paused) Time.timeScale = 1f;
    }

    IEnumerator ShowOverDelayed(bool newBest)
    {
        yield return new WaitForSecondsRealtime(0.75f);
        _ui.ShowGameOver(Score, Best, newBest);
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

    // Difficulty ramp: gap tightens with score, pipes speed up, and past 15
    // points pairs start bobbing vertically.
    IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(1.0f);
        while (State == RunState.Running)
        {
            float gy = Random.Range(-2.1f, 2.5f);
            float x = _cam.orthographicSize * _cam.aspect + 2.5f;
            float speed = PipeSpeed + Mathf.Min(Score * 0.045f, 1.8f);
            float gap = Mathf.Max(2.15f, GapSize - Score * 0.015f);
            float bob = Score >= 15 ? Mathf.Min(0.5f, (Score - 15) * 0.035f) : 0f;
            CurrentSpeed = speed;
            PipePair.Spawn(x, gy, gap, speed, bob);
            yield return new WaitForSeconds(Mathf.Max(1.45f, SpawnInterval - Score * 0.006f));
        }
    }

    // ---------------- input + per-frame ----------------

    public void TogglePause()
    {
        if (State != RunState.Running) return;
        Paused = !Paused;
        Time.timeScale = Paused ? 0f : 1f;
        _ui.ShowPause(Paused);
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        AudioListener.volume = Muted ? 0f : 1f;
        PlayerPrefs.SetInt("wingit.muted", Muted ? 1 : 0);
        PlayerPrefs.Save();
        _ui.SetMuted(Muted);
    }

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

    bool PressedPause()
    {
        var kb = Keyboard.current;
        return kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame);
    }

    bool PressedMute()
    {
        var kb = Keyboard.current;
        return kb != null && kb.mKey.wasPressedThisFrame;
    }

    void Update()
    {
        // theme crossfade — repaint sky + retint pipes/clouds/ground
        if (_themeLerp < 1f)
        {
            _themeLerp = Mathf.Min(1f, _themeLerp + Time.unscaledDeltaTime / ThemeFadeSeconds);
            Theme = Palette.Theme.Lerp(_themeFrom, _themeTo, _themeLerp);
            ApplyTheme(Theme);
        }

        if (PressedMute()) ToggleMute();
        if (State == RunState.Running && PressedPause()) TogglePause();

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
        else if (State == RunState.Running && !Paused && PressedFlap())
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

// Two full-width strip sprites sliding left at pipe speed; when one clears the
// screen it wraps behind the other — seamless infinite ground scroll.
public class GroundScroll : MonoBehaviour
{
    Transform _a, _b;
    float _w;

    public static void Create(float viewW, float bottomY)
    {
        var root = new GameObject("GroundScroll");
        var gs = root.AddComponent<GroundScroll>();
        gs._w = viewW;
        gs._a = Strip(root.transform, 0f, bottomY, viewW);
        gs._b = Strip(root.transform, viewW, bottomY, viewW);
    }

    static Transform Strip(Transform parent, float x, float y, float viewW)
    {
        var go = new GameObject("Strip");
        go.transform.SetParent(parent, false);
        // tile sprite is 2 units wide natively — stretch to cover the view
        go.transform.localScale = new Vector3(viewW / 2f, 1f, 1f);
        go.transform.position = new Vector3(x, y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprites.GroundTile;
        sr.sharedMaterial = Sprites.DefaultMaterial;
        sr.sortingOrder = 1;
        return go.transform;
    }

    void Update()
    {
        float speed = Game.Instance != null ? Game.Instance.CurrentSpeed : 0f;
        if (speed <= 0f) return;
        float dx = speed * Time.deltaTime;
        Slide(_a, dx);
        Slide(_b, dx);
    }

    void Slide(Transform t, float dx)
    {
        var p = t.position;
        p.x -= dx;
        if (p.x <= -_w) p.x += _w * 2f;
        t.position = p;
    }
}
