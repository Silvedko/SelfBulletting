using System;
using UnityEngine;

namespace SelfBulletting.Views.Shock
{
    /// <summary>
    /// How one kind of bolt looks: colours, thickness, how jagged it is, its branches, how long it lives and how big the
    /// flashes at its ends are. Kept on the view that draws the bolt, not in the mode configs.
    /// </summary>
    [Serializable]
    public sealed class LightningStyle
    {
        [Header("Colour")]
        [Tooltip("The hot middle of the bolt.")]
        [SerializeField] private Color _coreColor = Color.white;

        [Tooltip("The glow around the core. Alpha is its strength.")]
        [SerializeField] private Color _haloColor = new Color(0.25f, 0.55f, 1f, 0.9f);

        [Header("Shape")]
        [Tooltip("Width of the bolt with its glow, meters.")]
        [SerializeField, Min(0.001f)] private float _width = 0.4f;

        [Tooltip("How many times the bolt breaks between its ends.")]
        [SerializeField, Range(1, 30)] private int _kinks = 8;

        [Tooltip("Largest sideways push of a kink as a share of the bolt length.")]
        [SerializeField, Range(0f, 0.5f)] private float _jitterShare = 0.15f;

        [Tooltip("The push never gets wider than this, meters, however long the bolt.")]
        [SerializeField, Min(0f)] private float _maxJitter = 0.5f;

        [Header("Branches")]
        [SerializeField, Range(0, 8)] private int _branchCount = 3;
        [SerializeField, Range(1, 15)] private int _branchKinks = 3;

        [Tooltip("Longest branch as a share of the bolt length.")]
        [SerializeField, Range(0f, 1f)] private float _branchLengthShare = 0.3f;

        [Tooltip("Width of a branch, meters.")]
        [SerializeField, Min(0.001f)] private float _branchWidth = 0.2f;

        [Header("Life")]
        [Tooltip("From the strike to dark, seconds.")]
        [SerializeField, Min(0.01f)] private float _durationSeconds = 0.22f;

        [Tooltip("The bolt gets a new shape this often, seconds.")]
        [SerializeField, Min(0.005f)] private float _reshapeSeconds = 0.05f;

        [Tooltip("Every other shape is this much dimmer: the bolt flickers as it fades.")]
        [SerializeField, Range(0f, 1f)] private float _flickerDip = 0.35f;

        [Header("Flashes at the ends")]
        [Tooltip("Size of the flash where the bolt leaves, meters. 0 = no flash.")]
        [SerializeField, Min(0f)] private float _sourceFlashSize = 1.6f;

        [Tooltip("Size of the flash where the bolt lands, meters. 0 = no flash.")]
        [SerializeField, Min(0f)] private float _strikeFlashSize = 2.2f;

        public Color CoreColor => _coreColor;
        public Color HaloColor => _haloColor;
        public float Width => _width;
        public int PointCount => _kinks + 2;
        public float JitterShare => _jitterShare;
        public float MaxJitter => _maxJitter;
        public int BranchCount => _branchCount;
        public int BranchPointCount => _branchKinks + 2;
        public float BranchLengthShare => _branchLengthShare;
        public float BranchWidth => _branchWidth;
        public float DurationSeconds => _durationSeconds;
        public float ReshapeSeconds => _reshapeSeconds;
        public float FlickerDip => _flickerDip;
        public float SourceFlashSize => _sourceFlashSize;
        public float StrikeFlashSize => _strikeFlashSize;

        /// <summary>Largest sideways push for a bolt of this length, meters.</summary>
        public float GetAmplitude(float length) => Mathf.Min(length * _jitterShare, _maxJitter);
    }
}
