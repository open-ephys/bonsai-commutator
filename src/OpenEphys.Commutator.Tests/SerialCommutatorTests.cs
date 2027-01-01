using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace OpenEphys.Commutator.Tests
{
    [TestClass]
    public class SerialCommutatorTests
    {
        static string[] Collect(IObservable<string> commands)
        {
            return commands.ToEnumerable().ToArray();
        }

        [TestMethod]
        public void CreateTurnCommands_SkipsZeroTurns()
        {
            var turns = new[] { 0, 0.5, 0, -1.25 }.ToObservable();
            CollectionAssert.AreEqual(
                new[] { "{turn:0.5}", "{turn:-1.25}" },
                Collect(SerialCommutator.CreateTurnCommands(turns)));
        }

        [TestMethod]
        public void CreatePositionCommands_Supported_StartsWithReference()
        {
            var positions = new[] { 0, 0, 0.5, 0.5, -1.25 }.ToObservable();
            CollectionAssert.AreEqual(
                new[] { "{reference:0}", "{position:0.5}", "{position:-1.25}" },
                Collect(SerialCommutator.CreatePositionCommands(positions, supportsPosition: true)));
        }

        [TestMethod]
        public void CreatePositionCommands_NotSupported_SendsDifferencesAsTurns()
        {
            var positions = new[] { 2, 2, 2.5, 2.5, 1.25 }.ToObservable();
            CollectionAssert.AreEqual(
                new[] { "{turn:0.5}", "{turn:-1.25}" },
                Collect(SerialCommutator.CreatePositionCommands(positions, supportsPosition: false)));
        }
    }
}
