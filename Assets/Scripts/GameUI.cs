using UnityEngine;
using UnityEngine.UI;

// uGUI shell — built entirely in code. Title (ready), HUD (playing),
// game-over panel (lost), pause overlay, fullscreen flash + fade overlays.
public class GameUI : MonoBehaviour
{
    Canvas _canvas;
    Text _score, _title, _prompt, _hint, _overTitle, _overScore, _overBest, _overHint, _newBest, _medal;
    Image _medalDot;
    RectTransform _overPanel;
    Image _flash, _fade;
    CanvasGroup _hud, _titleGroup, _pause;
    Text _muted;

    static Font _font;
    static Font Font
    {
        get
        {
            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            }
            return _font;
        }
    }

    public static GameUI Create()
    {
        var go = new GameObject("GameUI");
        var ui = go.AddComponent<GameUI>();
        ui.Build();
        return ui;
    }

    void Build()
    {
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // HUD: big score top-center
        _hud = NewGroup("HUD");
        _score = NewText("Score", "0", 84, _hud.transform, Anchor(0.5f, 1f, 0f, -80f), Palette.White, FontStyle.Bold);
        AddShadow(_score, new Vector2(3f, -3f));

        // mute indicator (bottom-right of HUD)
        _muted = NewText("Muted", "MUTED", 26, _hud.transform, Anchor(1f, 0f, -40f, 30f), Palette.BirdAccent, FontStyle.Bold);
        _muted.alignment = TextAnchor.LowerRight;
        _muted.gameObject.SetActive(false);

        // Title group (ready state)
        _titleGroup = NewGroup("Title");
        _title = NewText("Title", "WING IT", 120, _titleGroup.transform, Anchor(0.5f, 0.72f, 0f, 0f), Palette.Bird, FontStyle.Bold);
        AddShadow(_title, new Vector2(4f, -4f));
        _prompt = NewText("Prompt", "SPACE  /  CLICK  TO  FLAP", 36, _titleGroup.transform, Anchor(0.5f, 0.28f, 0f, 0f), Palette.White, FontStyle.Normal);
        _hint = NewText("Hint", "P  PAUSE      M  MUTE", 24, _titleGroup.transform, Anchor(0.5f, 0.20f, 0f, 0f),
                        new Color(1f, 1f, 1f, 0.65f), FontStyle.Normal);

        // Game-over panel
        var panelGo = NewImage("OverPanel", Palette.Panel, _canvas.transform, Anchor(0.5f, 0.5f, 0f, 0f), new Vector2(560f, 460f));
        _overPanel = panelGo.rectTransform;
        var vg = NewGroup("OverContent", _overPanel);
        Stretch((RectTransform)vg.transform);
        _overTitle = NewText("OverTitle", "GAME OVER", 64, vg.transform, Anchor(0.5f, 1f, 0f, -70f), Palette.BirdAccent, FontStyle.Bold);
        _overScore = NewText("OverScore", "0", 100, vg.transform, Anchor(0.5f, 0.60f, 0f, 0f), Palette.White, FontStyle.Bold);

        // medal: colored dot + tier name, just under the score
        _medalDot = NewImage("MedalDot", Palette.Bird, vg.transform, Anchor(0.5f, 0.47f, -70f, 0f), new Vector2(44f, 44f));
        _medalDot.sprite = Sprites.SoftCircle;
        _medal = NewText("Medal", "GOLD", 34, vg.transform, Anchor(0.5f, 0.47f, 20f, 0f), Palette.Bird, FontStyle.Bold);

        _overBest = NewText("OverBest", "BEST 0", 32, vg.transform, Anchor(0.5f, 0.32f, 0f, 0f), Palette.Bird, FontStyle.Normal);
        _newBest = NewText("NewBest", "★  NEW  BEST  ★", 30, vg.transform, Anchor(0.5f, 0.22f, 0f, 0f), Palette.Bird, FontStyle.Bold);
        _overHint = NewText("OverHint", "SPACE  /  CLICK  —  AGAIN", 30, vg.transform, Anchor(0.5f, 0f, 0f, 50f), Palette.White, FontStyle.Normal);
        _overPanel.gameObject.SetActive(false);

        // Pause overlay — dim + PAUSED text
        _pause = NewGroup("Pause");
        var dim = NewImage("PauseDim", new Color(0.06f, 0.09f, 0.13f, 0.55f), _pause.transform, Anchor(0.5f, 0.5f, 0f, 0f), new Vector2(1f, 1f));
        Stretch(dim.rectTransform);
        NewText("PauseText", "PAUSED", 96, _pause.transform, Anchor(0.5f, 0.55f, 0f, 0f), Palette.White, FontStyle.Bold);
        NewText("PauseHint", "P  /  ESC  —  RESUME", 30, _pause.transform, Anchor(0.5f, 0.40f, 0f, 0f), new Color(1f, 1f, 1f, 0.7f), FontStyle.Normal);
        _pause.alpha = 0f;
        _pause.blocksRaycasts = false;
        _pause.interactable = false;

        // overlays
        var flashGo = NewImage("Flash", Palette.White, _canvas.transform, Anchor(0.5f, 0.5f, 0f, 0f), new Vector2(1f, 1f));
        Stretch(flashGo.rectTransform);
        _flash = flashGo;
        _flash.color = new Color(1f, 1f, 1f, 0f);

        var fadeGo = NewImage("Fade", Palette.Dark, _canvas.transform, Anchor(0.5f, 0.5f, 0f, 0f), new Vector2(1f, 1f));
        Stretch(fadeGo.rectTransform);
        _fade = fadeGo;
        _fade.color = new Color(Palette.Dark.r, Palette.Dark.g, Palette.Dark.b, 1f);
    }

    static Vector4 Anchor(float ax, float ay, float ox, float oy) => new Vector4(ax, ay, ox, oy);

    CanvasGroup NewGroup(string name, Transform parent = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent ?? _canvas.transform, false);
        Stretch((RectTransform)go.transform);
        return go.GetComponent<CanvasGroup>();
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    Text NewText(string name, string content, int size, Transform parent, Vector4 anchor, Color c, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(anchor.x, anchor.y);
        rt.anchoredPosition = new Vector2(anchor.z, anchor.w);
        rt.sizeDelta = new Vector2(1200f, size * 1.4f);
        var t = go.AddComponent<Text>();
        t.text = content;
        t.font = Font;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = c;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    void AddShadow(Text t, Vector2 off)
    {
        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(Palette.Dark.r, Palette.Dark.g, Palette.Dark.b, 0.5f);
        sh.effectDistance = off;
    }

    Image NewImage(string name, Color c, Transform parent, Vector4 anchor, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(anchor.x, anchor.y);
        rt.anchoredPosition = new Vector2(anchor.z, anchor.w);
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = c;
        return img;
    }

    // ---- public surface the Game drives ----

    public void ShowTitle(bool show)
    {
        _titleGroup.alpha = show ? 1f : 0f;
        _hud.alpha = show ? 0f : 1f;
        _overPanel.gameObject.SetActive(false);
        ShowPause(false);
        _prompt.text = "SPACE  /  CLICK  TO  FLAP";
    }

    public void SetScore(int s)
    {
        _score.text = s.ToString();
        StopCoroutine(nameof(ScorePop));
        StartCoroutine(nameof(ScorePop));
    }

    System.Collections.IEnumerator ScorePop()
    {
        var rt = (RectTransform)_score.transform;
        yield return Ease.Tween(0.15f, e => rt.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, e), Ease.OutBack);
    }

    public void FlashScreen(float a = 0.6f)
    {
        StopCoroutine(nameof(FlashCo));
        StartCoroutine(nameof(FlashCo), a);
    }

    System.Collections.IEnumerator FlashCo(float a)
    {
        _flash.color = new Color(1f, 1f, 1f, a);
        yield return Ease.Tween(0.35f, e => _flash.color = new Color(1f, 1f, 1f, a * (1f - e)));
    }

    // Medal tiers — classic flappy thresholds.
    public static string MedalFor(int score, out Color c)
    {
        if (score >= 40) { c = Hex("7BE0E0"); return "PLATINUM"; }
        if (score >= 30) { c = Hex("FFC93C"); return "GOLD"; }
        if (score >= 20) { c = Hex("C7CED4"); return "SILVER"; }
        if (score >= 10) { c = Hex("C68642"); return "BRONZE"; }
        c = Color.clear;
        return null;
    }

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out var c);
        return c;
    }

    public void ShowGameOver(int score, int best, bool newBest)
    {
        _overScore.text = score.ToString();
        _overBest.text = "BEST  " + best;
        _newBest.gameObject.SetActive(newBest);

        var medal = MedalFor(score, out var mc);
        bool hasMedal = medal != null;
        _medalDot.gameObject.SetActive(hasMedal);
        _medal.gameObject.SetActive(hasMedal);
        if (hasMedal)
        {
            _medalDot.color = mc;
            _medal.text = medal;
            _medal.color = mc;
        }

        _overPanel.gameObject.SetActive(true);
        _overPanel.localScale = Vector3.zero;
        StartCoroutine(Ease.Tween(0.35f, e => _overPanel.localScale = Vector3.one * e, Ease.OutBack));
        PulseHint();
        if (newBest) StartCoroutine(nameof(NewBestPulse));
    }

    System.Collections.IEnumerator NewBestPulse()
    {
        var rt = (RectTransform)_newBest.transform;
        while (_newBest.gameObject.activeInHierarchy)
        {
            yield return Ease.Tween(0.5f, e => rt.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, e));
            yield return Ease.Tween(0.5f, e => rt.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, e));
        }
        rt.localScale = Vector3.one;
    }

    public void ShowPause(bool show)
    {
        _pause.alpha = show ? 1f : 0f;
    }

    public void SetMuted(bool muted)
    {
        _muted.gameObject.SetActive(muted);
    }

    void PulseHint()
    {
        StopCoroutine(nameof(PulseCo));
        StartCoroutine(nameof(PulseCo));
    }

    System.Collections.IEnumerator PulseCo()
    {
        while (true)
        {
            yield return Ease.Tween(0.8f, e => _overHint.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, e)));
            yield return Ease.Tween(0.8f, e => _overHint.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.35f, e)));
        }
    }

    public void SetPromptPulse(float a)
    {
        if (_prompt != null) _prompt.color = new Color(1f, 1f, 1f, a);
    }

    // fullscreen fade overlay driven from Game (unscaled)
    public void SetFade(float a)
    {
        _fade.color = new Color(Palette.Dark.r, Palette.Dark.g, Palette.Dark.b, a);
    }
}
