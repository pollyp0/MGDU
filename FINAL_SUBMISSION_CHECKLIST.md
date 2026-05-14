# Final MGDU Submission Checklist

## 1. Prototype - 40 points

- Playable FPS prototype based on the Alteruna FPS asset pack.
- Build scenes are configured in `ProjectSettings/EditorBuildSettings.asset`:
  - `Assets/AlterunaFPS/Scenes/Menu.unity`
  - `Assets/AlterunaFPS/Scenes/Offline.unity`
  - `Assets/AlterunaFPS/Scenes/Multiplayer.unity`
- Core gameplay loop: menu, offline mode, multiplayer room, movement, shooting, hit effects, respawn, scoreboard.

## 2. Client-server multiplayer - 30 points

- Multiplayer is implemented with Alteruna.
- The multiplayer scene supports at least two players from different PCs on the same network or through Alteruna room discovery.
- Verification:
  1. Build the standalone player.
  2. Run one copy on PC A and one copy on PC B.
  3. Open Multiplayer from the menu.
  4. Join the same room.
  5. Confirm both players can move, shoot, respawn, and see the synchronized scoreboard.

## 3. Statistics service - 10 points

- Runtime statistics are sent through Unity Analytics API from `Assets/AlterunaFPS/Scripts/Services/FinalProjectServices.cs`.
- Events tracked:
  - `game_started`
  - `scene_loaded`
  - `menu_action`
  - `room_joined`
  - `player_joined`
  - `player_left`
  - `damage_dealt`
  - `player_killed`
  - `player_death`
- A local JSON-lines fallback is also written to `Application.persistentDataPath/final_project_analytics.jsonl` for easy inspection during grading.

## 4. Bug tracker - 10 points

- Unity crash/exception capture is enabled in `ProjectSettings/ProjectSettings.asset`.
- `FinalProjectServices` enables `CrashReportHandler.enableCaptureExceptions`, stores useful metadata, and catches runtime errors through `Application.logMessageReceived`.
- Local bug reports are mirrored to `Application.persistentDataPath/final_project_bugs.jsonl`.

## 5. Publishing to store - 10 points

Recommended target: itch.io.

1. Open `File > Build Settings`.
2. Select `PC, Mac & Linux Standalone`.
3. Build the project.
4. Zip the build folder.
5. Upload the zip to itch.io as a Windows downloadable game.
6. Add this description to the store page:
   `Small multiplayer FPS prototype with Alteruna networking, Unity Analytics events, crash capture, respawn, and scoreboard.`

Optional WebGL target can be used for Yandex Games/itch.io browser upload if Alteruna networking is verified in that build target.
