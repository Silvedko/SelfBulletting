namespace SelfBulletting.Gameplay.Presentation
{
    /// <summary>
    /// Every view the round talks to. Missing views are replaced with null objects, so the round runs without visuals.
    /// </summary>
    public sealed class GameViews
    {
        public GameViews(IBallView ball, IShotView shot, IPathView path, IAimView aim, IScoreView score, IDoorView door,
            IBallHealthView health, ILevelView level, ILobAimView lobAim, IHoseView hose, IShockView shock)
        {
            Ball = ball;
            Shot = shot;
            Path = path;
            Aim = aim;
            Score = score;
            Door = door;
            Health = health;
            Level = level;
            LobAim = lobAim;
            Hose = hose;
            Shock = shock;
        }

        public IBallView Ball { get; }
        public IShotView Shot { get; }
        public IPathView Path { get; }
        public IAimView Aim { get; }
        public IScoreView Score { get; }
        public IDoorView Door { get; }
        public IBallHealthView Health { get; }
        public ILevelView Level { get; }
        public ILobAimView LobAim { get; }
        public IHoseView Hose { get; }
        public IShockView Shock { get; }
    }
}
