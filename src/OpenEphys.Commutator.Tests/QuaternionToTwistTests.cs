using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reactive.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace OpenEphys.Commutator.Tests
{
    [TestClass]
    public class QuaternionToTwistTests
    {
        const double Tolerance = 1e-3;

        static Quaternion Rotation(Vector3 axis, double degrees)
        {
            return Quaternion.CreateFromAxisAngle(axis, (float)(degrees * Math.PI / 180));
        }

        static IList<double> Process(TwistCombinator twist, IEnumerable<Quaternion> orientations)
        {
            return twist.Process(orientations.ToObservable()).ToList().Wait();
        }

        // Two turns about the vertical axis, in steps of 10 degrees, starting from an initial orientation
        static IEnumerable<Quaternion> TwoTurns(Quaternion initial)
        {
            return Enumerable.Range(0, 73).Select(i => Rotation(Vector3.UnitZ, 10 * i) * initial);
        }

        [TestMethod]
        public void Process_Stationary_ProducesNoTwist()
        {
            var orientation = Rotation(Vector3.UnitX, 30);
            var result = Process(new QuaternionToTwist(), Enumerable.Repeat(orientation, 5));
            Assert.AreEqual(5, result.Count);
            Assert.IsTrue(result.All(x => Math.Abs(x) < Tolerance));
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(45)]
        [DataRow(90)]
        [DataRow(120)]
        public void Process_TurnsAboutCommutatorAxis_SumToTurns(double tilt)
        {
            var result = Process(new QuaternionToTwist(), TwoTurns(Rotation(Vector3.UnitX, tilt)));
            Assert.AreEqual(-2, result.Sum(), Tolerance);
        }

        [TestMethod]
        public void Process_OppositeTurns_Cancel()
        {
            var turns = TwoTurns(Quaternion.Identity).ToList();
            var result = Process(new QuaternionToTwist(), turns.Concat(Enumerable.Reverse(turns)));
            Assert.AreEqual(0, result.Sum(), Tolerance);
        }

        [TestMethod]
        public void Process_HeadstageAxis_FollowsSensorMounting()
        {
            // The sensor's X axis points up
            var twist = new QuaternionToTwist { HeadstageAxis = Vector3.UnitX };
            var result = Process(twist, TwoTurns(Rotation(Vector3.UnitY, -90)));
            Assert.AreEqual(-2, result.Sum(), Tolerance);
        }

        [TestMethod]
        public void Process_ZeroQuaternion_ProducesNoTwist()
        {
            var orientations = new[] { Quaternion.Identity, default, Rotation(Vector3.UnitZ, 90) };
            var result = Process(new QuaternionToTwist(), orientations);
            Assert.AreEqual(0, result[1]);
            Assert.AreEqual(-0.25, result.Sum(), Tolerance);
        }

        [TestMethod]
        public void Process_EachSubscription_StartsFromItsFirstMeasurement()
        {
            var twist = new QuaternionToTwist();
            var source = Observable.Return(Rotation(Vector3.UnitZ, 90));
            var result = twist.Process(source);
            Assert.AreEqual(0, result.Wait());
            Assert.AreEqual(0, result.Wait());
        }

        [TestMethod]
        public void Process_Total_IsSumOfChanges()
        {
            var turns = TwoTurns(Rotation(Vector3.UnitX, 60)).ToList();
            var changes = Process(new QuaternionToTwist(), turns);
            var totals = Process(new QuaternionToTotalTwist(), turns);
            Assert.AreEqual(-2, totals.Last(), Tolerance);
            Assert.AreEqual(changes.Sum(), totals.Last(), Tolerance);
        }

        [TestMethod]
        [DataRow(30)]
        [DataRow(60)]
        [DataRow(90)]
        [DataRow(120)]
        public void Process_RepeatedWobble_DoesNotDrift(double tilt)
        {
            const int SamplesPerCycle = 10;
            const int Cycles = 600;

            // The headstage axis moves around a cone that is centered on a tilted direction
            var orientations = Enumerable.Range(0, Cycles * SamplesPerCycle + 1).Select(i =>
            {
                var phase = 2 * Math.PI * i / SamplesPerCycle;
                var axis = new Vector3((float)Math.Cos(phase), (float)Math.Sin(phase), 0);
                return Rotation(Vector3.UnitX, tilt) * Rotation(axis, 20);
            });
            var result = Process(new QuaternionToTotalTwist(), orientations);
            for (int i = SamplesPerCycle; i < result.Count; i++)
                Assert.AreEqual(result[i % SamplesPerCycle], result[i], Tolerance);
        }

        [TestMethod]
        public void Process_LongRandomMotion_FollowsTurns()
        {
            var random = new Random(1);
            var yaw = 0.0;
            var yaws = Enumerable.Range(0, 200000).Select(i => i == 0 ? 0 : yaw += (random.NextDouble() - 0.5) * 40).ToList();
            var orientations = yaws.Select((x, i) =>
                Rotation(Vector3.UnitZ, x) * Rotation(Vector3.UnitX, 60 * Math.Sin(0.01 * i)));
            var result = Process(new QuaternionToTotalTwist(), orientations);
            for (int i = 0; i < result.Count; i++)
                Assert.AreEqual(-yaws[i] / 360, result[i], Tolerance);
        }

        [TestMethod]
        public void Process_NegatedQuaternions_ProduceSameTwist()
        {
            var turns = TwoTurns(Rotation(Vector3.UnitX, 40)).Select((x, i) => i % 3 == 0 ? Quaternion.Negate(x) : x);
            var result = Process(new QuaternionToTotalTwist(), turns);
            Assert.AreEqual(-2, result.Last(), Tolerance);
        }

        [TestMethod]
        public void Process_NaN_HoldsTwist()
        {
            var orientations = new[]
            {
                Quaternion.Identity,
                Rotation(Vector3.UnitZ, 90),
                new Quaternion(float.NaN, 0, 0, 1),
                Rotation(Vector3.UnitZ, 180)
            };
            var result = Process(new QuaternionToTotalTwist(), orientations);
            Assert.AreEqual(result[1], result[2]);
            Assert.AreEqual(-0.5, result[3], Tolerance);
        }

        [TestMethod]
        public void Process_OppositeAxes_HoldsTwist()
        {
            var orientations = Enumerable.Range(0, 36).Select(i => Rotation(Vector3.UnitZ, 10 * i) * Rotation(Vector3.UnitX, 180));
            var result = Process(new QuaternionToTotalTwist(), orientations);
            Assert.IsTrue(result.All(x => x == 0));
        }

        [TestMethod]
        public void Process_AxisChangedWhileRunning_KeepsInitialAxis()
        {
            var twist = new QuaternionToTotalTwist();
            var turns = TwoTurns(Quaternion.Identity).Select((x, i) =>
            {
                if (i == 36) twist.HeadstageAxis = Vector3.UnitX;
                return x;
            });
            Assert.AreEqual(-2, Process(twist, turns).Last(), Tolerance);
        }

        [TestMethod]
        public void Process_ZeroAxis_Throws()
        {
            var twist = new QuaternionToTwist { HeadstageAxis = Vector3.Zero };
            Assert.ThrowsException<InvalidOperationException>(() => Process(twist, new[] { Quaternion.Identity }));
        }
    }
}
