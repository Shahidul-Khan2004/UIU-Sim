using NUnit.Framework;
using UIU.Simulator.Features.FocusTap;
using UnityEngine;

namespace UIU.Simulator.Features.FocusTap.Editor
{
    public sealed class FocusTapTests
    {
        [Test]
        public void Attempts_CountHitsAndReturnNormalizedScoreOnceComplete()
        {
            var run = new FocusTapSimulation(4, 1f, 0.4f, 0.6f);
            run.Attempt(); // 0: miss
            run.Advance(0.4f);
            run.Attempt(); // 0.4: inclusive hit
            run.Advance(0.1f);
            run.Attempt(); // 0.5: hit
            run.Advance(0.3f);
            run.Attempt(); // 0.8: miss
            Assert.That(run.State, Is.EqualTo(FocusTapState.Completed));
            Assert.That(run.Result.Completed, Is.True);
            Assert.That(run.Result.Score, Is.EqualTo(0.5f));
            run.Attempt();
            run.Cancel();
            Assert.That(run.Attempts, Is.EqualTo(4));
            Assert.That(run.State, Is.EqualTo(FocusTapState.Completed));
        }

        [Test]
        public void Marker_ReflectsAtBothEndsAndIgnoresInvalidTime()
        {
            var run = new FocusTapSimulation(2, 1f, 0.4f, 0.6f);
            run.Advance(1.25f);
            Assert.That(run.Position, Is.EqualTo(0.75f).Within(0.0001f));
            run.Advance(1f);
            Assert.That(run.Position, Is.EqualTo(0.25f).Within(0.0001f));
            run.Advance(float.NaN);
            run.Advance(float.PositiveInfinity);
            Assert.That(run.Position, Is.EqualTo(0.25f).Within(0.0001f));
        }

        [Test]
        public void Cancel_PreventsFurtherAttemptsAndHasNoCompletedScore()
        {
            var run = new FocusTapSimulation(2, 1f, 0.4f, 0.6f);
            run.Advance(0.5f);
            run.Attempt();
            run.Cancel();
            run.Attempt();
            Assert.That(run.State, Is.EqualTo(FocusTapState.Cancelled));
            Assert.That(run.Attempts, Is.EqualTo(1));
            Assert.That(run.Result.Completed, Is.False);
            Assert.That(run.Result.Score, Is.Zero);
        }

        [Test]
        public void Controller_CleansUpAndRestartDoesNotKeepOldCallbacksOrState()
        {
            var host = new GameObject("Focus Tap test");
            try
            {
                var controller = host.AddComponent<FocusTapController>();
                int firstCallbacks = 0, secondCallbacks = 0;
                Assert.That(controller.StartSession(_ => firstCallbacks++), Is.True);
                var first = controller.Simulation;
                first.Advance(0.5f);
                first.Attempt();
                controller.CancelSession();
                controller.CloseSession();
                Assert.That(firstCallbacks, Is.EqualTo(1));
                Assert.That(host.transform.childCount, Is.Zero);
                Assert.That(controller.StartSession(_ => secondCallbacks++), Is.True);
                Assert.That(controller.Simulation.Attempts, Is.Zero);
                Assert.That(controller.Simulation.Position, Is.Zero);
                controller.CloseSession();
                controller.CloseSession();
                Assert.That(secondCallbacks, Is.EqualTo(1));
                Assert.That(firstCallbacks, Is.EqualTo(1));
                Assert.That(host.transform.childCount, Is.Zero);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
