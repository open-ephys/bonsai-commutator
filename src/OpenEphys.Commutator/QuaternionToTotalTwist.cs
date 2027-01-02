using System;
using System.ComponentModel;
using System.Numerics;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// Calculates the total twist of a tether about its own axis since the first of a sequence of 3D
    /// rotation measurements.
    /// </summary>
    /// <remarks>
    /// Successive measurements must be less than half a turn apart. Property values are read when the
    /// sequence starts.
    /// </remarks>
    [Description("Calculates the total twist of a tether about its own axis since the first of a sequence of 3D rotation measurements.")]
    public class QuaternionToTotalTwist : TwistCombinator
    {
        /// <summary>
        /// Calculates the total twist since the first measurement for each rotation measurement in the
        /// input sequence.
        /// </summary>
        /// <param name="source">The sequence of rotation measurements.</param>
        /// <returns>The sequence of total twist values, in units of turns.</returns>
        public override IObservable<double> Process(IObservable<Quaternion> source)
        {
            return Track(source, (tracker, rotation) =>
            {
                tracker.Update(rotation);
                return tracker.Total;
            });
        }
    }
}
