using System.Collections;
using UnityEngine;

// Minimal easing/tween helper. Tweens run on UNSCALED time by default so UI
// and shell motion survive Time.timeScale = 0 (pause, hit-stop).
public static class Ease
{
    public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

    public static float OutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    public static float InCubic(float t) => t * t * t;

    public static IEnumerator Tween(float duration, System.Action<float> apply, System.Func<float, float> ease = null, bool unscaled = true)
    {
        ease ??= OutCubic;
        for (float t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / duration)
        {
            apply(ease(Mathf.Clamp01(t)));
            yield return null;
        }
        apply(1f);
    }
}
