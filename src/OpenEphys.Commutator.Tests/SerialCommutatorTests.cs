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
    }
}
