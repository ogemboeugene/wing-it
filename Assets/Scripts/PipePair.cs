using UnityEngine;

// One pipe pair: top pipe hangs down, bottom pipe rises up, trigger zone in
// the gap scores when the bird passes through. At high scores pairs bob
// vertically; GapY always reports the live gap center.
public class PipePair : MonoBehaviour
{
    public float Speed = 3.2f;
    public bool Scored;
    public float BobAmp;           // 0 = static pipe
    public float BobSpeed = 1.4f;

    float _localGapY;
    float _bobT;
    SpriteRenderer _bodyTop, _capTop, _bodyBot, _capBot;

    public float GapY => _localGapY + transform.position.y;

    const float KillX = -14f;

    void Update()
    {
        transform.position += Vector3.left * (Speed * Time.deltaTime);
        if (BobAmp > 0f)
        {
            _bobT += Time.deltaTime * BobSpeed;
            var p = transform.position;
            p.y = Mathf.Sin(_bobT) * BobAmp;
            transform.position = p;
        }
        if (transform.position.x < KillX) Destroy(gameObject);
    }

    // Theme tint (palette milestone crossfades) - recolors existing pipes live.
    public void ApplyTheme(Color pipe, Color cap)
    {
        if (_bodyTop != null) _bodyTop.color = pipe;
        if (_capTop != null) _capTop.color = cap;
        if (_bodyBot != null) _bodyBot.color = pipe;
        if (_capBot != null) _capBot.color = cap;
    }

    public static PipePair Spawn(float x, float gapCenterY, float gapSize, float speed, float bobAmp = 0f)
    {
        const float worldHalfH = 5.5f;   // covers beyond the camera top
        const float pipeW = 1.15f;
        const float capW = pipeW + 0.18f;
        const float capH = 0.55f;

        var root = new GameObject("PipePair");
        root.transform.position = new Vector3(x, 0f, 0f);
        var pair = root.AddComponent<PipePair>();
        pair.Speed = speed;
        pair._localGapY = gapCenterY;
        pair.BobAmp = bobAmp;
        pair._bobT = Random.Range(0f, Mathf.PI * 2f);

        float gapTop = gapCenterY + gapSize / 2f;
        float gapBottom = gapCenterY - gapSize / 2f;

        var th = Game.Instance != null ? Game.Instance.Theme : Palette.Day;
        BuildPipe(pair, root.transform, new Vector3(0f, (gapTop + worldHalfH) / 2f, 0f),
                  new Vector3(pipeW, worldHalfH - gapTop, 1f), capW, capH, gapTop, th, true);
        BuildPipe(pair, root.transform, new Vector3(0f, (gapBottom - worldHalfH) / 2f, 0f),
                  new Vector3(pipeW, worldHalfH + gapBottom, 1f), capW, capH, gapBottom, th, false);

        // score trigger in the gap, behind the pipe faces
        var zone = new GameObject("PassZone");
        zone.transform.SetParent(root.transform, false);
        zone.transform.localPosition = new Vector3(pipeW * 0.6f, gapCenterY, 0f);
        var zc = zone.AddComponent<BoxCollider2D>();
        zc.isTrigger = true;
        zc.size = new Vector2(0.5f, gapSize);
        zone.AddComponent<PassZone>().Pair = pair;

        return pair;
    }

    static void BuildPipe(PipePair pair, Transform parent, Vector3 bodyCenter, Vector3 bodySize,
                          float capW, float capH, float edgeY, Palette.Theme th, bool top)
    {
        var body = NewSprite("PipeBody", th.Pipe, bodyCenter, bodySize, parent);
        body.AddComponent<BoxCollider2D>();
        var cap = NewSprite("PipeCap", th.PipeCap, new Vector3(0f, edgeY, 0f),
                            new Vector3(capW, capH, 1f), parent);
        cap.AddComponent<BoxCollider2D>();
        if (top) { pair._bodyTop = body.GetComponent<SpriteRenderer>(); pair._capTop = cap.GetComponent<SpriteRenderer>(); }
        else     { pair._bodyBot = body.GetComponent<SpriteRenderer>(); pair._capBot = cap.GetComponent<SpriteRenderer>(); }
    }

    static GameObject NewSprite(string name, Color c, Vector3 pos, Vector3 size, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprites.Pixel;
        sr.color = c;
        sr.sharedMaterial = Sprites.DefaultMaterial;
        sr.sortingOrder = -1;
        return go;
    }
}

public class PassZone : MonoBehaviour
{
    public PipePair Pair;
    void OnTriggerEnter2D(Collider2D other)
    {
        if (Pair != null && !Pair.Scored && other.GetComponent<Bird>() != null)
        {
            Pair.Scored = true;
            Game.Instance.OnPass();
        }
    }
}
