using UnityEngine;
using UnityEngine.InputSystem;

namespace UIU.Simulator.Features.MinigameStarter
{
    /// <summary>Test-scene host only. The game scene does not need this component.</summary>
    [RequireComponent(typeof(MinigameStarterController))]
    public sealed class MinigameStarterTestHarness : MonoBehaviour
    {
        private MinigameStarterController controller;
        private bool finished;

        private void Start() { controller = GetComponent<MinigameStarterController>(); StartRun(); }
        private void Update()
        {
            if (finished && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) StartRun();
        }
        private void StartRun()
        {
            finished = false;
            controller.CloseSession();
            controller.StartSession(OnFinished);
        }
        private void OnFinished(MinigameStarterResult result)
        {
            finished = true;
            controller.SetFooter("Press R to restart");
            Debug.Log(result.Completed ? $"[MinigameStarter] Completed: {result.Taps} taps." : "[MinigameStarter] Cancelled.");
        }
    }
}
