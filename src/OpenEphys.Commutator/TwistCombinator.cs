using System;
using System.ComponentModel;
using System.Numerics;
using System.Reactive.Linq;
using Bonsai;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// Provides the base class for operators that calculate the twist of a tether about its own axis
    /// from a sequence of 3D rotation measurements.
    /// </summary>
    /// <remarks>
    /// Successive measurements must be less than half a turn apart. Property values are read when the
    /// sequence starts.
    /// </remarks>
    public abstract class TwistCombinator : Combinator<Quaternion, double>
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

        internal IObservable<double> Track(IObservable<Quaternion> source, Func<TwistTracker, Quaternion, double> selector)
        {
            return Observable.Defer(() =>
            {
                var tracker = new TwistTracker(HeadstageAxis, CommutatorAxis, FallbackThreshold);
                return source.Select(rotation => selector(tracker, rotation));
            });
        }
    }
}
