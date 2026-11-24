using SelfBulletting.Gameplay.Presentation;
using UnityEngine;

namespace SelfBulletting.Views.Shock
{
    /// <summary>
    /// A live electric shield: now and then a faint spark jumps between the two terminals on its top, and a shock
    /// throws a bright arc with flashes there. Two bolts per shield, made in Awake and reused.
    /// </summary>
    public sealed class ElectricShieldView : MonoBehaviour, IElectricShieldView
    {
        [Tooltip("The spark jumps between the tops of these two.")]
        [SerializeField] private Transform _terminalA;
        [SerializeField] private Transform _terminalB;

        [SerializeField] private Material _boltMaterial;
        [SerializeField] private Material _flashMaterial;
        [SerializeField] private Mesh _flashMesh;

        [Header("Idle sparks")]
        [Tooltip("Random pause between two sparks, seconds.")]
        [SerializeField] private Vector2 _idlePauseSeconds = new Vector2(0.4f, 1.6f);

        [SerializeField, Range(0f, 1f)] private float _idleBrightness = 0.5f;
        [SerializeField] private LightningStyle _idleStyle = new LightningStyle();

        [Header("Shock")]
        [SerializeField] private LightningStyle _shockStyle = new LightningStyle();

        private Transform _camera;
        private LightningBolt _idle;
        private LightningBolt _shock;
        private float _nextIdleIn;

        public void PlayShock()
        {
            _idle.Stop();
            _shock.Strike(_terminalA.position, _terminalB.position, 1f, Facing);
            _nextIdleIn = NextPause();
        }

        private Quaternion Facing => _camera != null ? _camera.rotation : Quaternion.identity;

        private void Awake()
        {
            Camera main = Camera.main;
            _camera = main != null ? main.transform : null;

            // Every shield sparks its own way.
            var shape = new LightningShape(Random.Range(0, int.MaxValue));
            var properties = new MaterialPropertyBlock();
            _idle = new LightningBolt(transform, "IdleSpark", _idleStyle, shape, properties, _boltMaterial, _flashMaterial,
                _flashMesh);
            _shock = new LightningBolt(transform, "ShockArc", _shockStyle, shape, properties, _boltMaterial,
                _flashMaterial, _flashMesh);
            _nextIdleIn = NextPause();
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            Quaternion facing = Facing;
            _shock.Tick(deltaTime, facing);
            _idle.Tick(deltaTime, facing);

            if (_shock.IsAlive)
            {
                return;
            }

            _nextIdleIn -= deltaTime;
            if (_nextIdleIn > 0f)
            {
                return;
            }

            _nextIdleIn = NextPause();
            _idle.Strike(_terminalA.position, _terminalB.position, _idleBrightness, facing);
        }

        private float NextPause() => Random.Range(_idlePauseSeconds.x, _idlePauseSeconds.y);
    }
}
