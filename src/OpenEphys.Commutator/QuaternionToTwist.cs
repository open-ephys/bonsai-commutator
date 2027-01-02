using System;
using System.ComponentModel;
using System.Numerics;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// Calculates the twist of a tether about its own axis that has occurred between successive 3D
    /// rotation measurements.
    /// </summary>
    /// <remarks>
    /// Successive measurements must be less than half a turn apart. Property values are read when the
    /// sequence starts.
    /// </remarks>
    [Description("Calculates the twist of a tether about its own axis that has occurred between successive 3D rotation measurements.")]
    public class QuaternionToTwist : TwistCombinator
    {
        /// <summary>
        /// Gets or sets the headstage axis using the name of this property in workflows saved by
        /// versions before 0.3.
        /// </summary>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public Vector3 RotationAxis
        {
            get => HeadstageAxis;
            set => HeadstageAxis = value;
        }

        /// <summary>
        /// Gets a value indicating whether <see cref="RotationAxis"/> should be serialized.
        /// </summary>
        /// <returns>Always <see langword="false"/>.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public bool ShouldSerializeRotationAxis() => false;

        /// <summary>
        /// Calculates the twist that has occurred since the previous measurement for each rotation
        /// measurement in the input sequence.
        /// </summary>
        /// <param name="source">The sequence of rotation measurements.</param>
        /// <returns>The sequence of changes in twist, in units of turns.</returns>
        public override IObservable<double> Process(IObservable<Quaternion> source)
        {
            return Track(source, (tracker, rotation) =>
            {
                var previous = tracker.Total;
                tracker.Update(rotation);
                return tracker.Total - previous;
            });
        }
    }
}
