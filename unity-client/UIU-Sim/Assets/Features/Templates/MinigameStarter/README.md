# Tap counter starter

This starter counts five taps, then reports completion. Press Space, click, or tap; Escape cancels. In its test scene, press R after a result to restart. It does not change player progress or call the backend.

## Run the example

1. In Unity, open `Assets/Features/Templates/MinigameStarter/Scenes/MinigameStarter_Test.unity`.
2. Press Play and click the Game view if input does not respond. Tap five times or press Escape; press R to restart.
3. Stop Play Mode when finished. No campus scene, player prefab, login, or backend server is required to play the example.

The full project still starts some shared managers and authentication components automatically in Play Mode. The minigame does not use them or require a login.

## Create your own feature

Use **UIU Simulator > Features > Create Minigame From Starter**. Enter a unique PascalCase name such as `CampusQuiz`, then choose **Create feature**. Wait until Unity finishes compiling. The new folder appears at `Assets/Features/CampusQuiz`.

The command creates new asset GUIDs, renames the scripts and namespace, and updates references inside the copied scenes and prefab. It keeps the original starter. Do not duplicate or rename the scripts and `.meta` files manually: Unity scenes and prefabs refer to script assets by GUID, and duplicate class names can stop the whole project from compiling. Use a fresh name each time. The command does not overwrite an existing folder. It leaves the creator and template-only automated tests in the starter; add tests for your own rules to your feature.

## What to change

- `Runtime/MinigameStarterSimulation.cs`: the tap goal and rules. This plain C# class has no scene, input, UI, or backend dependencies.
- `Runtime/MinigameStarterController.cs`: input, local UI, and session lifecycle. `StartSession` accepts a result callback; `CancelSession` reports cancellation; `CloseSession` destroys the UI and clears the callback. The callback fires at most once.
- `Development/MinigameStarterTestHarness.cs`: starts the controller in the test scene and lets you press R to restart.
- `Scenes/MinigameStarter_Test.unity`: open directly to test. `Scenes/MinigameStarter_Game.unity`: the runtime scene loaded by a host. Select its root object to change **Taps To Win** in the Inspector.
- `Prefabs/PF_MinigameStarterStation.prefab`: a temporary campus interaction point. `Integration/MinigameStarterStation.cs` handles the additive scene, input ownership, result, and cleanup. It is a host adapter; keep game rules in the simulation and controller.

After a change, save your files, wait for Unity to compile, then run the test scene again. The controller builds its canvas in `BuildUi`; edit those labels or replace the scene-local UI with your own. Keep created objects under the controller so closing the scene cleans them up. If you subscribe to events or create input actions, unsubscribe and disable or dispose them when the session closes. Do not store the callback after reporting a result.

## Try the station in the campus

The starter's game scene is already in the project build scene list. For a generated feature, add its **Game** scene to the active Unity Build Profile's scene list before trying its station: open **File > Build Profiles**, select the active profile's scene list, and add the generated `Scenes/<FeatureName>_Game.unity` without changing the existing startup order. The creation command does not change build settings. The test scene does not need to be in that list.

To try a station, open a suitable floor scene and drag that feature's station prefab from its `Prefabs` folder into the scene. Place it where the player can approach and aim at its collider, save the floor, then open `UIU_Main` and use the normal game/login flow. Travel to the station and press E. Finish or cancel the game and check that movement, camera, cursor, and interactions return. Remove the station instance when no longer needed; no station is placed automatically.

The adapter prevents duplicate launches of its own feature, loads its game scene additively, and restores captured controls when the session closes, fails to load, or its station is destroyed. It logs or displays only a local result. It does not coordinate arbitrary sessions started directly by another feature. Discuss any shared progress or backend changes with a maintainer instead of adding them to the minigame.
