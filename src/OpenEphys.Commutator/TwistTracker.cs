using System;
using System.Numerics;

namespace OpenEphys.Commutator
{
    /// <summary>
    /// Tracks the total twist of a tether from a sequence of headstage orientations.
    /// </summary>
    /// <remarks>
    /// The twist is calculated from each orientation alone, which determines it up to a whole number of
    /// turns. Previous orientations are only used to select that number, so errors do not accumulate.
    /// </remarks>
    class TwistTracker
    {
        Vector3 headstageAxis;
        Vector3 commutatorAxis;
        Vector3 commutatorDirection;
        Quaternion alignment;
        double? offset;

        /// <summary>
        /// Gets the total twist since the first orientation, in units of turns.
        /// </summary>
        public double Total { get; private set; }

        /// <summary>
        /// Updates the total twist. It is held if the twist is undefined for the orientation.
        /// </summary>
        /// <param name="orientation">The rotation from the headstage to the global reference frame.</param>
        /// <param name="headstageAxis">The direction in which the tether exits the headstage.</param>
        /// <param name="commutatorAxis">The direction in which the tether enters the commutator.</param>
        /// <param name="minimumCosine">
        /// The cosine of the angle between the two axes at or below which the twist is held.
        /// </param>
        public void Update(Quaternion orientation, Vector3 headstageAxis, Vector3 commutatorAxis, double minimumCosine)
        {
            if (offset == null || headstageAxis != this.headstageAxis || commutatorAxis != this.commutatorAxis)
                SetAxes(headstageAxis, commutatorAxis);

            // Split the rotation into a twist about the commutator axis and a tilt away from it.
            // The magnitude of (sine, cosine) is the cosine of half the tilt.
            var rotation = Quaternion.Normalize(orientation) * alignment;
            double sine = Vector3.Dot(new Vector3(rotation.X, rotation.Y, rotation.Z), commutatorDirection);
            double cosine = rotation.W;
            var tiltCosine = 2 * (sine * sine + cosine * cosine) - 1;

            // This is also false for orientations that are zero or NaN
            if (!(tiltCosine > minimumCosine))
                return;

            var twist = -Math.Atan2(sine, cosine) / Math.PI;
            offset ??= twist - Total;
            twist -= offset.Value;
            Total = twist + Math.Round(Total - twist);
        }

        void SetAxes(Vector3 headstageAxis, Vector3 commutatorAxis)
        {
            if (headstageAxis == Vector3.Zero || commutatorAxis == Vector3.Zero)
                throw new InvalidOperationException("The headstage and commutator axes must not be zero.");

            this.headstageAxis = headstageAxis;
            this.commutatorAxis = commutatorAxis;
            commutatorDirection = Vector3.Normalize(commutatorAxis);
            alignment = RotationBetween(commutatorDirection, Vector3.Normalize(headstageAxis));
            offset = null;
        }

        static Quaternion RotationBetween(Vector3 from, Vector3 to)
        {
            var dot = Vector3.Dot(from, to);
            if (dot > -0.9999f)
                return Quaternion.Normalize(new Quaternion(Vector3.Cross(from, to), 1 + dot));

            // Nearly opposite: turn half way around a perpendicular axis, then correct the remainder
            var other = Math.Abs(from.X) < 0.5f ? Vector3.UnitX : Vector3.UnitY;
            var halfTurn = new Quaternion(Vector3.Normalize(Vector3.Cross(from, other)), 0);
            return RotationBetween(-from, to) * halfTurn;
        }
    }
}
