using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UIU.Simulator.Features.MinigameStarter
{
    /// <summary>Scene-local presentation and input. A host starts and closes each session.</summary>
    [DisallowMultipleComponent]
    public sealed class MinigameStarterController : MonoBehaviour
    {
        [SerializeField, Min(1)] private int tapsToWin = 5;
        private MinigameStarterSimulation simulation;
        private Action<MinigameStarterResult> onFinished;
        private GameObject canvasRoot;
        private TextMeshProUGUI status, footer;
        private bool inputReleased;
        private int openedFrame;

        public MinigameStarterSimulation Simulation => simulation;

        public bool StartSession(Action<MinigameStarterResult> finished)
        {
            if (!isActiveAndEnabled || simulation != null) return false;
            simulation = new MinigameStarterSimulation(Mathf.Max(1, tapsToWin));
            onFinished = finished;
            BuildUi();
            inputReleased = false;
            openedFrame = Time.frameCount;
            Render();
            return true;
        }

        private void Update()
        {
            if (simulation == null || simulation.State != MinigameStarterState.Playing || Time.frameCount <= openedFrame) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CancelSession();
                return;
            }
            bool held = (Keyboard.current != null && Keyboard.current.spaceKey.isPressed)
                || (Mouse.current != null && Mouse.current.leftButton.isPressed)
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);
            bool pressed = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
            // The input that opened the scene must be released before it can count as a tap.
            if (!inputReleased) { inputReleased = !held; return; }
            if (pressed) Tap();
        }

        /// <summary>Records one tap. Input handling and test hosts can both call this.</summary>
        public void Tap()
        {
            if (simulation == null || simulation.State != MinigameStarterState.Playing) return;
            simulation.Tap();
            Render();
            if (simulation.State == MinigameStarterState.Completed) DeliverResult();
        }

        public void CancelSession()
        {
            if (simulation == null || simulation.State != MinigameStarterState.Playing) return;
            simulation.Cancel();
            Render();
            DeliverResult();
        }

        public void CloseSession()
        {
            if (simulation == null) return;
            simulation.Cancel();
            MinigameStarterResult result = simulation.Result;
            Action<MinigameStarterResult> callback = onFinished;
            onFinished = null;
            simulation = null;
            if (canvasRoot != null)
            {
                canvasRoot.SetActive(false);
                if (Application.isPlaying) Destroy(canvasRoot); else DestroyImmediate(canvasRoot);
                canvasRoot = null;
            }
            status = footer = null;
            callback?.Invoke(result);
        }

        public void SetFooter(string message) { if (footer != null) footer.text = message; }
        private void OnDisable() => CloseSession();

        private void DeliverResult()
        {
            Action<MinigameStarterResult> callback = onFinished;
            onFinished = null;
            callback?.Invoke(simulation.Result);
        }

        private void Render()
        {
            if (simulation == null || status == null) return;
            status.text = simulation.State == MinigameStarterState.Cancelled ? "Cancelled"
                : simulation.State == MinigameStarterState.Completed ? $"Complete! {simulation.Taps} taps"
                : $"Taps: {simulation.Taps} / {simulation.Goal}";
        }

        private void BuildUi()
        {
            RectTransform rect = CreateRect(transform, "MinigameStarterCanvas", Vector2.zero, Vector2.zero);
            canvasRoot = rect.gameObject;
            Canvas canvas = canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 245;
            CanvasScaler scaler = canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 800f);
            RectTransform background = CreateRect(rect, "Background", Vector2.zero, Vector2.zero);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            background.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.07f, 0.11f, 1f);
            Label(rect, "Title", "TAP COUNTER", new Vector2(0f, 180f), 48f);
            Label(rect, "Instructions", "Press SPACE, click, or tap to count.", new Vector2(0f, 100f), 25f);
            status = Label(rect, "Status", "", Vector2.zero, 40f);
            footer = Label(rect, "Footer", "ESC — cancel", new Vector2(0f, -190f), 22f);
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string text, Vector2 position, float size)
        {
            var label = CreateRect(parent, name, position, new Vector2(1050f, 65f)).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }
    }
}
