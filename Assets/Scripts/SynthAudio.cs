using UnityEngine;

// Synthesized placeholder audio - no assets. Static gain layer stands in for
// an AudioMixer (headless floor): MusicVol/SFXVol bind the settings sliders.
public static class Sfx
{
    public static float MusicVol = 0.8f;
    public static float SFXVol = 0.9f;

    static AudioClip _flap, _score, _die, _sting, _click, _bed;
    static AudioSource _sfx, _ambient;

    public static void Init(GameObject host)
    {
        _sfx = host.AddComponent<AudioSource>();
        _sfx.playOnAwake = false;
        _sfx.spatialBlend = 0f;

        _ambient = host.AddComponent<AudioSource>();
        _ambient.playOnAwake = false;
        _ambient.spatialBlend = 0f;
        _ambient.loop = true;
        _ambient.clip = Bed();
        _ambient.volume = 0.22f * MusicVol;
        _ambient.Play();
    }

    public static void Flap() => Play(FlapClip(), 0.6f, 1f + Random.Range(-0.06f, 0.06f));
    public static void Score() => Play(ScoreClip(), 0.8f);
    public static void Die() => Play(DieClip(), 0.9f);
    public static void Sting() => Play(StingClip(), 0.8f);
    public static void Click() => Play(ClickClip(), 0.7f);

    static void Play(AudioClip c, float vol, float pitch = 1f)
    {
        if (_sfx == null || c == null) return;
        _sfx.pitch = pitch;
        _sfx.PlayOneShot(c, vol * SFXVol);
    }

    static AudioClip FlapClip() =>
        _flap ??= Tone(700f, 960f, 0.08f, wave: Wave.Sine);

    static AudioClip ScoreClip() =>
        _score ??= Tone(880f, 1320f, 0.09f, wave: Wave.Sine);

    static AudioClip DieClip() =>
        _die ??= Tone(220f, 55f, 0.22f, wave: Wave.Square);

    static AudioClip StingClip()
    {
        if (_sting != null) return _sting;
        // three ascending notes of a major triad, slight overlap
        float[] f = { 523.25f, 659.25f, 783.99f };
        const int sr = 44100, noteLen = (int)(sr * 0.13), total = (int)(sr * 0.42);
        var d = new float[total];
        for (int n = 0; n < 3; n++)
        {
            int off = n * (int)(sr * 0.12);
            for (int i = 0; i < noteLen && off + i < total; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Min(t / 0.01f, 1f) * Mathf.Pow(1f - i / (float)noteLen, 1.6f);
                d[off + i] += Mathf.Sin(2f * Mathf.PI * f[n] * t) * env * 0.5f;
            }
        }
        return _sting = ClipFrom(d, "sting");
    }

    static AudioClip ClickClip()
    {
        if (_click != null) return _click;
        const int sr = 44100, len = (int)(sr * 0.02);
        var d = new float[len];
        var r = new System.Random();
        float prev = 0f;
        for (int i = 0; i < len; i++)
        {
            float w = (float)(r.NextDouble() * 2 - 1);
            d[i] = (prev + w) * 0.5f * (1f - i / (float)len);
            prev = w;
        }
        return _click = ClipFrom(d, "click");
    }

    static AudioClip Bed()
    {
        if (_bed != null) return _bed;
        const int sr = 22050, len = sr * 6;
        var d = new float[len];
        var r = new System.Random();
        float brown = 0f;
        for (int i = 0; i < len; i++)
        {
            brown += ((float)(r.NextDouble() * 2 - 1)) * 0.02f;
            brown = Mathf.Clamp(brown, -0.5f, 0.5f) * 0.998f;
            d[i] = brown * 3f;
        }
        // 5ms edge fades so the loop doesn't click
        int fade = (int)(sr * 0.005);
        for (int i = 0; i < fade; i++) { d[i] *= i / (float)fade; d[len - 1 - i] *= i / (float)fade; }
        return _bed = ClipFrom(d, "bed", sr);
    }

    enum Wave { Sine, Square }

    static AudioClip Tone(float f0, float f1, float dur, Wave wave)
    {
        const int sr = 44100;
        int len = (int)(sr * dur);
        var d = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float f = Mathf.Lerp(f0, f1, i / (float)len);
            float ph = 2f * Mathf.PI * f * t;
            float s = wave == Wave.Sine ? Mathf.Sin(ph) : Mathf.Sign(Mathf.Sin(ph)) * 0.6f;
            float env = Mathf.Min(t / 0.005f, 1f) * Mathf.Pow(1f - i / (float)len, 1.4f);
            d[i] = s * env;
        }
        return ClipFrom(d, $"tone{f0}-{f1}");
    }

    static AudioClip ClipFrom(float[] data, string name, int sr = 44100)
    {
        var c = AudioClip.Create(name, data.Length, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }
}
