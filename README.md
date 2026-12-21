# Meadow Snake

*Slither. Snack. Don't bite yourself.*

A 3D take on classic Snake for Android, built in Unity 6. Steer a low-poly snake through 24 maps, from mushroom groves and candy gardens to beaches and snowy fjords. Eat apples, catch butterflies, and grow as long as you can without crashing into trees, rocks, the hedge or your own tail. Play alone, against computer snakes or online with up to 4 players.

**Current version:** see `version.txt` (what's new in [`changelog.json`](changelog.json)).

## Download
- **Agora** (the Games Hub app): Meadow Snake updates there by itself after every build.
- Once installed, the game **updates itself**: see *Auto-update* below.
- **[Latest release](https://github.com/polemarxos/Snake3D/releases/latest)**: `MeadowSnake.apk`.
- **[polemarxos.github.io](https://polemarxos.github.io/)**: the launcher site with all my apps.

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
- **Auto-update**: the title screen tells you when a new version is out, downloads it inside the game and opens Android's installer.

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
1. Add the **repository secrets** (Settings → Secrets and variables → Actions):
   - `UNITY_LICENSE`: the full contents of your Unity Personal `.ulf` license file
   - `UNITY_EMAIL`, `UNITY_PASSWORD`: your Unity account
   - `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`: the permanent signing key, so every update installs over the last one. Without them the build stops rather than publishing a wrongly signed APK.
2. Push to `main`, or open **Actions → Build Android APK → Run workflow**. Pushes that only change `*.md`, `docs/` or `hub/` don't build.
3. The build takes about 8 minutes once cached. Then it:
   - uploads **MeadowSnake-apk-N** as an artifact;
   - publishes a GitHub Release `v<version>-build<N>` with `MeadowSnake.apk`;
   - updates `hub/feed.json`, which Agora reads to offer the update.

### Auto-update
- At start the game reads `hub/feed.json`, the same file Agora uses: `versionCode`, `versionName`, `apk`.
- If the feed's `versionCode` is higher than the installed one, the title screen shows **UPDATE TO x.y.z**. One tap:
  1. downloads the APK with Android's DownloadManager into the game's own folder (no storage permission needed), with a progress bar;
  2. opens the installer.
- Android asks once to allow installs from Meadow Snake. The `REQUEST_INSTALL_PACKAGES` permission is added at build time by `Editor/AndroidInstallPermission.cs`.
- Offline, nothing happens and you just play. **✕** hides the bar until the next start.
- Updates install over the old version because every build is signed with the same permanent key.
- Code: `GameManager.Update.cs`.

### Releasing a new version
1. Bump `version.txt`.
2. Add an entry at the top of `changelog.json`.
3. Push to `main`.

## Store screenshots
**Actions → Store screenshots** runs after every successful Android build, or by hand. It:
1. builds a Linux desktop copy (`Snake3DBuild.BuildLinux`);
2. runs it with `-shots <dir>` on a virtual 1080×2340 screen;
3. lets the game play itself through a screenshot tour (`GameManager.Shots.cs`: offline, with autopilot, and the snake can't crash);
4. commits the pictures to `hub/shots/1–8.jpg`.

`docs/screenshots/` holds the set shown above, in Agora and on the launcher site.

## Open it in Unity
- Use Unity **6000.0.73f1** (Unity 6 LTS) or newer.
- Start a player build with `-shots <folder>` to run the screenshot tour yourself.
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
  GameManager.Joystick.cs joystick steering
  GameManager.Emotes.cs   quick chat
  GameManager.Icons.cs    item icons for the wardrobe and shop
  GameManager.Shots.cs    store-screenshot tour (-shots)
  GameManager.Update.cs   auto-update (feed check, download, installer)
Assets/Snake3D/Resources/LowPoly.shader   vertex-colour flat-shaded lit shader
Assets/Snake3D/Editor/Snake3DBuild.cs     project setup + CI build entry points (Android, Linux)
Assets/Snake3D/Editor/AndroidInstallPermission.cs  adds the install permission for auto-update
Assets/Snake3D/Icon/                      app icon (regenerate with tools/make_icon.py)
.github/workflows/build-android.yml       APK, release, Agora feed
.github/workflows/screenshots.yml         store screenshots
docs/screenshots/                         README / store pictures
hub/feed.json, hub/shots/                 written by CI
```
