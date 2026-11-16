# Contributing a minigame

You can build and test a minigame inside the full UIU-Sim Unity project without understanding all of the campus code. Start with `Templates/MinigameStarter` and its README.

## Before you start

Install the Unity Editor version in `ProjectSettings/ProjectVersion.txt`, clone the whole repository, and open `unity-client/UIU-Sim` in Unity Hub. Let Unity finish importing. Basic Unity concepts to know are: the Project window (files), Hierarchy (objects in an open scene), Inspector (settings on the selected object), scenes, prefabs, and Play Mode. Save your changes outside Play Mode: changes made only while playing are temporary.

## Make a feature

1. Create a Git branch for your work.
2. In Unity choose **UIU Simulator > Features > Create Minigame From Starter**.
3. Enter a unique name such as `CampusQuiz` and press **Create feature**. Wait for compilation. Your files are under `Assets/Features/CampusQuiz`.
4. Open its `Scenes/CampusQuiz_Test.unity`, press Play, and try Space or click. Escape cancels; R restarts after a result.
5. Edit the simulation for game rules and the controller for input and presentation. You may change your own scenes, prefab, and assets. Keep runtime objects owned by the feature scene and unsubscribe from any events when closing.

Use the creation command rather than copying scripts or `.meta` files in a file manager. Unity uses GUIDs in `.meta` files to connect scripts to scenes and prefabs. The command creates fresh GUIDs, rewrites the copied references, and uses a unique namespace and class names before Unity compiles. Manually renaming a C# file or class can break those references. Commit the `.meta` files generated for your feature. The creator and starter-specific automated tests stay in the template; add your own tests as your rules evolve.

## Boundaries

Keep game logic, local UI, and temporary objects in your feature folder. Return a result or cancellation through the controller's callback. Do not call backend APIs, change authentication, directly alter Aura, reputation, grades, or progression, or edit the player controller, global input actions, shared managers, and unrelated campus scenes for a standalone minigame. Ask a maintainer if your design needs a new shared capability. Existing project startup may still create shared managers when the test scene runs, but the starter needs no login or server.

## Test in the campus

Add your generated `Scenes/<FeatureName>_Game.unity` to the active Build Profile scene list using **File > Build Profiles**; keep the existing startup scene order. Your station adapter already points to that scene. Temporarily place your feature's station prefab in a suitable floor scene, then run the normal game, approach it, and press E. Check completion, Escape cancellation, repeat launches, and that movement, camera, cursor, and interactions return. Agree with a maintainer before committing a campus scene placement; the template does not place one for you.

Run the independent test scene after every gameplay change. The Unity Test Runner under **Window > General > Test Runner** can run Edit Mode tests. Check the Console for errors and test in the campus before claiming integration works.

## Submit your work

Review your changes with `git status` and `git diff`. Include your feature files and their `.meta` files; do not commit Unity's `Library`, `Temp`, or local build output. Push your branch to your GitHub fork or authorized repository and open a pull request against the project's target branch. Describe what the minigame does, how to run the test scene, how to test any station placement, and which checks you ran. Mention any limitations or unfinished work so reviewers can reproduce the result.
