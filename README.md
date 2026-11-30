# WING IT

[![Unity 6000.3 LTS](https://img.shields.io/badge/Unity-6000.3_LTS-57b9d3?logo=unity&logoColor=white)](https://unity.com/releases/editor/whats-new/6000.3.29)
[![License: MIT](LICENSE)](LICENSE)
[![Play in browser](https://img.shields.io/badge/Demo-play_in_browser-success)](https://ogemboeugene.github.io/wing-it/)

A flappy-style one-button arcade game built in **Unity 6 LTS** (C#).

**No art assets. No audio files. No packages.** Every sprite, texture and sound
is generated in code at runtime - the entire game is ~10 small C# files.

## Play the demo

- **In your browser:** https://ogemboeugene.github.io/wing-it/ (WebGL build)
- **Windows:** grab `WingIt-win-x64.zip` from the
  [latest release](../../releases/latest)

**Space / click / tap** to flap - thread the pipes, one hit ends the run.
**P / Esc** pauses - **M** mutes. Scores of 10+ earn medals (bronze -> platinum),
and every 10 points the world crossfades to a new time-of-day palette.
Your best score persists between sessions - even in the browser demo.

## Screenshots

![Gameplay - autopilot run ending in a crash](Screenshots/gameplay.gif)

![Title screen](Screenshots/title.png)
![Gameplay](Screenshots/gameplay.png)
![Game over](Screenshots/gameover.png)

## Run it locally

1. Clone this repo
2. Open it in Unity **6000.3.x** (Unity 6.3 LTS) via Unity Hub
3. Press **Play** - the world builds itself on scene load

## How it works - the interesting bits

Everything a "real" game needs, built from nothing but code. If you're learning
Unity, each file is a self-contained technique you can steal:

| File | Technique |
|---|---|
| `Sprites.cs` | Generates `Texture2D`/`Sprite` at runtime - a 1px white sprite for tinted rects, a soft-falloff blob for clouds, a gradient for the sky. No `.png` imports anywhere. |
| `SynthAudio.cs` | Builds `AudioClip` from raw PCM samples - chirps for flap/score/die, a triad sting, a filtered-noise ambient bed on a loop. |
| `Game.cs` | One state machine (`Ready -> Running -> Lost`) that owns the run: spawn loop, score triggers, camera shake, hit-stop, scene-reload restart - plus pause, mute, a difficulty ramp (gap tightens, pipes bob past 15 pts) and the palette-milestone crossfade. |
| `Bird.cs` | Flap impulse + gravity, velocity-driven tilt, coroutine wing-pop, multi-sprite character rig built in code. |
| `PipePair.cs` | Parameterized pipe spawn - bodies, caps, a trigger `PassZone` that awards the point, live re-theming, and vertical bob at high scores. |
| `Palette.cs` | The art bible: every color in the game, plus a `Theme` table (morning -> sunset -> night -> dawn) the world lerps through every 10 points. |
| `Fx.cs` | Zero-asset particles - sprite bursts with velocity + fade for score confetti and death debris, running on unscaled time so they play through hit-stop. |
| `GameUI.cs` | A complete uGUI shell (title, HUD, medal + NEW BEST game-over panel, pause overlay, fade & flash) constructed in code - no scene wiring. |
| `Ease.cs` | Tiny unscaled-time tween runner, so juice works during hit-stop when `timeScale ~ 0`. |
| `Bootstrap.cs` + baked `Game` object | Self-assembling scene: the game boots from a scene load, survives restarts and mid-play domain reloads. |
| `AgentScripts/Verify.cs` | A **gap-aware autopilot** that plays the game inside the editor for verification - aims each pipe's gap center and hovers with a velocity-gated flap loop. |

### Feel, on a budget

Hit-stop (`timeScale = 0.05` for 70 ms), screen shake, screen flash, score pop,
sprite-burst particles, death tumble, pulsing prompts, a scrolling ground strip
and palette crossfades - all driven by `Ease.cs` on unscaled time so it never
breaks during slow-mo.

## Repo layout

```
Assets/Scripts/         the game (~11 files, no dependencies)
Assets/Scenes/          SampleScene - just a camera + the Game object
Assets/WebGLTemplates/  the branded demo page (IndexedDB save persistence)
AgentScripts/           verification autopilot (not shipped in builds)
Screenshots/            images used in this README
```

## Tech

Unity 6000.3.29f1 - Universal Render Pipeline (2D) - new Input System - C#

## License

MIT - see [LICENSE](LICENSE). Learn from it, fork it, ship your own bird.
