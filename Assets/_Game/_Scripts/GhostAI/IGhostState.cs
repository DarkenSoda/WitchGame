namespace WitchGame.GhostAI
{
    public interface IGhostState
    {
        void Enter();
        void Update();
        void Exit();
    }

    public enum GhostStateType
    {
        Spawn,
        Roam,
        Attack,
        Death
    }
}
