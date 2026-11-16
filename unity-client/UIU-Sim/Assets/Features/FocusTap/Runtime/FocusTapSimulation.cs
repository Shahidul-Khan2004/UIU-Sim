using System;

namespace UIU.Simulator.Features.FocusTap
{
    public enum FocusTapState { Running, Completed, Cancelled }

    public readonly struct FocusTapResult
    {
        public bool Completed { get; }
        public float Score { get; }
        public int Hits { get; }
        public int Attempts { get; }

        public FocusTapResult(bool completed, int hits, int attempts)
        {
            Completed = completed;
            Hits = hits;
            Attempts = attempts;
            Score = completed && attempts > 0 ? (float)hits / attempts : 0f;
        }
    }

    /// <summary>Rules only: no Unity objects, input, scene, or network dependencies.</summary>
    public sealed class FocusTapSimulation
    {
        private readonly float speed;
        private readonly float targetStart;
        private readonly float targetEnd;
        private double travel;

        public FocusTapState State { get; private set; } = FocusTapState.Running;
        public int TotalAttempts { get; }
        public int Attempts { get; private set; }
        public int Hits { get; private set; }
        public float Position => (float)(travel <= 1d ? travel : 2d - travel);
        public bool LastHit { get; private set; }
        public FocusTapResult Result => new FocusTapResult(State == FocusTapState.Completed, Hits, Attempts);

        public FocusTapSimulation(int totalAttempts, float speed, float targetStart, float targetEnd)
        {
            if (totalAttempts < 1) throw new ArgumentOutOfRangeException(nameof(totalAttempts));
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed));
            if (float.IsNaN(targetStart) || float.IsNaN(targetEnd) || targetStart < 0f || targetEnd > 1f || targetStart >= targetEnd)
                throw new ArgumentOutOfRangeException(nameof(targetStart));
            TotalAttempts = totalAttempts;
            this.speed = speed;
            this.targetStart = targetStart;
            this.targetEnd = targetEnd;
        }

        public void Advance(float seconds)
        {
            if (State != FocusTapState.Running || float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) return;
            travel = (travel + (double)speed * seconds) % 2d;
        }

        public void Attempt()
        {
            if (State != FocusTapState.Running) return;
            LastHit = Position >= targetStart && Position <= targetEnd;
            Attempts++;
            if (LastHit) Hits++;
            if (Attempts == TotalAttempts) State = FocusTapState.Completed;
        }

        public void Cancel()
        {
            if (State == FocusTapState.Running) State = FocusTapState.Cancelled;
        }
    }
}
