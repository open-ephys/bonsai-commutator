using System;
using System.ComponentModel;
using System.Numerics;
using System.Reactive.Linq;
using Bonsai;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// Specifies the values produced by <see cref="QuaternionToTwist"/>.
    /// </summary>
    public enum TwistOutput
    {
        /// <summary>
        /// The twist that has occurred since the previous measurement.
        /// </summary>
        Change,

        /// <summary>
        /// The total twist that has occurred since the first measurement.
        /// </summary>
        Total
    }

    /// <summary>
    /// Calculates the twist of a tether about its own axis from a sequence of 3D rotation measurements.
    /// </summary>
    /// <remarks>
    /// Successive measurements must be less than half a turn apart.
    /// </remarks>
    [Description("Calculates the twist of a tether about its own axis from a sequence of 3D rotation measurements.")]
    public class QuaternionToTwist : Combinator<Quaternion, double>
    {
        /// <summary>
        /// Gets or sets the direction vector specifying the axis relative to the headstage where the tether is connected.
        /// </summary>
        /// <remarks>
        /// This vector should point, using the reference frame of the device producing rotation measurements, 
        /// in the direction that the tether exits the headstage. Note that negating both this vector and
        /// <see cref="CommutatorAxis"/> will result in negating the direction of twisting.
        /// </remarks>
        [Category(Definitions.ConfigurationCategory)]
        [TypeConverter(typeof(NumericRecordConverter))]
        [Description("The direction vector specifying the axis relative to the headstage where the tether is connected.")]
        public Vector3 HeadstageAxis { get; set; } = Vector3.UnitZ;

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
        /// Gets or sets the direction vector specifying the axis representing the direction in which the tether is plugged into the commutator.
        /// </summary>
        /// <remarks>
        /// This vector should point, using the global reference frame, in the direction that the tether enters the rotating
        /// element of the commutator. For a usual vertical, upright mounting, this would be Z. 
        /// </remarks>
        [Category(Definitions.ConfigurationCategory)]
        [TypeConverter(typeof(NumericRecordConverter))]
        [Description("The direction vector specifying the axis representing the direction in which the tether is plugged into the commutator.")]
        public Vector3 CommutatorAxis { get; set; } = Vector3.UnitZ;

        /// <summary>
        /// Gets or sets the cosine of the angle between the headstage and commutator axes at or below which
        /// the twist is held.
        /// </summary>
        /// <remarks>
        /// Twist is undefined when the two axes are exactly opposite, and changes abruptly near that
        /// orientation. Once the headstage leaves this region, the total resumes at the value nearest to
        /// the one that was held, which can differ from the true twist by a whole number of turns.
        /// </remarks>
        [Category(Definitions.ConfigurationCategory)]
        [Range(-0.9999, 0.5)]
        [Editor(DesignTypes.SliderEditor, DesignTypes.UITypeEditor)]
        [Description("The cosine of the angle between the headstage and commutator axes at or below which the twist is held.")]
        public double FallbackThreshold { get; set; } = -0.9;

        /// <summary>
        /// Gets or sets a value specifying whether to produce changes in twist or the total twist.
        /// </summary>
        [Category(Definitions.ConfigurationCategory)]
        [Description("Specifies whether to produce changes in twist or the total twist.")]
        public TwistOutput Output { get; set; } = TwistOutput.Change;

        /// <summary>
        /// Calculates the twist between <see cref="HeadstageAxis"/> and <see cref="CommutatorAxis"/> for
        /// each rotation measurement in the input sequence.
        /// </summary>
        /// <param name="source">The sequence of rotation measurements.</param>
        /// <returns>The sequence of twist values, in units of turns.</returns>
        public override IObservable<double> Process(IObservable<Quaternion> source)
        {
            return Observable.Defer(() =>
            {
                var tracker = new TwistTracker();
                return source.Select(rotation =>
                {
                    var previous = tracker.Total;
                    tracker.Update(rotation, HeadstageAxis, CommutatorAxis, FallbackThreshold);
                    return Output == TwistOutput.Total ? tracker.Total : tracker.Total - previous;
                });
            });
        }
    }
}
