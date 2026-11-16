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

## Future campus integration

`FocusTap_Game` contains the runtime controller and no test harness. A future host can add the scene to Build Settings, load it additively, find `FocusTapController` in that scene, and call `StartSession` with a result callback. The callback reports completion or cancellation and a normalized score; it does not save progress. The host must own input and cursor coordination, decide what to do with the result, call `CloseSession`, and unload the scene. These integration steps are not implemented yet.
