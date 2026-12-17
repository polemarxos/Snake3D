# Meadow Snake

*Slither. Snack. Don't bite yourself.*

A 3D take on classic Snake for Android, built in Unity 6. Steer a low-poly snake around a sunny meadow, eat apples, catch butterflies, and grow as long as you can without crashing into trees, rocks, the hedge or your own tail.

## Screenshots
| Beach | Candy garden with computer snakes | Title screen | Wardrobe |
|---|---|---|---|
| ![Beach](https://raw.githubusercontent.com/polemarxos/Snake3D/main/docs/screenshots/1.jpg) | ![Candy garden with computer snakes](https://raw.githubusercontent.com/polemarxos/Snake3D/main/docs/screenshots/2.jpg) | ![Title screen](https://raw.githubusercontent.com/polemarxos/Snake3D/main/docs/screenshots/3.jpg) | ![Wardrobe](https://raw.githubusercontent.com/polemarxos/Snake3D/main/docs/screenshots/4.jpg) |

| Snowy fjord, top-down camera | Winter Fest event | Shop |
|---|---|---|
| ![Snowy fjord, top-down camera](https://raw.githubusercontent.com/polemarxos/Snake3D/main/docs/screenshots/5.jpg) | ![Winter Fest event](https://raw.githubusercontent.com/polemarxos/Snake3D/main/docs/screenshots/6.jpg) | ![Shop](https://raw.githubusercontent.com/polemarxos/Snake3D/main/docs/screenshots/7.jpg) |

![Replay of a best moment](https://raw.githubusercontent.com/polemarxos/Snake3D/main/docs/screenshots/replay.gif)

*Replay of your best moment, shareable as a GIF*

## Features
**Play**
- **Smooth 3D steering**: the body follows the exact path of the head, so it traces every curve.
- **4 camera views**, switchable mid-game with the button under pause: Chase, Far, Top-down and Close.
- **Classic**: speeds up with every apple, and a **giant boss snake** sometimes comes for you. You can add 1–3 computer snakes and pick Free-for-all, King of the Hill or Last Snake Standing.
- **Daily challenge**: the same map and goal for everyone each day, with a streak.
- **Weekly tournament**: one map and seed for everyone all week, with a weekly twist (Speed Week, Gold Rush, Giant Hunt or Pure Skill). The top 3 win coins and the Champion Crown.
- **Online PvP**: rooms for up to 4 snakes on the Games Hub server (MQTT, `bg/meadowsnake/...`), 3-minute matches in Free-for-all, Teams 2v2, King of the Hill or Last Snake Standing. Computer snakes fill free spots, crashed bodies turn into orbs, and there's quick chat.
- **Food**: apples (+10), golden apples (+50, gone after a few seconds), butterflies (+25). A **combo** for eating within 3 s gives up to x5.
- **Power-ups**: Magnet, Double Points and Ghost (20 s each), and Shield, which saves you from one crash.
- **Safe spawns**: you always start facing open space.

**World**
- **24 maps** across 11 landscapes (meadow, autumn, snow, desert, volcano, swamp, candy, night, beach, mushroom, blossom) and 8 layouts. Pick one or play a random map.
- **Weather** per landscape and a **day/night** cycle.
- **Seasonal events** with tokens to collect and event-only rewards:
  - Valentine's Love (7–21 Feb)
  - Easter / Pascha (two weeks before Orthodox Easter until a week after)
  - Spring Bloom (20 Mar–25 Apr)
  - Summer Splash (Jul–Aug)
  - Spooky Season (15 Oct–5 Nov)
  - Winter Fest (1 Dec–10 Jan)

**Collect**
- **Wardrobe**: 20 skins, 27 hats, 22 glasses, 24 trails and 18 pets, unlocked with points, awards, coins or events. A live 3D preview lets you drag to turn the snake and try on anything before buying.
- **Shop**: a daily free lucky-wheel spin, 3 half-price deals every day, and gifts.
- **29 awards** with progress bars, and a "next award" hint after every game.
- **Leaderboards**: Tourney, This Week, All-Time and Online. They use retained MQTT messages (`bg/meadowsnake/lb/<id>`).
- **Replays**: the game saves your best moment of each run. Watch it with a chase camera, or share it as a GIF.

Everything is procedural (low-poly meshes, sounds, music), so the project has **no art or audio assets** apart from the app icon.

## Controls
| Touch | Keyboard (editor) |
|---|---|
| Joystick (default): drag anywhere, the snake goes that way | A / D or ← / → |
| Swipe mode (Settings): drag left / right to steer, quick swipe = sharp 90° turn | |
| View button (under pause): change camera | |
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
  Cosmetics.cs    hat / glasses / pet / event-token meshes, trail effects
  Events.cs + GameManager.Events.cs   seasonal events, tokens, event rewards
  GameManager.Tourney.cs  weekly tournament
  GameManager.Shop.cs     lucky wheel, daily deals
  GameManager.Wardrobe.cs 3D wardrobe preview stage
  GameManager.MapPicker.cs  map picker cards
  GameManager.Replay.cs + Gif.cs  best-moment replays and GIF export
  GameManager.Solo.cs     single player with computer snakes
  GameManager.Ranks.cs    leaderboards
  GameManager.Boss.cs     giant boss snake
Assets/Snake3D/Resources/LowPoly.shader   vertex-colour flat-shaded lit shader
Assets/Snake3D/Editor/Snake3DBuild.cs     project setup + CI build entry point
Assets/Snake3D/Icon/                      app icon (regenerate with tools/make_icon.py)
```
