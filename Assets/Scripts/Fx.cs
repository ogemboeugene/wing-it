using UnityEngine;

// Sprite-burst particles - confetti on score, debris on death. No assets, just
// tinted generated sprites with velocity + fade. Lives in unscaled time so
// bursts still play through hit-stop.
public static class Fx
{
    public static void Burst(Vector3 pos, Color color, int count = 14, float speed = 4.5f, bool soft = true)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Puff");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = soft ? Sprites.SoftCircle : Sprites.Pixel;
            sr.color = color;
            sr.sharedMaterial = Sprites.DefaultMaterial;
            sr.sortingOrder = 5;

            float a = Random.Range(0f, Mathf.PI * 2f);
            float v = speed * Random.Range(0.35f, 1f);
            var p = go.AddComponent<Puff>();
            p.Velocity = new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v * 0.9f + speed * 0.25f);
            p.Life = Random.Range(0.45f, 0.8f);
            p.Scale = Random.Range(0.14f, 0.3f);
        }
    }
}

public class Puff : MonoBehaviour
{
    public Vector2 Velocity;
    public float Life = 0.6f;
    public float Scale = 0.2f;

    float _t;
    SpriteRenderer _sr;
    Color _c;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _c = _sr.color;
        transform.localScale = Vector3.one * Scale;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        _t += dt;
        Velocity += Vector2.down * (9f * dt);
        transform.position += (Vector3)(Velocity * dt);
        float e = Mathf.Clamp01(_t / Life);
        _sr.color = new Color(_c.r, _c.g, _c.b, _c.a * (1f - e));
        transform.localScale = Vector3.one * (Scale * (1f - e * 0.6f));
        if (_t >= Life) Destroy(gameObject);
    }
}
