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

        // The twist of each step is approximate when the headstage is tilted
        const double TiltedTolerance = 1e-2;

        static Quaternion Rotation(Vector3 axis, double degrees)
        {
            return Quaternion.CreateFromAxisAngle(axis, (float)(degrees * Math.PI / 180));
        }

        static IList<double> Process(QuaternionToTwist twist, IEnumerable<Quaternion> orientations)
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
            Assert.AreEqual(-2, result.Sum(), TiltedTolerance);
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
    }
}
