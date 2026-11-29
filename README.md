# WING IT

A flappy-style one-button arcade game built in **Unity 6 LTS** (C#).

**No art assets. No audio files.** Every sprite, texture and sound is generated
in code at runtime.

![Title screen](Screenshots/title.png)
![Gameplay](Screenshots/gameplay.png)
![Game over](Screenshots/gameover.png)

## Play

- **Space / Click / Tap** — flap
- Thread the pipe gaps — each one is a point
- One hit ends the run. Best score is saved.

## Run it

1. Clone this repo
2. Open it in Unity **6000.3.x** (Unity 6.3 LTS) via Unity Hub
3. Press **Play** — the world builds itself on scene load

## What's inside

- **Runtime-generated sprites** — gradient sky, circles, rects — flat-shaded
  palette throughout (`Sprites.cs`, `Palette.cs`)
- **Synthesized PCM audio** — looping ambient bed plus flap / score / die /
  sting one-shots, all generated waveforms (`SynthAudio.cs`)
- **Full game shell** — title screen, HUD, game-over panel, instant restart
  (`GameUI.cs`, `Game.cs`)
- **Juice** — hit-stop, screen shake, screen flash, wing pop, death tumble,
  score pop, pulsing prompts (`Ease.cs`, `Game.cs`, `Bird.cs`)
- **Physics gameplay** — flap impulse vs gravity, pipe score triggers,
  speed ramps with score (`Bird.cs`, `PipePair.cs`)
- **Persistence** — best score via `PlayerPrefs`
- **Self-verifying** — `AgentScripts/Verify.cs` is a gap-aware autopilot that
  plays the game and checks the full loop end-to-end

## Tech

Unity 6000.3.29f1 · Universal Render Pipeline (2D) · new Input System · C#
