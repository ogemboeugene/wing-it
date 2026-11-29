using UnityEngine;
using UnityEngine.UI;

// uGUI shell — built entirely in code. Title (ready), HUD (playing),
// game-over panel (lost), fullscreen flash + fade overlays.
public class GameUI : MonoBehaviour
{
    Canvas _canvas;
    Text _score, _title, _prompt, _overTitle, _overScore, _overBest, _overHint;
    RectTransform _overPanel;
    Image _flash, _fade;
    CanvasGroup _hud, _titleGroup;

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

        // Title group (ready state)
        _titleGroup = NewGroup("Title");
        _title = NewText("Title", "WING IT", 120, _titleGroup.transform, Anchor(0.5f, 0.72f, 0f, 0f), Palette.Bird, FontStyle.Bold);
        AddShadow(_title, new Vector2(4f, -4f));
        _prompt = NewText("Prompt", "SPACE  /  CLICK  TO  FLAP", 36, _titleGroup.transform, Anchor(0.5f, 0.28f, 0f, 0f), Palette.White, FontStyle.Normal);

        // Game-over panel
        var panelGo = NewImage("OverPanel", Palette.Panel, _canvas.transform, Anchor(0.5f, 0.5f, 0f, 0f), new Vector2(560f, 420f));
        _overPanel = panelGo.rectTransform;
        var vg = NewGroup("OverContent", _overPanel);
        Stretch((RectTransform)vg.transform);
        _overTitle = NewText("OverTitle", "GAME OVER", 64, vg.transform, Anchor(0.5f, 1f, 0f, -80f), Palette.BirdAccent, FontStyle.Bold);
        _overScore = NewText("OverScore", "0", 110, vg.transform, Anchor(0.5f, 0.55f, 0f, 0f), Palette.White, FontStyle.Bold);
        _overBest = NewText("OverBest", "BEST 0", 32, vg.transform, Anchor(0.5f, 0.30f, 0f, 0f), Palette.Bird, FontStyle.Normal);
        _overHint = NewText("OverHint", "SPACE  /  CLICK  —  AGAIN", 30, vg.transform, Anchor(0.5f, 0f, 0f, 60f), Palette.White, FontStyle.Normal);
        _overPanel.gameObject.SetActive(false);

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

    public void ShowGameOver(int score, int best)
    {
        _overScore.text = score.ToString();
        _overBest.text = "BEST  " + best;
        _overPanel.gameObject.SetActive(true);
        _overPanel.localScale = Vector3.zero;
        StartCoroutine(Ease.Tween(0.35f, e => _overPanel.localScale = Vector3.one * e, Ease.OutBack));
        PulseHint();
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
