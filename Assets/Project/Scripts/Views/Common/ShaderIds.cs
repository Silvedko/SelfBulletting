using UnityEngine;

namespace SelfBulletting.Views.Common
{
    /// <summary>
    /// Shader property ids the views write through a <see cref="MaterialPropertyBlock"/>.
    /// </summary>
    public static class ShaderIds
    {
        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>How far a fire is put out: 0 — burning, 1 — all steam (the "SelfBulletting/Fire" shader).</summary>
        public static readonly int Douse = Shader.PropertyToID("_Douse");

        /// <summary>The hot middle of a bolt or a flash (the "SelfBulletting/Lightning" shader).</summary>
        public static readonly int CoreColor = Shader.PropertyToID("_CoreColor");

        /// <summary>The glow around the core; alpha is its strength (the "SelfBulletting/Lightning" shader).</summary>
        public static readonly int HaloColor = Shader.PropertyToID("_HaloColor");

        /// <summary>Brightness of a bolt or a flash, 0 — dark (the "SelfBulletting/Lightning" shader).</summary>
        public static readonly int Intensity = Shader.PropertyToID("_Intensity");
    }
}
