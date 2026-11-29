using Game.Scripts.StateServices;
using JTLStudio.SDK;

namespace Game.Scripts.Sdk
{
    public class JtlGameplayEvents : IGameplayEvents
    {
        public void ReportGameReady()
        {
            if (JTLSDK.IsCreated == false || JTLSDK.GameEvents.IsGameReady)
            {
                return;
            }

            JTLSDK.GameEvents.GameReady();
        }

        public void ReportGameplayStarted()
        {
            if (JTLSDK.IsCreated == false)
            {
                return;
            }

            JTLSDK.GameEvents.GameplayStarted();
        }

        public void ReportGameplayStopped()
        {
            if (JTLSDK.IsCreated == false)
            {
                return;
            }

            JTLSDK.GameEvents.GameplayStopped();
        }
    }
}
