using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class Verify
{
    // Phase A: start a run and play it properly - flap toward the nearest
    // unpassed pipe's gap center so the bird actually survives and scores.
    public static async Task<string> Run()
    {
        var log = new StringBuilder();
        if (Game.Instance.State == RunState.Lost)
        {
            Game.Instance.Restart();
            await Task.Delay(2500);
        }
        var g = Game.Instance;
        log.Append("boot=").Append(g.State).Append(' ');
        if (g.State == RunState.Ready) g.StartRun();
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
        if (Game.Instance.State == RunState.Lost)
        {
            Game.Instance.Restart();
            await Task.Delay(2500);
        }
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

    // Feature checks: pause, mute, medal/new-best UI, theme milestone,
    // ceiling removal, ground scroll.
    public static async Task<string> Features()
    {
        var log = new StringBuilder();
        var g = Game.Instance;
        if (g.State != RunState.Running)
        {
            g.StartRun();
            Object.FindFirstObjectByType<Bird>().Flap();
            await Task.Delay(400);
        }

        // pause/resume
        g.TogglePause();
        await Task.Delay(150);
        log.Append("paused=").Append(g.Paused).Append(" ts=").Append(Time.timeScale);
        g.TogglePause();
        await Task.Delay(150);
        log.Append(" resumed_ts=").Append(Time.timeScale);

        // mute toggle
        bool before = g.Muted;
        g.ToggleMute();
        bool toggled = g.Muted;
        g.ToggleMute();
        log.Append(" mute=").Append(before).Append("->").Append(toggled).Append("->").Append(g.Muted);

        // medal + NEW BEST render (35 => GOLD), then restore UI
        var ui = Object.FindFirstObjectByType<GameUI>();
        ui.ShowGameOver(35, 4, true);
        await Task.Delay(120);
        var medal = GameObject.Find("Medal")?.GetComponent<UnityEngine.UI.Text>();
        var nb = GameObject.Find("NewBest");
        log.Append(" medal=").Append(medal != null ? medal.text : "MISSING")
           .Append(" newBest=").Append(nb != null && nb.activeInHierarchy);
        ui.ShowGameOver(5, 4, false);
        await Task.Delay(60);
        log.Append(" medal5_hidden=").Append(!medal.gameObject.activeInHierarchy);
        ui.ShowTitle(g.State == RunState.Ready);

        // theme milestone: force score to 10 -> AdvanceTheme
        var theme0 = g.Theme.SkyTop;
        for (int i = 0; i < 10; i++) g.OnPass();
        await Task.Delay(1800); // let the crossfade run
        log.Append(" themeChanged=").Append(g.Theme.SkyTop != theme0);

        // ceiling removed, ground scroll present
        log.Append(" ceiling=").Append(GameObject.Find("Ceiling") == null ? "gone" : "PRESENT")
           .Append(" scroll=").Append(Object.FindFirstObjectByType<GroundScroll>() != null);
        return log.ToString();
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
