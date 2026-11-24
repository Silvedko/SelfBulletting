using System.Collections.Generic;
using SelfBulletting.Configs;
using SelfBulletting.Gameplay.Levels;
using SelfBulletting.Gameplay.Obstacles;
using SelfBulletting.Gameplay.Paths;
using UnityEngine;

namespace SelfBulletting.Gameplay.Shields
{
    /// <summary>
    /// Puts the electric shields of the mode on the level before the round starts, at the spots
    /// <see cref="ShieldPlacement"/> picks for this level. A fire whose collider overlaps a shield's is taken away;
    /// the fires around it stay.
    /// </summary>
    public sealed class ElectricShieldSpawner
    {
        private const string RootName = "ElectricShields";

        private readonly ElectricShield _prefab;
        private readonly int _obstacleMask;
        private readonly Collider[] _overlaps;
        private readonly List<Pose> _poses = new List<Pose>();
        private readonly List<ElectricShield> _spawned = new List<ElectricShield>();

        public ElectricShieldSpawner(ElectricShield prefab, PhysicsSettings physics)
        {
            _prefab = prefab;
            _obstacleMask = physics.ObstacleMask;
            _overlaps = new Collider[physics.QueryBufferSize];
        }

        /// <param name="ballRadius">R0, meters.</param>
        /// <param name="seed">Same seed, same shields: take it from the level, so a retry has the same layout.</param>
        /// <returns>How many shields were placed.</returns>
        public int Spawn(Level level, GroundPath path, ElectricShieldSettings settings, float ballRadius, int seed)
        {
            if (!settings.HasShields)
            {
                return 0;
            }

            if (_prefab == null)
            {
                Debug.LogWarning($"[{nameof(ElectricShieldSpawner)}] No electric shield prefab: the round plays without shields.");
                return 0;
            }

            var placement = new ShieldPlacement(level.Field, path, settings, ballRadius, _prefab.FootprintRadius);
            int placed = placement.Place(seed, _poses);
            if (placed < settings.Count)
            {
                Debug.LogWarning($"[{nameof(ElectricShieldSpawner)}] {level.name} has room for {placed} of " +
                    $"{settings.Count} electric shields.", level);
            }

            var root = new GameObject(RootName).transform;
            root.SetParent(level.transform, false);

            _spawned.Clear();
            foreach (Pose pose in _poses)
            {
                ElectricShield shield = Object.Instantiate(_prefab, pose.position, pose.rotation, root);
                level.AddShield(shield);
                _spawned.Add(shield);
            }

            // The new colliders have to be where their transforms are before the overlaps are asked.
            Physics.SyncTransforms();
            foreach (ElectricShield shield in _spawned)
            {
                RemoveFiresUnder(level, shield);
            }

            return placed;
        }

        private void RemoveFiresUnder(Level level, ElectricShield shield)
        {
            int count = shield.FindOverlaps(_overlaps, _obstacleMask);
            for (int i = 0; i < count; i++)
            {
                if (level.TryGetObstacle(_overlaps[i], out Obstacle fire))
                {
                    level.RemoveObstacle(fire);
                }
            }
        }
    }
}
