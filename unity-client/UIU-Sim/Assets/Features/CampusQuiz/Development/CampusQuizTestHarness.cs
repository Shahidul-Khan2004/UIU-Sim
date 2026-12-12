using UnityEngine;
using UnityEngine.InputSystem;

namespace UIU.Simulator.Features.CampusQuiz
{
    /// <summary>Test-scene host only. The game scene does not need this component.</summary>
    [RequireComponent(typeof(CampusQuizController))]
    public sealed class CampusQuizTestHarness : MonoBehaviour
    {
        private CampusQuizController controller;
        private bool finished;

        private void Start() { controller = GetComponent<CampusQuizController>(); StartRun(); }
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
        private void OnFinished(CampusQuizResult result)
        {
            finished = true;
            controller.SetFooter("Press R to restart");
            Debug.Log(result.Completed ? $"[CampusQuiz] Completed: {result.Taps} taps." : "[CampusQuiz] Cancelled.");
        }
    }
}
