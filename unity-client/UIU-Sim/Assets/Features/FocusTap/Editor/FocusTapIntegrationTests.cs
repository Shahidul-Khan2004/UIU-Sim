using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace UIU.Simulator.Features.FocusTap.Editor
{
    public sealed class FocusTapIntegrationTests
    {
        private const string PrefabPath = "Assets/Features/FocusTap/Prefabs/PF_FocusTapStation.prefab";

        [Test]
        public void Prefab_HasVisibleCubeColliderAndInteractable_AndCanBeInstantiated()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Scene preview = EditorSceneManager.NewPreviewScene();
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            try
            {
                Assert.That(instance.GetComponent<MeshFilter>()?.sharedMesh, Is.Not.Null);
                Assert.That(instance.GetComponent<MeshRenderer>(), Is.Not.Null);
                Assert.That(instance.GetComponent<Collider>()?.enabled, Is.True);
                Assert.That(instance.GetComponent<IInteractable>()?.InteractionPrompt, Does.Contain("Focus Tap"));
            }
            finally
            {
                if (instance != null) Object.DestroyImmediate(instance);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [Test]
        public void FeatureScene_IsEnabledInBuildSettings_WithoutChangingStartup()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.That(scenes[0].path, Is.EqualTo("Assets/Scenes/Auth/Bootstrap.unity"));
            Assert.That(scenes.Count(s => s.path == FocusTapStation.ScenePath && s.enabled), Is.EqualTo(1));
        }

        [Test]
        public void MissingLoadedScene_RestoresControlStatesAndClosesOnlyOnce()
        {
            Scene preview = EditorSceneManager.NewPreviewScene();
            var playerObject = new GameObject("Failure test player", typeof(CharacterController));
            SceneManager.MoveGameObjectToScene(playerObject, preview);
            try
            {
                var movement = playerObject.AddComponent<PlayerMovement>();
                var look = playerObject.AddComponent<FirstPersonLook>();
                look.enabled = false;
                CursorLockMode oldLock = Cursor.lockState;
                bool oldVisible = Cursor.visible;
                Type sessionType = typeof(FocusTapStation).GetNestedType("Session", BindingFlags.NonPublic);
                object session = Activator.CreateInstance(sessionType, new object[] { movement, null });
                var capture = sessionType.GetMethod("CaptureControls", BindingFlags.NonPublic | BindingFlags.Instance);
                var loaded = sessionType.GetMethod("OnLoaded", BindingFlags.NonPublic | BindingFlags.Instance);
                var close = sessionType.GetMethod("Close", BindingFlags.Public | BindingFlags.Instance);
                capture.Invoke(session, null);
                Assert.That(movement.enabled, Is.False);
                LogAssert.Expect(LogType.Warning, "[FocusTap] Could not start: The loaded scene could not be found.");
                loaded.Invoke(session, new object[] { null });
                close.Invoke(session, null);
                Assert.That(movement.enabled, Is.True);
                Assert.That(look.enabled, Is.False);
                Assert.That(Cursor.lockState, Is.EqualTo(oldLock));
                Assert.That(Cursor.visible, Is.EqualTo(oldVisible));
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [UnityTest]
        public IEnumerator Station_LoadsAndUnloads_AndRestoresControls_OnCancelCompletionAndDestruction()
        {
            for (int index = 0; index < SceneManager.sceneCount; index++)
                if (SceneManager.GetSceneAt(index).isDirty)
                    Assert.Ignore("Save open scenes before running this integration test.");
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            SessionState.SetString("FocusTapIntegration.SceneSetup", string.Join("\n", setup.Select(item =>
                $"{(item.isLoaded ? 1 : 0)}|{(item.isActive ? 1 : 0)}|{item.path}")));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            string error = null;
            GameObject player = null, stationObject = null, secondObject = null;
            try
            {
                player = new GameObject("FocusTap integration test player", typeof(CharacterController));
                var movement = player.AddComponent<PlayerMovement>();
                var look = player.AddComponent<FirstPersonLook>();
                var interaction = player.AddComponent<InteractionController>();
                look.enabled = false;
                CursorLockMode oldLock = Cursor.lockState;
                bool oldVisible = Cursor.visible;
                // These temporary test objects exist only in the empty test scene, never in a campus scene.
                stationObject = new GameObject("Test station", typeof(BoxCollider), typeof(FocusTapStation));
                secondObject = new GameObject("Second test station", typeof(BoxCollider), typeof(FocusTapStation));
                var station = stationObject.GetComponent<FocusTapStation>();
                var second = secondObject.GetComponent<FocusTapStation>();

                for (int run = 0; run < 3 && error == null; run++)
                {
                    station.Interact();
                    second.Interact();
                    if (movement.enabled || interaction.enabled || look.enabled)
                    { error = "Player controls were not suspended."; break; }
                    for (int frame = 0; frame < 600 && !SceneManager.GetSceneByPath(FocusTapStation.ScenePath).isLoaded; frame++)
                        yield return null;
                    Scene loaded = SceneManager.GetSceneByPath(FocusTapStation.ScenePath);
                    if (!loaded.IsValid() || !loaded.isLoaded) { error = "Feature scene did not load."; break; }
                    var controllers = loaded.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<FocusTapController>(true)).ToArray();
                    for (int frame = 0; frame < 120 && controllers.Length == 1 && controllers[0].Simulation == null; frame++)
                        yield return null;
                    if (controllers.Length != 1 || controllers[0].Simulation == null)
                    { error = "Exactly one running controller was expected."; break; }
                    if (run == 0) controllers[0].CancelSession();
                    else if (run == 1)
                    {
                        var simulation = controllers[0].Simulation;
                        while (simulation.State == FocusTapState.Running) simulation.Attempt();
                        typeof(FocusTapController).GetMethod("DeliverResult", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controllers[0], null);
                    }
                    else Object.Destroy(stationObject);
                    for (int frame = 0; frame < 600 && (SceneManager.GetSceneByPath(FocusTapStation.ScenePath).isLoaded || !movement.enabled); frame++)
                        yield return null;
                    if (SceneManager.GetSceneByPath(FocusTapStation.ScenePath).isLoaded)
                        error = "Feature scene did not unload.";
                    else if (!movement.enabled || !interaction.enabled || look.enabled)
                        error = $"Previous player control states were not restored: movement={movement.enabled}, interaction={interaction.enabled}, look={look.enabled}.";
                    else if (Cursor.lockState != oldLock || Cursor.visible != oldVisible)
                        error = "Previous cursor state was not restored.";
                    yield return null;
                }
            }
            finally
            {
                if (stationObject != null) Object.Destroy(stationObject);
                if (secondObject != null) Object.Destroy(secondObject);
                if (player != null) Object.Destroy(player);
            }
            SessionState.SetString("FocusTapIntegration.Error", error ?? "");
            yield return new ExitPlayMode();
            string savedSetup = SessionState.GetString("FocusTapIntegration.SceneSetup", "");
            SceneSetup[] restored = savedSetup.Split('\n')
                .Select(line => line.Split(new[] { '|' }, 3))
                .Where(parts => parts.Length == 3 && !string.IsNullOrEmpty(parts[2]))
                .Select(parts => new SceneSetup { isLoaded = parts[0] == "1", isActive = parts[1] == "1", path = parts[2] })
                .ToArray();
            if (restored.Any(item => item.isLoaded && item.isActive))
                EditorSceneManager.RestoreSceneManagerSetup(restored);
            else
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string result = SessionState.GetString("FocusTapIntegration.Error", "");
            SessionState.EraseString("FocusTapIntegration.SceneSetup");
            SessionState.EraseString("FocusTapIntegration.Error");
            Assert.That(result, Is.Empty);
        }
    }
}
