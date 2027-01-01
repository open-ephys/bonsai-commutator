using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO.Ports;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Text.RegularExpressions;
using Bonsai;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// Specifies how <see cref="SerialCommutator"/> interprets its input.
    /// </summary>
    public enum MotionMode
    {
        /// <summary>
        /// Each value is a number of turns to add to the commutator's target.
        /// </summary>
        Relative,

        /// <summary>
        /// Each value is the total number of turns. The first value corresponds to the commutator's
        /// position when the sequence starts.
        /// </summary>
        Absolute
    }

    /// <summary>
    /// An operator that controls an Open Ephys commutator by writing a JSON-encoded motion command for each
    /// element of the input sequence to the commutator and produces the JSON command sequence.
    /// </summary>
    [Description("Controls an Open Ephys commutator using a serial port.")]
    public class SerialCommutator : Combinator<double, string>
    {

        const int ReportTimeout = 1000; // ms

        readonly BehaviorSubject<bool> enabled = new(true);
        readonly BehaviorSubject<bool> led = new(true);

        /// <summary>
        /// Gets or sets the name of the serial port.
        /// </summary>
        [Category(Definitions.ConfigurationCategory)]
        [TypeConverter(typeof(PortNameConverter))]
        [Description("The name of the serial port.")]
        public string? PortName { get; set; }

        /// <summary>
        /// Gets or sets the commutator enable state.
        /// </summary>
        /// <remarks>
        /// If true, the commutator will activate the motor and respond to turn commands. If false,
        /// the motor driver will be deactivated and motion commands will be ignored.
        /// </remarks>
        [Category(Definitions.AcquisitionCategory)]
        [Description("If true, the commutator will be enabled. If false, it will disable the motor and ignore motion commands.")]
        public bool Enable
        {
            get => enabled.Value;
            set => enabled.OnNext(value);
        }

        /// <summary>
        /// Gets or sets the commutator indication LED enable state.
        /// </summary>
        /// <remarks>
        /// If true, the commutator indication LED turn on. If false, the indication LED will turn
        /// off.
        /// </remarks>
        [Category(Definitions.AcquisitionCategory)]
        [Description("If true, the commutator indication LED turn on. If false, the indication LED will turn off.")]
        public bool EnableLed
        {
            get => led.Value;
            set => led.OnNext(value);
        }

        /// <summary>
        /// Gets or sets a value specifying whether the input is a sequence of relative turns or of
        /// absolute positions.
        /// </summary>
        /// <remarks>
        /// In absolute mode, a command that the commutator does not execute is corrected by the next one.
        /// This requires firmware that supports position commands. Otherwise, the differences between
        /// successive positions are sent as turn commands.
        /// </remarks>
        [Category(Definitions.ConfigurationCategory)]
        [Description("Specifies whether the input is a sequence of relative turns or of absolute positions.")]
        public MotionMode MotionMode { get; set; } = MotionMode.Relative;

        /// <summary>
        /// Writes a JSON-encoded motion command for each element of the input sequence, as well as
        /// configuration property values, to a serial port.
        /// </summary>
        /// <remarks>
        /// A motion command will not be produced for input values that are NaN or infinity, or that do
        /// not cause motion.
        /// </remarks>
        /// <param name="source">
        /// A sequence of motor turns or positions, depending on <see cref="MotionMode"/>, in units of
        /// full rotations.
        /// </param>
        /// <returns>A sequence of JSON-encoded commands sent to the commutator.</returns>
        public override IObservable<string> Process(IObservable<double> source)
        {
            return Observable.Using(
                () =>
                {
                    var s = new SerialPort(PortName);
                    s.Open();
                    return s;
                },
                s =>
                {
                    var values = source.Where(x => !double.IsNaN(x) && !double.IsInfinity(x));
                    var motionCommands = MotionMode == MotionMode.Relative
                        ? CreateTurnCommands(values)
                        : CreatePositionCommands(values, SupportsPosition(s));
                    var enabledCommands = enabled.Select(x => x ? "true" : "false").Select(x => $"{{enable:{x}}}");
                    var ledCommands = led.Select(x => x ? "true" : "false").Select(x => $"{{led:{x}}}");

                    // The motor must be enabled before it can accept motion commands
                    return enabledCommands
                        .Merge(ledCommands)
                        .Merge(motionCommands)
                        .Do(command => s.Write(command + "\n"));
                }
            );
        }

        internal static IObservable<string> CreateTurnCommands(IObservable<double> turns)
        {
            return turns.Where(x => x != 0).Select(x => FormatCommand("turn", x));
        }

        internal static IObservable<string> CreatePositionCommands(IObservable<double> positions, bool supportsPosition)
        {
            positions = positions.DistinctUntilChanged();
            return supportsPosition
                ? positions.Select((x, i) => FormatCommand(i == 0 ? "reference" : "position", x))
                : CreateTurnCommands(positions.Buffer(2, 1).Where(x => x.Count == 2).Select(x => x[1] - x[0]));
        }

        static string FormatCommand(string name, double value)
        {
            return $"{{{name}:{value.ToString(CultureInfo.InvariantCulture)}}}";
        }

        // Firmware that supports position commands includes a protocol version in its report
        static bool SupportsPosition(SerialPort port)
        {
            // The controller only sends data while DTR is set. Clearing it afterwards means that
            // messages that are never read cannot fill the controller's output buffer.
            port.DtrEnable = true;
            try
            {
                port.DiscardInBuffer();
                port.Write("{print:true}\n");

                var timer = Stopwatch.StartNew();
                while (timer.ElapsedMilliseconds < ReportTimeout)
                {
                    port.ReadTimeout = Math.Max(1, ReportTimeout - (int)timer.ElapsedMilliseconds);
                    var line = port.ReadLine();
                    if (line.Contains("\"gear_ratio\""))
                        return Regex.IsMatch(line, "\"protocol\"\\s*:\\s*[1-9]");
                }
            }
            catch (TimeoutException) { }
            finally { port.DtrEnable = false; }

            return false;
        }
    }
}
