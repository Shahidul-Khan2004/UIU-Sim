using System;

namespace UIU.Simulator.Features.MinigameStarter
{
    public enum MinigameStarterState { Playing, Completed, Cancelled }

    public readonly struct MinigameStarterResult
    {
        public bool Completed { get; }
        public int Taps { get; }

        public MinigameStarterResult(bool completed, int taps)
        {
            Completed = completed;
            Taps = taps;
        }
    }

    /// <summary>Game rules only: this class does not know about scenes, input, UI, or networking.</summary>
    public sealed class MinigameStarterSimulation
    {
        public MinigameStarterState State { get; private set; } = MinigameStarterState.Playing;
        public int Taps { get; private set; }
        public int Goal { get; }
        public MinigameStarterResult Result => new MinigameStarterResult(State == MinigameStarterState.Completed, Taps);

        public MinigameStarterSimulation(int goal)
        {
            if (goal < 1) throw new ArgumentOutOfRangeException(nameof(goal));
            Goal = goal;
        }

        public void Tap()
        {
            if (State != MinigameStarterState.Playing) return;
            Taps++;
            if (Taps >= Goal) State = MinigameStarterState.Completed;
        }

        public void Cancel()
        {
            if (State == MinigameStarterState.Playing) State = MinigameStarterState.Cancelled;
        }
    }
}
