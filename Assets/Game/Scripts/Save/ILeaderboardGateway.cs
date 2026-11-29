namespace Game.Scripts.Save
{
    public interface ILeaderboardGateway
    {
        bool IsAvailable { get; }
        void SubmitScore(string leaderboardId, int score);
    }
}
