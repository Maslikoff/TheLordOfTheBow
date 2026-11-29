using Game.Scripts.Save;
using JTLStudio.SDK;

namespace Game.Scripts.Sdk
{
    public class JtlLeaderboardGateway : ILeaderboardGateway
    {
        public bool IsAvailable => JTLSDK.IsCreated && JTLSDK.Platform.Supports(Capability.Leaderboards);

        public void SubmitScore(string leaderboardId, int score)
        {
            if (IsAvailable == false)
            {
                return;
            }

            JTLSDK.Leaderboards.SetScore(leaderboardId, score);
        }
    }
}
