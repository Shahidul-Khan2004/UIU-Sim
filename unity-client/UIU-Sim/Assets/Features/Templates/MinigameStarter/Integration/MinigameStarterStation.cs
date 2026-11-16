using System;
using System.Collections.Generic;
using UIU.Simulator.Gameplay.UI;
using UIU.Simulator.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UIU.Simulator.Features.MinigameStarter
{
    /// <summary>Optional campus station. Its session survives the station during async cleanup.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class MinigameStarterStation : MonoBehaviour, IInteractable
    {
        public const string ScenePath = "Assets/Features/Templates/MinigameStarter/Scenes/MinigameStarter_Game.unity";
        private static Session activeSession;
        private Session session;

        public string InteractionPrompt => "Tap Counter — Play";

        public string Interact()
        {
            if (!isActiveAndEnabled || activeSession != null) return null;
            if (Time.timeScale <= 0f || FloorMapHUD.IsOpen || FloorMapHUD.IsBlockingUiOpen()
                || WelcomeCardUI.IsOpen || LibrarySelfStudyUI.IsOpen) return null;

            PlayerMovement player = null;
            foreach (PlayerMovement candidate in FindObjectsByType<PlayerMovement>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (candidate.gameObject.activeInHierarchy) { player = candidate; break; }
            }
            if (player == null) return "Tap Counter needs an active player.";
            if (SceneManager.GetSceneByPath(ScenePath).isLoaded || !Application.CanStreamedLevelBeLoaded(ScenePath))
                return "Tap Counter is unavailable. Check the build scene list.";

            session = new Session(player, OnSessionClosed);
            activeSession = session;
            session.Launch();
            return null;
        }

        private void OnSessionClosed(Session closed)
        {
            if (activeSession == closed) activeSession = null;
            if (session == closed) session = null;
        }

        private void OnDisable() => session?.Close();
        private void OnDestroy() => session?.Close();

        private sealed class Session
        {
            private readonly List<Behaviour> controls = new List<Behaviour>();
            private readonly List<bool> previousEnabled = new List<bool>();
            private readonly Action<Session> onClosed;
            private readonly PlayerMovement player;
            private CursorLockMode previousCursorLock;
            private bool previousCursorVisible;
            private bool captured, closing, finished, sceneWasLoaded;
            private AsyncOperation loading, unloading;
            private Scene scene;
            private MinigameStarterController controller;
            private string notification;

            public Session(PlayerMovement player, Action<Session> onClosed)
            {
                this.player = player;
                this.onClosed = onClosed;
            }

            public void Launch()
            {
                try
                {
                    CaptureControls();
                    SceneManager.sceneUnloaded += OnSceneUnloaded;
                    loading = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
                    if (loading == null) throw new InvalidOperationException("Scene load did not start.");
                    loading.completed += OnLoaded;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"[MinigameStarter] Could not open: {exception.Message}");
                    notification = "Tap Counter could not open.";
                    Close();
                }
            }

            private void CaptureControls()
            {
                previousCursorLock = Cursor.lockState;
                previousCursorVisible = Cursor.visible;
                captured = true;
                Capture(player);
                Capture(player.GetComponent<FirstPersonLook>());
                Capture(player.GetComponent<InteractionController>());
                Capture(player.GetComponent<CameraSwitcher>());
                foreach (CameraFollow follow in player.GetComponentsInChildren<CameraFollow>(true)) Capture(follow);
                Camera currentCamera = Camera.main;
                if (currentCamera != null) Capture(currentCamera.GetComponent<CameraFollow>());
                Capture(GameMenuManager.Instance);
                Capture(FloorMapHUD.Instance);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            private void Capture(Behaviour control)
            {
                if (control == null || controls.Contains(control)) return;
                controls.Add(control);
                previousEnabled.Add(control.enabled);
                control.enabled = false;
            }

            private void OnLoaded(AsyncOperation operation)
            {
                loading = null;
                scene = SceneManager.GetSceneByPath(ScenePath);
                sceneWasLoaded = scene.IsValid() && scene.isLoaded;
                if (closing || finished) { Close(); return; }
                try
                {
                    if (!sceneWasLoaded) throw new InvalidOperationException("The loaded scene could not be found.");
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        controller = root.GetComponentInChildren<MinigameStarterController>(true);
                        if (controller != null) break;
                    }
                    if (controller == null || !controller.StartSession(OnResult))
                        throw new InvalidOperationException("The Tap Counter controller is missing or unavailable.");
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"[MinigameStarter] Could not start: {exception.Message}");
                    notification = "Tap Counter could not start.";
                    Close();
                }
            }

            private void OnResult(MinigameStarterResult result)
            {
                if (finished || closing) return;
                notification = result.Completed ? $"Tap Counter: {result.Taps} taps." : "Tap Counter cancelled.";
                Close();
            }

            public void Close()
            {
                if (finished) return;
                closing = true;
                if (loading != null || unloading != null) return;
                if (controller != null)
                {
                    MinigameStarterController current = controller;
                    controller = null;
                    current.CloseSession();
                }
                if (sceneWasLoaded && scene.IsValid() && scene.isLoaded)
                {
                    try
                    {
                        unloading = SceneManager.UnloadSceneAsync(scene);
                        if (unloading != null)
                        {
                            unloading.completed += OnUnloaded;
                            return;
                        }
                        Debug.LogWarning("[MinigameStarter] Scene unload did not start.");
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning($"[MinigameStarter] Scene unload failed: {exception.Message}");
                    }
                }
                Finish();
            }

            private void OnUnloaded(AsyncOperation operation)
            {
                unloading = null;
                Finish();
            }

            private void OnSceneUnloaded(Scene unloaded)
            {
                if (sceneWasLoaded && unloaded == scene) Finish();
            }

            private void Finish()
            {
                if (finished) return;
                finished = true;
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                if (captured)
                {
                    for (int i = 0; i < controls.Count; i++)
                    {
                        Behaviour control = controls[i];
                        if (control == null) continue;
                        if (control is FirstPersonLook look) look.SuppressEscapeThisFrame();
                        control.enabled = previousEnabled[i];
                    }
                    Cursor.lockState = previousCursorLock;
                    Cursor.visible = previousCursorVisible;
                    controls.Clear();
                    previousEnabled.Clear();
                    captured = false;
                }
                onClosed?.Invoke(this);
                if (!string.IsNullOrEmpty(notification) && Application.isPlaying)
                    SystemNotificationUI.Show(notification, 4f);
            }
        }
    }
}
