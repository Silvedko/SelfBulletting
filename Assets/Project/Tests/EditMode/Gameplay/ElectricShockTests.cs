using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using SelfBulletting.Configs;
using SelfBulletting.Gameplay.Ball;
using SelfBulletting.Gameplay.Levels;
using SelfBulletting.Gameplay.Presentation;
using SelfBulletting.Gameplay.Presentation.Null;
using SelfBulletting.Gameplay.Scanning;
using SelfBulletting.Gameplay.Shields;
using SelfBulletting.Infrastructure.Services.Audio;
using SelfBulletting.Infrastructure.Services.Vibration;
using UnityEngine;

namespace SelfBulletting.Tests.Gameplay
{
    /// <summary>
    /// What a shock shows and sounds like: where the bolt leaves the shield and lands on the ball, the ball flash,
    /// the crackle on every hit and the vibration that never buzzes faster than its interval.
    /// </summary>
    public sealed class ElectricShockTests
    {
        private const float Tolerance = 1e-4f;
        private const float BallRadius = 1.5f;
        private const float CriticalPercent = 5f;
        private const float DamagePercent = 5f;
        private const int VibrationMs = 60;
        private const float VibrationInterval = 0.25f;

        private static readonly Vector3 BoxCenter = new Vector3(0f, 0.6f, 0f);
        private static readonly Vector3 BoxSize = new Vector3(1.2f, 1.2f, 0.3f);
        private static readonly Vector3 BallGround = new Vector3(0f, 0f, 0f);

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void DestroyCreated()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void StrikePoint_TargetAboveTheBox_IsRightUnderItOnTheTop()
        {
            Vector3 point = ShieldStrikePoint.OnTop(new Vector3(0.3f, 5f, -0.1f), BoxCenter, BoxSize);

            Assert.AreEqual(new Vector3(0.3f, 1.2f, -0.1f), point);
        }

        [Test]
        public void StrikePoint_TargetFarAway_IsOnTheTopEdgeFacingIt()
        {
            Vector3 point = ShieldStrikePoint.OnTop(new Vector3(-10f, 0.5f, 10f), BoxCenter, BoxSize);

            Assert.AreEqual(new Vector3(-0.6f, 1.2f, 0.15f), point);
        }

        [Test]
        public void GetStrikePoint_FollowsTheTurnAndPositionOfTheShield()
        {
            // Turned 90°: local +Z faces world +X, so a ball far along +X is in front of the thin side of the panel.
            ElectricShield shield = CreateShield(new Vector3(5f, 0f, 5f), Quaternion.Euler(0f, 90f, 0f));

            Vector3 point = shield.GetStrikePoint(new Vector3(15f, 1f, 5f));

            AssertNear(new Vector3(5.15f, 1.2f, 5f), point);
        }

        [Test]
        public void TryShock_Shield_ShowsTheBoltFromItsTopToTheShrunkBall()
        {
            ElectricShield shield = CreateShield(new Vector3(4f, 0f, 3f), Quaternion.identity);
            var round = new Round(shield);

            Assert.IsTrue(round.Shock.TryShock(shield.Collider));

            float radius = BallRadius * (100f - DamagePercent) / 100f;
            Vector3 center = BallGround + Vector3.up * radius;
            Assert.AreEqual(100f - DamagePercent, round.Ball.RadiusPercent, Tolerance);
            Assert.AreEqual(1, round.ShockView.Shocks.Count);
            AssertNear(shield.GetStrikePoint(center), round.ShockView.Shocks[0].From);
            AssertNear(center, round.ShockView.Shocks[0].BallCenter);
            Assert.AreEqual(radius, round.ShockView.Shocks[0].BallRadius, Tolerance);
            Assert.AreEqual(1, round.BallView.ShockCount);
            CollectionAssert.AreEqual(new[] { SoundId.Shock }, round.Audio.Played);
            CollectionAssert.AreEqual(new[] { VibrationMs }, round.Vibration.Pulses);
        }

        [Test]
        public void TryShock_NotAShield_ShowsNothing()
        {
            ElectricShield shield = CreateShield(Vector3.zero, Quaternion.identity);
            var round = new Round(shield);
            var other = CreateGameObject("Other").AddComponent<BoxCollider>();

            Assert.IsFalse(round.Shock.TryShock(other));
            Assert.IsFalse(round.Shock.TryShock(null));

            Assert.AreEqual(100f, round.Ball.RadiusPercent);
            Assert.IsEmpty(round.ShockView.Shocks);
            Assert.AreEqual(0, round.BallView.ShockCount);
            Assert.IsEmpty(round.Audio.Played);
            Assert.IsEmpty(round.Vibration.Pulses);
        }

