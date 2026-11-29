using UnityEngine;
using UnityEngine.SceneManagement;

// Self-assembling entry point — builds the whole game on EVERY scene load
// (initial load and restarts), so no manual scene wiring is needed.
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Game.Instance == null)
            new GameObject("Game").AddComponent<Game>();
    }
}
