using SelfBulletting.Gameplay.Presentation;
using SelfBulletting.Gameplay.Presentation.Null;
using UnityEngine;

namespace SelfBulletting.Gameplay.Shields
{
    /// <summary>
    /// Gameplay side of an electric shield: an indestructible box on the obstacle layer, so the Hose drops and the
    /// landing shots touch it like a fire, but nothing ever puts it out. The look comes from an optional
    /// <see cref="IElectricShieldView"/> on the same object.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ElectricShield : MonoBehaviour
    {
        private BoxCollider _collider;
        private IElectricShieldView _view;

        public Collider Collider => Box;

        /// <summary>
        /// Radius of the circle on the ground that holds the box at any turn, from the shield's origin, meters.
        /// Works on the prefab as well, so the placement can be planned before anything is instantiated.
        /// </summary>
        public float FootprintRadius
        {
            get
            {
                BoxCollider box = Box;
                Vector3 scale = transform.lossyScale;
                var halfSize = new Vector2(box.size.x * Mathf.Abs(scale.x), box.size.z * Mathf.Abs(scale.z)) * 0.5f;
                var offset = new Vector2(box.center.x * scale.x, box.center.z * scale.z);
                return halfSize.magnitude + offset.magnitude;
            }
        }

        private BoxCollider Box => _collider != null ? _collider : _collider = GetComponent<BoxCollider>();

        /// <summary>Finds the colliders on <paramref name="mask"/> that overlap the box where it stands now.</summary>
        /// <returns>How many colliders were written to <paramref name="results"/>.</returns>
        public int FindOverlaps(Collider[] results, int mask)
        {
            BoxCollider box = Box;
            Vector3 center = transform.TransformPoint(box.center);
            Vector3 halfExtents = Vector3.Scale(box.size, Abs(transform.lossyScale)) * 0.5f;
            return Physics.OverlapBoxNonAlloc(center, halfExtents, results, transform.rotation, mask,
                QueryTriggerInteraction.Ignore);
        }

        /// <summary>The point on the top of the box nearest to <paramref name="target"/>: the bolt of a shock leaves here.</summary>
        public Vector3 GetStrikePoint(Vector3 target)
        {
            BoxCollider box = Box;
            Vector3 localTarget = transform.InverseTransformPoint(target);
            return transform.TransformPoint(ShieldStrikePoint.OnTop(localTarget, box.center, box.size));
        }

        public void Shock()
        {
            View.PlayShock();
        }

        // Resolved on first use as well, so a shield made in an edit mode test (no Awake) still works.
        private IElectricShieldView View => _view ??= ResolveView();

        private void Awake()
        {
            _view = ResolveView();
        }

        private IElectricShieldView ResolveView() =>
            TryGetComponent(out IElectricShieldView view) ? view : new NullElectricShieldView();

        private static Vector3 Abs(Vector3 vector) => new Vector3(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z));
    }
}