        [Test]
        public void Feedback_CracklesOnEveryHit_VibratesAtMostOncePerInterval()
        {
            var audio = new RecordingAudio();
            var vibration = new RecordingVibration();
            float now = 0f;
            var feedback = new ShockFeedback(audio, vibration, VibrationMs, VibrationInterval, () => now);

            // A Hose stream: ten hits a second for half a second.
            for (int hit = 0; hit < 5; hit++)
            {
                now = hit * 0.1f;
                feedback.Play();
            }

            Assert.AreEqual(5, audio.Played.Count);
            // Pulses at 0 and 0.3 s; 0.1, 0.2 and 0.4 s are too close to the previous pulse.
            Assert.AreEqual(2, vibration.Pulses.Count);
        }

        [Test]
        public void Feedback_NoVibrationLength_NeverVibrates()
        {
            var vibration = new RecordingVibration();
            var feedback = new ShockFeedback(new RecordingAudio(), vibration, 0, VibrationInterval, () => 0f);

            feedback.Play();

            Assert.IsEmpty(vibration.Pulses);
        }

        private ElectricShield CreateShield(Vector3 position, Quaternion rotation)
        {
            GameObject shieldObject = CreateGameObject("Shield");
            shieldObject.transform.SetPositionAndRotation(position, rotation);
            var box = shieldObject.AddComponent<BoxCollider>();
            box.center = BoxCenter;
            box.size = BoxSize;
            return shieldObject.AddComponent<ElectricShield>();
        }

        private GameObject CreateGameObject(string name)
        {
            var created = new GameObject(name);
            _created.Add(created);
            return created;
        }

        private static void AssertNear(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(0f, Vector3.Distance(expected, actual), Tolerance, $"Expected {expected}, was {actual}.");
        }

        /// <summary>A shock wired to recording views and services, on a level with one shield.</summary>
        private sealed class Round
        {
            public Round(ElectricShield shield)
            {
                var level = shield.gameObject.AddComponent<Level>();
                level.AddShield(shield);
                Ball = new BallModel(new BallLimits(BallRadius, CriticalPercent));
                var views = new GameViews(BallView, new NullShotView(), new NullPathView(), new NullAimView(),
                    new NullScoreView(), new NullDoorView(), new NullBallHealthView(), new NullLevelView(),
                    new NullLobAimView(), new NullHoseView(), ShockView);
                var feedback = new ShockFeedback(Audio, Vibration, VibrationMs, VibrationInterval, () => 0f);
                Shock = new ElectricShock(level, Ball, new ObstacleScanner(new PhysicsSettings(0, 8)), DamagePercent,
                    BallGround, views, feedback);
            }

            public BallModel Ball { get; }
            public ElectricShock Shock { get; }
            public RecordingBallView BallView { get; } = new RecordingBallView();
            public RecordingShockView ShockView { get; } = new RecordingShockView();
            public RecordingAudio Audio { get; } = new RecordingAudio();
            public RecordingVibration Vibration { get; } = new RecordingVibration();
        }

        private readonly struct ShockShown
        {
            public ShockShown(Vector3 from, Vector3 ballCenter, float ballRadius)
            {
                From = from;
                BallCenter = ballCenter;
                BallRadius = ballRadius;
            }

            public Vector3 From { get; }
            public Vector3 BallCenter { get; }
            public float BallRadius { get; }
        }

        private sealed class RecordingShockView : IShockView
        {
            public List<ShockShown> Shocks { get; } = new List<ShockShown>();

            public void PlayShock(Vector3 from, Vector3 ballCenter, float ballRadius)
            {
                Shocks.Add(new ShockShown(from, ballCenter, ballRadius));
            }
        }

        private sealed class RecordingBallView : IBallView
        {
            public int ShockCount { get; private set; }

            public void Place(Vector3 groundPoint, float worldRadius)
            {
            }

            public void SetRadius(float worldRadius)
            {
            }

            public void SetDanger(float level)
            {
            }

            public void PlayShock()
            {
                ShockCount++;
            }

            public UniTask HopAsync(Vector3 groundPoint, float height, float durationSeconds,
                CancellationToken cancellationToken) => UniTask.CompletedTask;
        }

        private sealed class RecordingAudio : IAudioService
        {
            public List<SoundId> Played { get; } = new List<SoundId>();

            public void Play(SoundId sound)
            {
                Played.Add(sound);
            }

            public void StartLoop(SoundId sound)
            {
            }

            public void StopLoop(SoundId sound)
            {
            }
        }

        private sealed class RecordingVibration : IVibrationService
        {
            public List<int> Pulses { get; } = new List<int>();

            public void Pulse(int milliseconds)
            {
                Pulses.Add(milliseconds);
            }
        }
    }
}
