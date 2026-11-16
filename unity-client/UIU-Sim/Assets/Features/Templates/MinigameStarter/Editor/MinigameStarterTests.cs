using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace UIU.Simulator.Features.MinigameStarter.Editor
{
    public sealed class MinigameStarterTests
    {
        private const string Root = "Assets/Features/Templates/MinigameStarter/";

        [Test]
        public void Rules_CompleteAtGoal_AndIgnoreExtraTaps()
        {
            var game = new MinigameStarterSimulation(2);
            game.Tap();
            Assert.That(game.State, Is.EqualTo(MinigameStarterState.Playing));
            game.Tap();
            game.Tap();
            game.Cancel();
            Assert.That(game.Result.Completed, Is.True);
            Assert.That(game.Result.Taps, Is.EqualTo(2));
        }

        [Test]
        public void Rules_CancelStopsTaps_AndNewGameStartsFresh()
        {
            var game = new MinigameStarterSimulation(2);
            game.Tap(); game.Cancel(); game.Tap();
            Assert.That(game.Result.Completed, Is.False);
            Assert.That(game.Taps, Is.EqualTo(1));
            Assert.That(new MinigameStarterSimulation(2).Taps, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => new MinigameStarterSimulation(0));
        }

        [Test]
        public void Controller_CallsBackOnce_AndCleansUpOnClose()
        {
            Scene preview = EditorSceneManager.NewPreviewScene();
            var host = new GameObject("starter controller test");
            SceneManager.MoveGameObjectToScene(host, preview);
            try
            {
                var controller = host.AddComponent<MinigameStarterController>();
                int calls = 0;
                Assert.That(controller.StartSession(_ => calls++), Is.True);
                controller.CancelSession(); controller.CloseSession(); controller.CloseSession();
                Assert.That(calls, Is.EqualTo(1));
                Assert.That(host.transform.childCount, Is.Zero);
                Assert.That(controller.StartSession(_ => calls++), Is.True);
                Assert.That(controller.Simulation.Taps, Is.Zero);
                controller.CloseSession();
                Assert.That(calls, Is.EqualTo(2));
                Assert.That(host.transform.childCount, Is.Zero);
            }
            finally { Object.DestroyImmediate(host); EditorSceneManager.ClosePreviewScene(preview); }
        }

        [Test]
        public void ScenesAndPrefab_ReferenceWorkingComponents()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/PF_MinigameStarterStation.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<Collider>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<MinigameStarterStation>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<MeshFilter>()?.sharedMesh, Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes.Count(s => s.enabled && s.path == MinigameStarterStation.ScenePath), Is.EqualTo(1));
            foreach (string kind in new[] { "Game", "Test" })
            {
                Scene preview = EditorSceneManager.OpenPreviewScene(Root + "Scenes/MinigameStarter_" + kind + ".unity");
                try
                {
                    var roots = preview.GetRootGameObjects();
                    Assert.That(roots.SelectMany(root => root.GetComponentsInChildren<MinigameStarterController>(true)).Count(), Is.EqualTo(1));
                    Assert.That(roots.SelectMany(root => root.GetComponentsInChildren<MinigameStarterTestHarness>(true)).Count(), Is.EqualTo(kind == "Test" ? 1 : 0));
                }
                finally { EditorSceneManager.ClosePreviewScene(preview); }
            }
        }

        [Test]
        public void Creator_RemapsEveryLocalGuidAndName_ForAnIndependentFeature()
        {
            string template = Path.GetFullPath(Root);
            string destination = Path.Combine(Path.GetTempPath(), "uiu-starter-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                MinigameStarterCreator.CreateCopy(template, destination, "ExampleQuiz");
                string script = Path.Combine(destination, "Runtime/ExampleQuizController.cs");
                string scene = Path.Combine(destination, "Scenes/ExampleQuiz_Game.unity");
                string prefab = Path.Combine(destination, "Prefabs/PF_ExampleQuizStation.prefab");
                Assert.That(File.Exists(script) && File.Exists(scene) && File.Exists(prefab), Is.True);
                Assert.That(File.ReadAllText(script), Does.Contain("namespace UIU.Simulator.Features.ExampleQuiz"));
                string controllerGuid = MetaGuid(script + ".meta");
                string stationGuid = MetaGuid(Path.Combine(destination, "Integration/ExampleQuizStation.cs.meta"));
                string materialGuid = MetaGuid(Path.Combine(destination, "Prefabs/ExampleQuizStation.mat.meta"));
                Assert.That(File.ReadAllText(scene), Does.Contain(controllerGuid));
                Assert.That(File.ReadAllText(prefab), Does.Contain(stationGuid).And.Contain(materialGuid));
                Assert.That(File.ReadAllText(Path.Combine(destination, "Integration/ExampleQuizStation.cs")),
                    Does.Contain("Assets/Features/ExampleQuiz/Scenes/ExampleQuiz_Game.unity"));
                string[] original = Directory.GetFiles(template, "*.meta", SearchOption.AllDirectories)
                    .Where(p => !p.Replace('\\', '/').Contains("/Editor/")).Select(MetaGuid).ToArray();
                string[] generated = Directory.GetFiles(destination, "*.meta", SearchOption.AllDirectories).Select(MetaGuid).ToArray();
                Assert.That(generated.Distinct().Count(), Is.EqualTo(generated.Length));
                Assert.That(generated.Intersect(original), Is.Empty);
                Assert.That(Directory.Exists(Path.Combine(destination, "Editor")), Is.False);
            }
            finally { if (Directory.Exists(destination)) Directory.Delete(destination, true); }
        }

        private static string MetaGuid(string path) => Regex.Match(File.ReadAllText(path), @"(?m)^guid: ([0-9a-f]{32})").Groups[1].Value;

        [UnityTest]
        public IEnumerator TestScene_Completes_RestartsAndCancels()
        {
            for (int index = 0; index < SceneManager.sceneCount; index++)
                if (SceneManager.GetSceneAt(index).isDirty) Assert.Ignore("Save open scenes before running this integration test.");
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            SessionState.SetString("StarterTest.SceneSetup", string.Join("\n", setup.Select(item =>
                $"{(item.isLoaded ? 1 : 0)}|{(item.isActive ? 1 : 0)}|{item.path}")));
            EditorSceneManager.OpenScene(Root + "Scenes/MinigameStarter_Test.unity", OpenSceneMode.Single);
            yield return new EnterPlayMode();
            string error = null;
            yield return null;
            var controller = Object.FindFirstObjectByType<MinigameStarterController>();
            var harness = Object.FindFirstObjectByType<MinigameStarterTestHarness>();
            if (controller == null || controller.Simulation == null || harness == null)
                error = "The test harness did not start a session.";
            if (error == null)
            {
                for (int i = 0; i < 5; i++) controller.Tap();
                if (controller.Simulation.State != MinigameStarterState.Completed || controller.Simulation.Taps != 5)
                    error = "Five taps did not complete the game.";
            }
            if (error == null)
            {
                typeof(MinigameStarterTestHarness).GetMethod("StartRun", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(harness, null);
                if (controller.Simulation.State != MinigameStarterState.Playing || controller.Simulation.Taps != 0)
                    error = "Restart did not create a fresh session.";
            }
            if (error == null)
            {
                controller.CancelSession();
                if (controller.Simulation.State != MinigameStarterState.Cancelled) error = "The session did not cancel.";
            }
            SessionState.SetString("StarterTest.Error", error ?? "");
            yield return new ExitPlayMode();
            var restored = SessionState.GetString("StarterTest.SceneSetup", "").Split('\n')
                .Select(line => line.Split(new[] { '|' }, 3))
                .Where(parts => parts.Length == 3 && !string.IsNullOrEmpty(parts[2]))
                .Select(parts => new SceneSetup { isLoaded = parts[0] == "1", isActive = parts[1] == "1", path = parts[2] }).ToArray();
            if (restored.Any(item => item.isLoaded && item.isActive)) EditorSceneManager.RestoreSceneManagerSetup(restored);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string result = SessionState.GetString("StarterTest.Error", "");
            SessionState.EraseString("StarterTest.SceneSetup"); SessionState.EraseString("StarterTest.Error");
            Assert.That(result, Is.Empty);
        }
    }
}
