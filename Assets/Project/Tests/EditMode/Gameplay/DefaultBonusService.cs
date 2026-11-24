using System;
using SelfBulletting.Configs.Modes;
using SelfBulletting.Gameplay.Modes;
using SelfBulletting.Infrastructure.Services.Bonus;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SelfBulletting.Tests.Gameplay
{
    /// <summary>
    /// The bonus service over a new config of every mode with the default values: combo tiers 3 ×1.5, 6 ×2, 10 ×3 in
    /// the modes that shoot, and in the Hose a 300 ms window with the tiers 2 fires ×1.5, 3 ×2, 5 ×3.
    /// Dispose destroys the configs.
    /// </summary>
    internal sealed class DefaultBonusService : IDisposable
    {
        private readonly ModeConfig[] _configs;

        public DefaultBonusService()
        {
            _configs = new ModeConfig[]
            {
                ScriptableObject.CreateInstance<ClassicModeConfig>(),
                ScriptableObject.CreateInstance<SlingshotModeConfig>(),
                ScriptableObject.CreateInstance<ArrowModeConfig>(),
                ScriptableObject.CreateInstance<HoseModeConfig>()
            };
            Service = new BonusService(new ModeConfigs(_configs));
        }

        public BonusService Service { get; }

        public void Dispose()
        {
            foreach (ModeConfig config in _configs)
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
