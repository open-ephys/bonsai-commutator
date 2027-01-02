using System;
using System.ComponentModel;
using System.Globalization;
using System.IO.Ports;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Bonsai;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// Provides the base class for operators that control an Open Ephys commutator by writing
    /// JSON-encoded commands to a serial port.
    /// </summary>
    public abstract class SerialCommutatorBase : Combinator<double, string>
    {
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
        /// If true, the commutator will activate the motor and respond to motion commands. If false,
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
        /// Writes JSON-encoded motion commands for the elements of the input sequence, as well as
        /// configuration property values, to a serial port.
        /// </summary>
        /// <remarks>
        /// A motion command will not be produced for input values that are NaN or infinity, or that do
        /// not cause motion.
        /// </remarks>
        /// <param name="source">A sequence of motion values in units of full rotations.</param>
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
                    var enabledCommands = enabled.Select(x => x ? "true" : "false").Select(x => $"{{enable:{x}}}");
                    var ledCommands = led.Select(x => x ? "true" : "false").Select(x => $"{{led:{x}}}");
                    return CreateCommands(s, enabledCommands.Merge(ledCommands), values)
                        .Do(command => s.Write(command + "\n"));
                }
            );
        }

        /// <summary>
        /// Creates the sequence of commands to write to the serial port.
        /// </summary>
        /// <param name="port">The open serial port.</param>
        /// <param name="settings">
        /// The commands that apply configuration property values. The motor must be enabled before it
        /// can accept motion commands.
        /// </param>
        /// <param name="values">The finite elements of the input sequence.</param>
        /// <returns>The sequence of JSON-encoded commands.</returns>
        internal abstract IObservable<string> CreateCommands(SerialPort port, IObservable<string> settings, IObservable<double> values);

        internal static string FormatCommand(string name, double value)
        {
            return $"{{{name}:{value.ToString(CultureInfo.InvariantCulture)}}}";
        }
    }
}
