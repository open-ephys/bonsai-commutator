using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace OpenEphys.Commutator.Tests
{
    [TestClass]
    public class SerialCommutatorPositionTests
    {
        const string Report = "{\"gear_ratio\":2,\"firmware\":\"0.1.0\",\"enable\":true}\r\n";
        const string ReportWithProtocol = "{\"firmware\":\"0.2.0\",\"protocol\":1,\"enable\":true}\r\n";
        const string TeensyReport = "{\"type\":\"SPI Rev. A\",\"firmware\":\"1.6.0\",\"led\":true}";

        static List<string> Send(bool supportsPosition, double[] before, double[] after)
        {
            var commands = new List<string>();
            using var positions = new Subject<double>();
            using var support = new Subject<bool>();
            using var subscription = SerialCommutatorPosition
                .CreatePositionCommands(positions, support)
                .Subscribe(commands.Add);

            foreach (var x in before) positions.OnNext(x);
            Assert.AreEqual(0, commands.Count, "Commands were sent before the report arrived.");
            support.OnNext(supportsPosition);
            support.OnCompleted();
            foreach (var x in after) positions.OnNext(x);
            return commands;
        }

        [TestMethod]
        public void CreatePositionCommands_Supported_StartsWithReference()
        {
            CollectionAssert.AreEqual(
                new[] { "{reference:0}", "{position:0.5}", "{position:-1.25}" },
                Send(true, new double[0], new[] { 0, 0, 0.5, 0.5, -1.25 }));
        }

        [TestMethod]
        public void CreatePositionCommands_NotSupported_SendsDifferencesAsTurns()
        {
            CollectionAssert.AreEqual(
                new[] { "{turn:0.5}", "{turn:-1.25}" },
                Send(false, new double[0], new[] { 2, 2, 2.5, 2.5, 1.25 }));
        }

        [TestMethod]
        public void CreatePositionCommands_Supported_CatchesUpWhenReportArrives()
        {
            CollectionAssert.AreEqual(
                new[] { "{reference:2}", "{position:3}", "{position:3.5}" },
                Send(true, new[] { 2, 2.5, 3 }, new[] { 3, 3.5 }));
        }

        [TestMethod]
        public void CreatePositionCommands_NotSupported_CatchesUpWhenReportArrives()
        {
            CollectionAssert.AreEqual(
                new[] { "{turn:1}", "{turn:0.5}" },
                Send(false, new[] { 2, 2.5, 3 }, new[] { 3, 3.5 }));
        }

        [TestMethod]
        [DataRow(ReportWithProtocol, true)]
        [DataRow(Report, false)]
        [DataRow(TeensyReport, false)]
        public void FindPositionSupport_Report_DependsOnProtocol(string report, bool expected)
        {
            // Text arrives in pieces, and can start with the end of an earlier message
            var text = ("led\":true}\r\n{\"error\":1}\r\n" + report).Select(c => c.ToString()).ToObservable();
            CollectionAssert.AreEqual(
                new[] { expected },
                SerialCommutatorPosition.FindPositionSupport(text).ToEnumerable().ToArray());
        }

        [TestMethod]
        public void FindPositionSupport_IncompleteReport_ProducesNothing()
        {
            var text = Observable.Return(ReportWithProtocol.Substring(0, 30));
            Assert.IsFalse(SerialCommutatorPosition.FindPositionSupport(text).ToEnumerable().Any());
        }
    }
}
