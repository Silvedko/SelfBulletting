using SelfBulletting.Gameplay.Presentation;
using UnityEngine;

namespace SelfBulletting.Views.Shock
{
    /// <summary>
    /// Lightning from an electric shield to the player ball on every shock. A fixed number of bolts is made when the
    /// Game scene loads, before the round; a shock takes a free bolt, or the oldest one when the Hose stream hits a
    /// shield faster than the bolts fade, so nothing is created while playing.
    /// </summary>
    public sealed class ShockView : MonoBehaviour, IShockView
    {
        [Tooltip("Shared by every bolt: the additive \"SelfBulletting/Lightning\" material, along the line.")]
        [SerializeField] private Material _boltMaterial;

        [Tooltip("The same shader in radial mode, for the flashes at the ends.")]
        [SerializeField] private Material _flashMaterial;

        [Tooltip("A quad for the flashes. Empty = no flashes.")]
        [SerializeField] private Mesh _flashMesh;

        [Tooltip("The flashes turn to this camera. Empty = the main camera.")]
        [SerializeField] private Camera _camera;

        [Tooltip("How many bolts may shine at once. More shocks than this reuse the oldest bolt.")]
        [SerializeField, Range(1, 32)] private int _poolSize = 6;

        [Tooltip("Seed of the bolt shapes.")]
        [SerializeField] private int _seed = 20261124;

        [SerializeField] private LightningStyle _style = new LightningStyle();

        private LightningBolt[] _bolts;
        private SlotPool _slots;

        public void PlayShock(Vector3 from, Vector3 ballCenter, float ballRadius)
        {
            Vector3 to = BallStrikePoint.Get(from, ballCenter, ballRadius);
            int slot = _slots.Take();
            _bolts[slot].Strike(from, to, 1f, Facing);
        }

        private Quaternion Facing => _camera != null ? _camera.transform.rotation : Quaternion.identity;

        private void Awake()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            var shape = new LightningShape(_seed);
            var properties = new MaterialPropertyBlock();
            _slots = new SlotPool(_poolSize);
            _bolts = new LightningBolt[_poolSize];
            for (int i = 0; i < _bolts.Length; i++)
            {
                _bolts[i] = new LightningBolt(transform, $"Bolt_{i}", _style, shape, properties, _boltMaterial,
                    _flashMaterial, _flashMesh);
            }
        }

        private void LateUpdate()
        {
            Quaternion facing = Facing;
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _bolts.Length; i++)
            {
                if (_slots.IsBusy(i) && !_bolts[i].Tick(deltaTime, facing))
                {
                    _slots.Release(i);
                }
            }
        }
    }
}
