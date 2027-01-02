using System;
using System.ComponentModel;
using System.IO.Ports;
using System.Reactive.Linq;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// An operator that turns an Open Ephys commutator by the number of turns in each element of the
    /// input sequence and produces the sequence of JSON-encoded commands sent to the commutator.
    /// </summary>
    [Description("Turns an Open Ephys commutator by the number of turns in each input value, using a serial port.")]
    public class SerialCommutator : SerialCommutatorBase
    {
        internal override IObservable<string> CreateCommands(SerialPort port, IObservable<string> settings, IObservable<double> values)
        {
            return settings.Merge(CreateTurnCommands(values));
        }

        internal static IObservable<string> CreateTurnCommands(IObservable<double> turns)
        {
            return turns.Where(x => x != 0).Select(x => FormatCommand("turn", x));
        }
    }
}
