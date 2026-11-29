using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Records N seconds of gameplay as numbered PNG frames in Temp/GifFrames
// (stitched into a GIF afterwards with ffmpeg). Uses captureFramerate so
// motion stays smooth and deterministic regardless of real frame cost.
public static class RecordGif
{
    public static async Task<string> Record(int seconds)
    {
        var dir = Path.Combine(Application.dataPath, "..", "Temp", "GifFrames");
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(dir, "*.png")) File.Delete(f);

        if (Game.Instance.State == RunState.Ready)
            Game.Instance.StartRun();
        var bird = Object.FindFirstObjectByType<Bird>();
        var rb = bird.GetComponent<Rigidbody2D>();
        bird.Flap();

        int frame = 0;
        float end = Time.time + seconds;
        int captureEvery = Mathf.Max(1, Mathf.RoundToInt(Application.targetFrameRate > 0 ? Application.targetFrameRate / 15f : 60f / 15f));
        Time.captureFramerate = 15;   // deterministic 15 fps pacing for CaptureScreenshot

        while (Time.time < end && Game.Instance.State == RunState.Running)
        {
            PipePair threat = null;
            foreach (var p in Object.FindObjectsByType<PipePair>(FindObjectsSortMode.None))
            {
                if (p.transform.position.x <= -3.3f) continue;
                if (threat == null || p.transform.position.x < threat.transform.position.x)
                    threat = p;
            }
            float targetY = threat != null ? threat.GapY - 0.15f : 0.2f;
            if (rb.linearVelocity.y < 0.8f && bird.transform.position.y < targetY)
                bird.Flap();

            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"frame_{frame++:D4}.png"));
            await Task.Delay(1000 / 15);
        }
        Time.captureFramerate = 0;
        return "frames=" + frame + " state=" + Game.Instance.State + " score=" + Game.Instance.Score + " dir=" + dir;
    }
}
