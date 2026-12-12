using UnityEngine;
using UnityEngine.InputSystem;

namespace UIU.Simulator.Features.FocusTap
{
    /// <summary>Test-scene host. The game scene does not use this component.</summary>
    [RequireComponent(typeof(FocusTapController))]
    public sealed class FocusTapTestHarness : MonoBehaviour
    {
        private FocusTapController controller;
        private bool finished;

        private void Start()
        {
            controller = GetComponent<FocusTapController>();
            StartRun();
        }

        private void Update()
        {
            if (finished && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                StartRun();
        }

        private void StartRun()
        {
            finished = false;
            controller.CloseSession();
            controller.StartSession(OnFinished);
        }

        private void OnFinished(FocusTapResult result)
        {
            finished = true;
            controller.SetFooter("Press R to restart");
            Debug.Log(result.Completed ? $"[FocusTap] Score: {result.Score:P0} ({result.Hits}/{result.Attempts}). Press R to restart." : "[FocusTap] Cancelled. Press R to restart.");
        }

    }
}
