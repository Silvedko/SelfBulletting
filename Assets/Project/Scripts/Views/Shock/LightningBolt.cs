using SelfBulletting.Views.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace SelfBulletting.Views.Shock
{
    /// <summary>
    /// One bolt of lightning made once and struck again and again: a jagged trunk, a few branches and a flash at each
    /// end. Every part is a renderer with the shared lightning material; colours and brightness go through a
    /// <see cref="MaterialPropertyBlock"/>, so all bolts share one material. Hidden bolts only disable their renderers.
    /// </summary>
    public sealed class LightningBolt
    {
        private const float BranchAmplitudeShare = 0.5f;
        private const float BranchBrightness = 0.75f;

        // The flashes shrink to this share of their size as the bolt fades.
        private const float FadedFlashShare = 0.6f;

        private readonly LightningStyle _style;
        private readonly LightningShape _shape;
        private readonly MaterialPropertyBlock _properties;
        private readonly LightningLife _life;
        private readonly LineRenderer _trunk;
        private readonly LineRenderer[] _branches;
        private readonly Renderer _sourceFlash;
        private readonly Renderer _strikeFlash;
        private readonly Vector3[] _trunkPoints;
        private readonly Vector3[][] _branchPoints;

        private Vector3 _from;
        private Vector3 _to;
        private float _brightness;
        private bool _isShown;

        /// <param name="shape">Shared by every bolt of the view.</param>
        /// <param name="properties">Shared by every bolt of the view: renderers copy it on set.</param>
        /// <param name="flashMesh">A quad; no flashes without it.</param>
        public LightningBolt(Transform parent, string name, LightningStyle style, LightningShape shape,
            MaterialPropertyBlock properties, Material boltMaterial, Material flashMaterial, Mesh flashMesh)
        {
            _style = style;
            _shape = shape;
            _properties = properties;
            _life = new LightningLife(style.DurationSeconds, style.ReshapeSeconds, style.FlickerDip);

            var root = new GameObject(name).transform;
            root.SetParent(parent, false);

            _trunkPoints = new Vector3[style.PointCount];
            _trunk = CreateLine(root, "Trunk", boltMaterial, style.Width, _trunkPoints.Length);

            _branches = new LineRenderer[style.BranchCount];
            _branchPoints = new Vector3[style.BranchCount][];
            for (int i = 0; i < _branches.Length; i++)
            {
                _branchPoints[i] = new Vector3[style.BranchPointCount];
                _branches[i] = CreateLine(root, $"Branch_{i}", boltMaterial, style.BranchWidth, style.BranchPointCount);
            }

            bool hasFlashes = flashMesh != null && flashMaterial != null;
            _sourceFlash = hasFlashes && style.SourceFlashSize > 0f ? CreateFlash(root, "SourceFlash", flashMesh, flashMaterial) : null;
            _strikeFlash = hasFlashes && style.StrikeFlashSize > 0f ? CreateFlash(root, "StrikeFlash", flashMesh, flashMaterial) : null;

            SetShown(false);
        }

        public bool IsAlive => _life.IsAlive;

        /// <param name="brightness">1 — full strike, less for a faint spark.</param>
        public void Strike(Vector3 from, Vector3 to, float brightness, Quaternion facing)
        {
            _from = from;
            _to = to;
            _brightness = Mathf.Max(0f, brightness);
            _life.Start();
            Reshape();
            SetShown(true);
            Apply(facing);
        }

        public void Stop()
        {
            _life.Stop();
            SetShown(false);
        }

        /// <param name="facing">Rotation of the camera: the flashes turn to it.</param>
        /// <returns>False once the bolt has faded out.</returns>
        public bool Tick(float deltaTime, Quaternion facing)
        {
            if (!_life.IsAlive)
            {
                return false;
            }

            bool needsShape = _life.Tick(deltaTime);
            if (!_life.IsAlive)
            {
                SetShown(false);
                return false;
            }

            if (needsShape)
            {
                Reshape();
            }

            Apply(facing);
            return true;
        }

        private void Reshape()
        {
            float length = Vector3.Distance(_from, _to);
            float amplitude = _style.GetAmplitude(length);
            _shape.Build(_from, _to, _trunkPoints, amplitude);
            _trunk.SetPositions(_trunkPoints);

            for (int i = 0; i < _branches.Length; i++)
            {
                _shape.BuildBranch(_trunkPoints, _branchPoints[i], length * _style.BranchLengthShare,
                    amplitude * BranchAmplitudeShare);
                _branches[i].SetPositions(_branchPoints[i]);
            }
        }

        private void Apply(Quaternion facing)
        {
            float intensity = _life.Intensity * _brightness;
            SetIntensity(_trunk, intensity);
            foreach (LineRenderer branch in _branches)
            {
                SetIntensity(branch, intensity * BranchBrightness);
            }

            float flashScale = Mathf.Lerp(FadedFlashShare, 1f, _life.Intensity);
            PlaceFlash(_sourceFlash, _from, _style.SourceFlashSize * flashScale, intensity, facing);
            PlaceFlash(_strikeFlash, _to, _style.StrikeFlashSize * flashScale, intensity, facing);
        }

        private void PlaceFlash(Renderer flash, Vector3 position, float size, float intensity, Quaternion facing)
        {
            if (flash == null)
            {
                return;
            }

            flash.transform.SetPositionAndRotation(position, facing);
            flash.transform.localScale = new Vector3(size, size, size);
            SetIntensity(flash, intensity);
        }

        private void SetIntensity(Renderer renderer, float intensity)
        {
            _properties.SetColor(ShaderIds.CoreColor, _style.CoreColor);
            _properties.SetColor(ShaderIds.HaloColor, _style.HaloColor);
            _properties.SetFloat(ShaderIds.Intensity, intensity);
            renderer.SetPropertyBlock(_properties);
        }

        private void SetShown(bool isShown)
        {
            if (_isShown == isShown && _trunk.enabled == isShown)
            {
                return;
            }

            _isShown = isShown;
            _trunk.enabled = isShown;
            foreach (LineRenderer branch in _branches)
            {
                branch.enabled = isShown;
            }

            if (_sourceFlash != null)
            {
                _sourceFlash.enabled = isShown;
            }

            if (_strikeFlash != null)
            {
                _strikeFlash.enabled = isShown;
            }
        }

        private static LineRenderer CreateLine(Transform parent, string name, Material material, float width, int pointCount)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = pointCount;
            line.widthMultiplier = width;
            line.textureMode = LineTextureMode.Stretch;
            line.alignment = LineAlignment.View;
            line.numCornerVertices = 0;
            line.numCapVertices = 0;
            DisableExtras(line);
            return line;
        }

        private static Renderer CreateFlash(Transform parent, string name, Mesh mesh, Material material)
        {
            var flash = new GameObject(name);
            flash.transform.SetParent(parent, false);
            flash.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = flash.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            DisableExtras(renderer);
            return renderer;
        }

        private static void DisableExtras(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.allowOcclusionWhenDynamic = false;
        }
    }
}
