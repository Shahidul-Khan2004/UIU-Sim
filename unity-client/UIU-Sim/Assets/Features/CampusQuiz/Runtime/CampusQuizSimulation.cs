using System;

namespace UIU.Simulator.Features.CampusQuiz
{
    public enum CampusQuizState { Playing, Completed, Cancelled }

    public readonly struct CampusQuizResult
    {
        public bool Completed { get; }
        public int Taps { get; }

        public CampusQuizResult(bool completed, int taps)
        {
            Completed = completed;
            Taps = taps;
        }
    }

    /// <summary>Game rules only: this class does not know about scenes, input, UI, or networking.</summary>
    public sealed class CampusQuizSimulation
    {
        public CampusQuizState State { get; private set; } = CampusQuizState.Playing;
        public int Taps { get; private set; }
        public int Goal { get; }
        public CampusQuizResult Result => new CampusQuizResult(State == CampusQuizState.Completed, Taps);

        public CampusQuizSimulation(int goal)
        {
            if (goal < 1) throw new ArgumentOutOfRangeException(nameof(goal));
            Goal = goal;
        }

        public void Tap()
        {
            if (State != CampusQuizState.Playing) return;
            Taps++;
            if (Taps >= Goal) State = CampusQuizState.Completed;
        }

        public void Cancel()
        {
            if (State == CampusQuizState.Playing) State = CampusQuizState.Cancelled;
        }
    }
}
