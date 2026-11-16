using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UIU.Simulator.Features.FocusTap
{
    /// <summary>Owns one scene-local session. The caller owns loading/unloading the scene.</summary>
    [DisallowMultipleComponent]
    public sealed class FocusTapController : MonoBehaviour
    {
        [SerializeField, Min(1)] private int attempts = 5;
        [SerializeField, Min(0.1f)] private float speed = 0.65f;
        [SerializeField, Range(0f, 0.99f)] private float targetStart = 0.4f;
        [SerializeField, Range(0.01f, 1f)] private float targetEnd = 0.6f;

        private FocusTapSimulation simulation;
        private Action<FocusTapResult> onFinished;
        private GameObject canvasObject;
        private RectTransform marker;
        private TextMeshProUGUI status;
        private TextMeshProUGUI feedback;
        private TextMeshProUGUI footer;
        private bool inputReleased;
        private int openedFrame;
        private const float TrackWidth = 800f;

        public FocusTapSimulation Simulation => simulation;

        /// <summary>Starts a new run. The result callback fires at most once.</summary>
        public bool StartSession(Action<FocusTapResult> finished)
        {
            if (!isActiveAndEnabled || simulation != null) return false;
            int safeAttempts = Mathf.Max(1, attempts);
            float safeSpeed = float.IsNaN(speed) || float.IsInfinity(speed) ? 0.65f : Mathf.Max(0.1f, speed);
            float start = float.IsNaN(targetStart) ? 0.4f : Mathf.Clamp(targetStart, 0f, 0.99f);
            float end = float.IsNaN(targetEnd) ? 0.6f : Mathf.Clamp(targetEnd, start + 0.01f, 1f);
            simulation = new FocusTapSimulation(safeAttempts, safeSpeed, start, end);
            onFinished = finished;
            BuildUi(start, end);
            inputReleased = false;
            openedFrame = Time.frameCount;
            Render();
            return true;
        }

        private void Update()
        {
            if (simulation == null || simulation.State != FocusTapState.Running || Time.frameCount <= openedFrame) return;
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
            if (!inputReleased)
            {
                inputReleased = !held;
                return;
            }
            simulation.Advance(Time.unscaledDeltaTime);
            if (pressed)
            {
                simulation.Attempt();
                feedback.text = simulation.LastHit ? "HIT!" : "MISS";
                feedback.color = simulation.LastHit ? new Color(0.35f, 0.95f, 0.65f) : new Color(1f, 0.55f, 0.45f);
            }
            Render();
            if (simulation.State == FocusTapState.Completed) DeliverResult();
        }

        public void CancelSession()
        {
            if (simulation == null || simulation.State != FocusTapState.Running) return;
            simulation.Cancel();
            Render();
            DeliverResult();
        }

        /// <summary>Cancels an unfinished run and removes all feature-owned UI.</summary>
        public void CloseSession()
        {
            if (simulation == null) return;
            simulation.Cancel();
            FocusTapResult result = simulation.Result;
            Action<FocusTapResult> callback = onFinished;
            onFinished = null;
            simulation = null;
            if (canvasObject != null)
            {
                canvasObject.SetActive(false);
                if (Application.isPlaying) Destroy(canvasObject); else DestroyImmediate(canvasObject);
                canvasObject = null;
            }
            marker = null;
            status = null;
            feedback = null;
            footer = null;
            callback?.Invoke(result);
        }

        /// <summary>Allows a host to display its own next-step instructions.</summary>
        public void SetFooter(string message)
        {
            if (footer != null) footer.text = message;
        }

        private void OnDisable() => CloseSession();

        private void DeliverResult()
        {
            Action<FocusTapResult> callback = onFinished;
            onFinished = null;
            callback?.Invoke(simulation.Result);
        }

        private void Render()
        {
            if (simulation == null || marker == null) return;
            marker.anchoredPosition = new Vector2((simulation.Position - 0.5f) * TrackWidth, 0f);
            if (simulation.State == FocusTapState.Completed)
                status.text = $"Complete! {simulation.Hits} / {simulation.Attempts} hits  •  Score: {simulation.Result.Score:P0}";
            else if (simulation.State == FocusTapState.Cancelled)
                status.text = "Session cancelled.";
            else
                status.text = $"Attempt {simulation.Attempts + 1} / {simulation.TotalAttempts}    •    Hits: {simulation.Hits}";
        }

        private void BuildUi(float start, float end)
        {
            RectTransform canvasRect = CreateRect(transform, "FocusTapCanvas", Vector2.zero, Vector2.zero);
            canvasObject = canvasRect.gameObject;
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 245;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 800f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform background = CreateRect(canvasRect, "Background", Vector2.zero, Vector2.zero);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            background.gameObject.AddComponent<Image>().color = new Color(0.035f, 0.045f, 0.075f, 1f);
            Label(canvasRect, "Title", "FOCUS TAP", new Vector2(0f, 240f), 46f, new Color(1f, 0.65f, 0.3f));
            Label(canvasRect, "Instructions", "Press SPACE, click or tap when the marker is in the green zone.", new Vector2(0f, 160f), 24f, Color.white);
            RectTransform track = CreateRect(canvasRect, "Track", Vector2.zero, new Vector2(TrackWidth, 48f));
            track.gameObject.AddComponent<Image>().color = new Color(0.24f, 0.28f, 0.36f);
            RectTransform target = CreateRect(track, "Target", new Vector2(((start + end) * 0.5f - 0.5f) * TrackWidth, 0f), new Vector2((end - start) * TrackWidth, 48f));
            target.gameObject.AddComponent<Image>().color = new Color(0.2f, 0.72f, 0.46f);
            marker = CreateRect(track, "Marker", Vector2.zero, new Vector2(10f, 76f));
            marker.gameObject.AddComponent<Image>().color = Color.white;
            status = Label(canvasRect, "Status", "", new Vector2(0f, -110f), 28f, Color.white);
            feedback = Label(canvasRect, "Feedback", "", new Vector2(0f, -160f), 30f, Color.white);
            footer = Label(canvasRect, "Cancel", "ESC — cancel", new Vector2(0f, -260f), 20f, new Color(0.75f, 0.78f, 0.84f));
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string text, Vector2 position, float size, Color color)
        {
            RectTransform rect = CreateRect(parent, name, position, new Vector2(1100f, 60f));
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }
    }
}
