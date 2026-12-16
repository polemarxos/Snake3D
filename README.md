# Meadow Snake

*Slither. Snack. Don't bite yourself.*

A 3D take on classic Snake for Android, built in Unity 6. Steer a low-poly snake around a sunny meadow, eat apples, catch butterflies, and grow as long as you can without crashing into trees, rocks, the hedge or your own tail.

## Screenshots
<p align="center">
  <img src="docs/screenshots/mushroom.jpg" width="19%" alt="Mushroom forest map">
  <img src="docs/screenshots/candy.jpg" width="19%" alt="Candy land map">
  <img src="docs/screenshots/beach.jpg" width="19%" alt="Beach map">
  <img src="docs/screenshots/desert.jpg" width="19%" alt="Desert map with the giant boss snake">
  <img src="docs/screenshots/wardrobe.jpg" width="19%" alt="Wardrobe with skins">
</p>
<p align="center">
  <img src="docs/screenshots/replay.gif" width="240" alt="Replay of a best moment in the snowy forest"><br>
  <em>Replay of your best moment, shareable as a GIF</em>
</p>

## Features
- **Smooth 3D steering** with a chase camera (or top-down, in Settings). The body follows the exact path of the head, so it traces every curve.
- **Classic mode**: gets faster with every apple. **Daily challenge**: the same map and goal for everyone each day, with a streak.
- **Power-ups**: Magnet, Shield, Double Points, Ghost. **Weather** per landscape and a **day/night** cycle.
- **Coins & shop** in the Wardrobe, **online leaderboards** (week / all-time / online, retained MQTT messages `bg/meadowsnake/lb/<id>`), a **giant boss snake** in Classic, and **quick chat** online.
- **Online modes**: Free-for-all, Teams 2v2, King of the Hill, Last Snake Standing.
- **Awards**: 23 achievements. **Wardrobe**: skins, 10 hats, 7 glasses and 6 trails, unlocked by total points or awards (shown to other players online).
- **Online PvP**: rooms for up to 4 snakes on the Games Hub server (MQTT, `bg/meadowsnake/...`), 3-minute matches, computer snakes to fill free spots, respawn after 3 seconds, crashed bodies turn into orbs, +50 for the snake you crash into. Open rooms show up in the Games Hub, and its Join button opens the game straight into a room.
- **Apples** (+10), **golden apples** (+50, they vanish after a few seconds) and **butterflies** (+25) that flutter around the meadow.
- **Combo**: eat within 3 seconds of the last snack for up to x5 points.
- **24 maps** picked at random every game: 11 landscapes (meadow, autumn, snow, desert, volcano, swamp, candy, night, beach, mushroom, blossom) × layouts (scatter, ring, cross, islands, spiral, pillars, walls, rows), each with a fresh seed.
- **7 skins** to unlock by best score: Meadow, Coral, Sunset, Python, Ocean, Rainbow, Golden.
- Everything is procedural (low-poly meshes, sounds, music), so the project has **no art or audio assets** apart from the app icon.

## Controls
| Touch | Keyboard (editor) |
|---|---|
| Joystick (default): drag anywhere, the snake goes that way | A / D or ← / → |
| Swipe mode: drag left / right to steer, quick swipe = 90° turn | |
| Quick swipe left / right: sharp 90° turn | |
| II button or Back: pause | Esc |

## Build the APK on GitHub (no Unity install needed)
1. Add three **repository secrets** (Settings → Secrets and variables → Actions):
   - `UNITY_LICENSE`: the full contents of your Unity Personal `.ulf` license file
   - `UNITY_EMAIL`: your Unity account email
   - `UNITY_PASSWORD`: your Unity account password
2. Push to `main`, or open **Actions → Build Android APK → Run workflow**.
3. When it finishes (about 20–40 min the first time, faster once cached), download **MeadowSnake-apk-N** from the run's *Artifacts* section, unzip it and install the `.apk`.

## Open it in Unity
- Use Unity **6000.0.73f1** (Unity 6 LTS) or newer.
- Press **Play** in any scene: the game starts itself.
- **Meadow Snake → Configure Project** creates the scene and applies the Android settings (portrait, IL2CPP, ARM64, app icon).

## Project layout
```
Assets/Snake3D/Scripts/
  GameManager.cs  states, touch controls, camera, scoring, all screens (IMGUI)
  GameManager.Online.cs  online rooms, host-run food/bots/clock, net snakes, online screens
  Mqtt.cs         tiny MQTT 3.1.1 client (TCP 1884 on the Games Hub server)
  Snake.cs        movement, path-following body, collisions, death animation
  World.cs        scenery per landscape, obstacle layouts, food, butterflies, particles
  Maps.cs         the 24 maps, 11 landscapes and their props
  Daily.cs        daily challenge (date-seeded map, layout and goal)
  GameManager.Weather.cs  weather particles and the day/night light
  MeshKit.cs      low-poly mesh builder (icospheres, cones, trees, rocks, apples...)
  Sfx.cs          synthesised sound effects, ambience and generative music
  Core.cs         boot, save data, skins
  Progress.cs     stats, achievements, cosmetics unlock rules
  Cosmetics.cs    hat / glasses meshes, trail effects
Assets/Snake3D/Resources/LowPoly.shader   vertex-colour flat-shaded lit shader
Assets/Snake3D/Editor/Snake3DBuild.cs     project setup + CI build entry point
Assets/Snake3D/Icon/                      app icon (regenerate with tools/make_icon.py)
```
