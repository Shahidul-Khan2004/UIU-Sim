# Focus Tap

Focus Tap is a small timing game. A marker travels back and forth across a track. Press Space, click, or tap while it is over the green target. After five attempts, the game displays your hits and a score from 0 to 1 (shown as a percentage). Escape cancels the run; press R afterward to restart in the test scene.

## Try it

1. Open the `unity-client/UIU-Sim` project in the Unity Editor version specified by the project.
2. In the Project window, open `Assets/Features/FocusTap/Scenes/FocusTap_Test`.
3. Press the Play button. If the controls do not respond, click the Game view first.
4. Play all five attempts or press Escape. Read the result, press R to play again, and press Unity's Play button to stop.

The feature does not need the campus, player prefab, login, or a backend server. Existing project startup code automatically creates shared managers in every Play Mode scene; one of them also creates `AuthHost` and its authentication components. Focus Tap does not use these objects. Depending on local configuration, they may log backend configuration messages in the Console.

## Make a change

Select the `FocusTap` object in the test scene. In its Focus Tap Controller component, change **Attempts**, **Speed**, **Target Start**, or **Target End** in the Inspector. Target positions go from 0 (left) to 1 (right). Press Play again to try the change. Changes made while Play Mode is running are temporary.

The code is in `Runtime/FocusTapSimulation.cs` (movement, hit detection, and scoring) and `Runtime/FocusTapController.cs` (display, input, and session lifecycle). The test-only host is in `Development/FocusTapTestHarness.cs`. To change a gameplay rule, edit the simulation, save, wait for Unity to compile, and play the test scene again. The tests are in `Editor/FocusTapTests.cs` and can be run using **Window > General > Test Runner > EditMode**.

Keep changes inside this feature while experimenting. Do not change the shared input actions, campus scenes, player controls, authentication, or progression systems to make this test work.

## Place and test the station on campus

No station is placed automatically. Choose a suitable campus floor and add it yourself:

1. In Unity's Project window, browse to `Assets/Features/FocusTap/Prefabs` and find `PF_FocusTapStation`.
2. Open your chosen floor scene. Drag the prefab from the Project window into that scene's Hierarchy or Scene view.
3. Select the station and adjust its Position, Rotation, and Scale in the Inspector. Put the cube where the player can stand nearby and aim at it without blocking a path or another interactable. Save the scene.
4. Open `Assets/Scenes/Main/UIU_Main` and enter Play Mode using the normal game setup. Travel to the floor where you placed the station; follow the normal login or save flow when needed.
5. Approach the cube and look at it until the existing `[E] Focus Tap — Play` prompt appears. Press E.
6. Play using Space, mouse click, or touch. Complete five attempts or press Escape to cancel. The game closes, a temporary notification reports the result, and campus controls return. Interact again to play another run.

Remove the prefab instance from the scene to remove the test station. `FocusTap_Test` remains the independent test scene.

## Campus integration

`Integration/FocusTapStation.cs` implements the existing `IInteractable`. It temporarily suspends campus controls, opens `FocusTap_Game` additively without changing the active campus scene, starts the controller, unloads the minigame after completion or cancellation, and restores the captured states. The result is shown locally and is not saved or sent to the backend. The game scene is included in the build scene list; the test harness is only in the test scene.

For another minigame, create its own scene and controller, then make a small station adapter following this one: load that scene, pass the controller a completion callback, close and unload the scene, and restore captured controls on every exit path. Keep its rules independent of campus systems and let the host decide how to use its result.
