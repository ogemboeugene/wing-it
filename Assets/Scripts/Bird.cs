using UnityEngine;

// The bird: two-tone circle body + eye + beak + wing, assembled from
// generated sprites. Flap = impulse + wing pop; tilts with velocity.
public class Bird : MonoBehaviour
{
    public float FlapImpulse = 6.4f;

    Rigidbody2D _rb;
    Transform _wing;
    float _tilt;
    bool _dead;

    public static Bird Create(float x, float y)
    {
        var root = new GameObject("Bird");
        root.transform.position = new Vector3(x, y, 0f);
        var bird = root.AddComponent<Bird>();

        // body
        var body = NewPart("Body", Sprites.Circle, Palette.Bird, Vector3.zero, 0.62f, root.transform, 2);
        // belly (two-tone)
        NewPart("Belly", Sprites.Circle, Palette.White, new Vector3(0.08f, -0.14f, 0f), 0.36f, root.transform, 3);
        // eye
        NewPart("Eye", Sprites.Circle, Palette.White, new Vector3(0.16f, 0.10f, 0f), 0.20f, root.transform, 3);
        NewPart("Pupil", Sprites.Circle, Palette.Dark, new Vector3(0.20f, 0.10f, 0f), 0.09f, root.transform, 4);
        // beak
        NewPart("Beak", Sprites.Pixel, Palette.BirdAccent, new Vector3(0.34f, 0.02f, 0f), 1f, root.transform, 3)
            .transform.localScale = new Vector3(0.20f, 0.12f, 1f);
        // wing — pops on flap
        var wing = NewPart("Wing", Sprites.Circle, Palette.BirdAccent, new Vector3(-0.06f, -0.02f, 0f), 0.34f, root.transform, 3);
        bird._wing = wing.transform;
        wing.transform.localScale = new Vector3(0.34f, 0.24f, 1f);

        bird._rb = root.AddComponent<Rigidbody2D>();
        bird._rb.gravityScale = 0f;              // Game turns it on at run start
        bird._rb.freezeRotation = true;
        bird._rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        bird._rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var col = root.AddComponent<CircleCollider2D>();
        col.radius = 0.30f;

        return bird;
    }

    static GameObject NewPart(string name, Sprite s, Color c, Vector3 pos, float scale, Transform parent, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.color = c;
        sr.sharedMaterial = Sprites.DefaultMaterial;
        sr.sortingOrder = order;
        return go;
    }

    public void Flap()
    {
        _rb.linearVelocity = new Vector2(0f, FlapImpulse);
        Sfx.Flap();
        StopCoroutine(nameof(WingPop));
        StartCoroutine(nameof(WingPop));
    }

    System.Collections.IEnumerator WingPop()
    {
        yield return Ease.Tween(0.13f, e =>
        {
            float s = Mathf.Lerp(1.35f, 1f, e);
            if (_wing != null) _wing.localScale = new Vector3(0.34f * s, 0.24f * (2f - s) / 1f * s, 1f);
        });
    }

    void Update()
    {
        if (_dead)
        {
            // dead birds tumble — but if they somehow slip below the grass line
            // (high-speed tunneling), pin them there so they never vanish.
            if (transform.position.y < -4.4f && _rb.bodyType != RigidbodyType2D.Static)
            {
                var p = transform.position;
                p.y = Mathf.Max(p.y, -4.25f);   // bottom edge rests on the grass line
                transform.position = p;
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
                _rb.bodyType = RigidbodyType2D.Static;
            }
            return;
        }
        // tilt: nose up when rising, dive when falling — capped both ways
        float target = Mathf.Clamp(_rb.linearVelocity.y * 6f, -32f, 26f);
        _tilt = Mathf.Lerp(_tilt, target, Time.deltaTime * 9f);
        transform.rotation = Quaternion.Euler(0f, 0f, _tilt);
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (_dead) return;
        _dead = true;
        Game.Instance.OnBirdDied();
    }

    // Death tumble: physics owns the fall, we just unlock spin.
    public void SetDead()
    {
        _dead = true;
        _rb.freezeRotation = false;
        _rb.angularVelocity = 240f;
    }
}
