using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO.Ports;
using System.Reactive;
using System.Reactive.Linq;
using System.Text.RegularExpressions;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// An operator that moves an Open Ephys commutator to the total number of turns in each element of
    /// the input sequence and produces the sequence of JSON-encoded commands sent to the commutator.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first input value corresponds to the commutator's position when the sequence starts.
    /// </para>
    /// <para>
    /// The commutator is asked for a status report, and no other commands are sent until it arrives.
    /// The commutator then moves to the latest input value.
    /// </para>
    /// <para>
    /// If the report shows that the firmware supports position commands, a command that the commutator
    /// does not execute is corrected by the next one. Otherwise, the differences between successive
    /// positions are sent as turn commands.
    /// </para>
    /// </remarks>
    [Description("Moves an Open Ephys commutator to the total number of turns in each input value, using a serial port.")]
    public class SerialCommutatorPosition : SerialCommutatorBase
    {
        // The controller ignores requests while its buttons are in use
        static readonly TimeSpan ReportRequestInterval = TimeSpan.FromSeconds(1);

        internal override IObservable<string> CreateCommands(SerialPort port, IObservable<string> settings, IObservable<double> values)
        {
            // The controller only sends data while DTR is set. Clearing it afterwards means that
            // messages that are never read cannot fill the controller's output buffer.
            port.DtrEnable = true;
            return FindPositionSupport(ReadText(port))
                .Do(_ => port.DtrEnable = false)
                .Publish(supportsPosition => Observable
                    .Timer(TimeSpan.Zero, ReportRequestInterval)
                    .Select(_ => "{print:true}")
                    .TakeUntil(supportsPosition)
                    .Merge(supportsPosition.SelectMany(_ => settings))
                    .Merge(CreatePositionCommands(values, supportsPosition)));
        }

        /// <summary>
        /// Creates motion commands from a sequence of positions, starting when it is known whether the
        /// firmware supports position commands.
        /// </summary>
        internal static IObservable<string> CreatePositionCommands(IObservable<double> positions, IObservable<bool> supportsPosition)
        {
            return Observable.Defer(() =>
            {
                double? sent = null;
                return positions
                    .Scan((First: double.NaN, Latest: double.NaN), (x, position) =>
                        (double.IsNaN(x.First) ? position : x.First, position))
                    .CombineLatest(supportsPosition, (x, supported) => (x.First, x.Latest, Supported: supported))
                    .SelectMany(x =>
                    {
                        var commands = new List<string>();
                        if (sent == null && x.Supported)
                            commands.Add(FormatCommand("reference", x.First));

                        var previous = sent ?? x.First;
                        if (x.Latest != previous)
                            commands.Add(x.Supported
                                ? FormatCommand("position", x.Latest)
                                : FormatCommand("turn", x.Latest - previous));

                        sent = x.Latest;
                        return commands;
                    });
            });
        }

        /// <summary>
        /// Finds the first status report in the text received from the controller and produces a value
        /// indicating whether its firmware supports position commands.
        /// </summary>
        internal static IObservable<bool> FindPositionSupport(IObservable<string> text)
        {
            // Firmware that supports position commands includes a protocol version in its report
            return text
                .Scan(string.Empty, (received, x) => received + x)
                .Select(received => Regex.Match(received, @"\{[^{}]*""firmware""[^{}]*\}"))
                .Where(report => report.Success)
                .Select(report => Regex.IsMatch(report.Value, @"""protocol""\s*:\s*[1-9]"))
                .Take(1);
        }

        static IObservable<string> ReadText(SerialPort port)
        {
            return Observable
                .FromEventPattern<SerialDataReceivedEventHandler, SerialDataReceivedEventArgs>(
                    handler => port.DataReceived += handler,
                    handler => port.DataReceived -= handler)
                .Select(_ => Unit.Default)
                .Merge(Observable.Return(Unit.Default))
                .Select(_ => port.ReadExisting());
        }
    }
}
