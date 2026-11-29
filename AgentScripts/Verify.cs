using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class Verify
{
    // Phase A: start a run and play it properly — flap toward the nearest
    // unpassed pipe's gap center so the bird actually survives and scores.
    public static async Task<string> Run()
    {
        var log = new StringBuilder();
        var g = Game.Instance;
        log.Append("boot=").Append(g.State).Append(' ');
        g.StartRun();
        var bird = Object.FindFirstObjectByType<Bird>();
        var rb = bird.GetComponent<Rigidbody2D>();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        int lastSampleSec = -1;
        while (sw.ElapsedMilliseconds < 12000 && Game.Instance.State == RunState.Running)
        {
            // threat = nearest pipe still ahead of the bird (trailing edge not yet past)
            PipePair threat = null;
            int livePipes = 0;
            foreach (var p in Object.FindObjectsByType<PipePair>(FindObjectsSortMode.None))
            {
                livePipes++;
                if (p.transform.position.x <= -3.3f) continue;
                if (threat == null || p.transform.position.x < threat.transform.position.x)
                    threat = p;
            }
            float targetY = threat != null ? threat.GapY - 0.15f : 0.2f;
            // gentle saw-tooth: only flap when not already rising
            if (rb.linearVelocity.y < 0.8f && bird.transform.position.y < targetY)
                bird.Flap();
            int sec = (int)(sw.ElapsedMilliseconds / 1000);
            if (sec != lastSampleSec)
            {
                lastSampleSec = sec;
                log.Append("\n  t=").Append(sec).Append(" y=").Append(bird.transform.position.y.ToString("F2"))
                   .Append(" vy=").Append(rb.linearVelocity.y.ToString("F2"))
                   .Append(" live=").Append(livePipes)
                   .Append(" threatX=").Append(threat != null ? threat.transform.position.x.ToString("F1") : "none")
                   .Append(" gapY=").Append(threat != null ? threat.GapY.ToString("F2") : "-")
                   .Append(" tgt=").Append(targetY.ToString("F2"));
            }
            await Task.Delay(70);
        }
        log.Append("afterRun state=").Append(Game.Instance.State)
           .Append(" score=").Append(Game.Instance.Score)
           .Append(" birdY=").Append(bird.transform.position.y.ToString("F2"))
           .Append(" pipes=").Append(Object.FindObjectsByType<PipePair>(FindObjectsSortMode.None).Length);
        return log.ToString();
    }

    // Keep the bird alive for ms milliseconds (for mid-run captures).
    public static async Task<string> Hover(int ms)
    {
        if (Game.Instance.State == RunState.Ready)
            Game.Instance.StartRun();
        var bird = Object.FindFirstObjectByType<Bird>();
        bird.Flap();
        var rb = bird.GetComponent<Rigidbody2D>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms && Game.Instance.State == RunState.Running)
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
            await Task.Delay(70);
        }
        return "hovered state=" + Game.Instance.State + " score=" + Game.Instance.Score;
    }

    // Phase B: stop flapping, wait for death, check over panel, restart, verify clean reset.
    public static async Task<string> Finish()
    {
        var log = new StringBuilder();
        for (int i = 0; i < 60 && Game.Instance.State != RunState.Lost; i++)
            await Task.Delay(150);
        log.Append("death=").Append(Game.Instance.State);
        await Task.Delay(1500);
        var p = GameObject.Find("OverPanel");
        log.Append(" overPanel=").Append(p != null && p.activeInHierarchy)
           .Append(" best=").Append(Game.Instance.Best);
        Game.Instance.Restart();
        await Task.Delay(2500);
        log.Append(" afterRestart state=").Append(Game.Instance.State)
           .Append(" score=").Append(Game.Instance.Score)
           .Append(" pipes=").Append(Object.FindObjectsByType<PipePair>(FindObjectsSortMode.None).Length);
        if (Game.Instance.State == RunState.Ready)
        {
            Game.Instance.StartRun();
            Object.FindFirstObjectByType<Bird>().Flap();
            await Task.Delay(400);
            log.Append(" secondRun=").Append(Game.Instance.State);
        }
        return log.ToString();
    }
}
