using UnityEngine;

namespace SelfBulletting.Views.Shock
{
    /// <summary>
    /// The jagged line of a bolt: a straight line from one end to the other, cut into equal steps, every inner point
    /// pushed sideways at random. The push is strongest in the middle and fades to zero at the ends, so the bolt
    /// always leaves and lands exactly where it should. Writes into arrays given by the caller: nothing is allocated.
    /// </summary>
    public sealed class LightningShape
    {
        // How far an inner point may slide along the bolt, as a share of one step: the points never swap places.
        private const float AlongJitterShare = 0.3f;

        // How far a branch may turn away from the bolt: the sideways part of its direction, before normalizing.
        private const float BranchSpread = 0.9f;

        // A branch is between this share and the full requested length.
        private const float BranchMinLengthShare = 0.5f;

        private readonly System.Random _random;

        public LightningShape(int seed)
        {
            _random = new System.Random(seed);
        }

        /// <summary>Fills the whole of <paramref name="points"/> (two or more) with a bolt from one end to the other.</summary>
        /// <param name="amplitude">Largest sideways push of a point, meters.</param>
        public void Build(Vector3 from, Vector3 to, Vector3[] points, float amplitude)
        {
            int last = points.Length - 1;
            points[0] = from;
            points[last] = to;

            Vector3 axis = to - from;
            GetSideways(axis, out Vector3 side, out Vector3 normal);
            float step = 1f / last;

            for (int i = 1; i < last; i++)
            {
                float t = i * step + Signed() * AlongJitterShare * step;
                float envelope = Mathf.Sin(Mathf.PI * t);
                Vector3 push = (side * Signed() + normal * Signed()) * (amplitude * envelope);
                points[i] = from + axis * t + push;
            }
        }

        /// <summary>
        /// A short branch that forks off an inner point of <paramref name="bolt"/> and goes on roughly the same way.
        /// </summary>
        /// <param name="length">Longest branch, meters.</param>
        /// <param name="amplitude">Largest sideways push of a branch point, meters.</param>
        public void BuildBranch(Vector3[] bolt, Vector3[] branch, float length, float amplitude)
        {
            int fork = bolt.Length > 2 ? _random.Next(1, bolt.Length - 1) : 0;
            Vector3 start = bolt[fork];
            Vector3 along = bolt[fork + 1] - start;
            GetSideways(along, out Vector3 side, out Vector3 normal);

            Vector3 direction = (Normalized(along) + (side * Signed() + normal * Signed()) * BranchSpread).normalized;
            float branchLength = length * Mathf.Lerp(BranchMinLengthShare, 1f, (float)_random.NextDouble());
            Build(start, start + direction * branchLength, branch, amplitude);
        }

        // Two directions across the bolt. Any pair works: the bolt is seen from every side.
        private static void GetSideways(Vector3 axis, out Vector3 side, out Vector3 normal)
        {
            Vector3 direction = Normalized(axis);
            Vector3 reference = Mathf.Abs(direction.y) < 0.9f ? Vector3.up : Vector3.right;
            side = Vector3.Cross(direction, reference).normalized;
            normal = Vector3.Cross(side, direction);
        }

        private static Vector3 Normalized(Vector3 vector) =>
            vector.sqrMagnitude > Mathf.Epsilon ? vector.normalized : Vector3.up;

        private float Signed() => (float)_random.NextDouble() * 2f - 1f;
    }
}
