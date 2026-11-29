using Game.Scripts.StateServices;
using JTLStudio.SDK;

namespace Game.Scripts.Sdk
{
    public class JtlGameTimeService : IGameTimeService
    {
        private const float RunningScale = 1f;
        private const float PausedScale = 0f;

        public void SetPaused(bool paused)
        {
            if (JTLSDK.IsCreated == false)
            {
                return;
            }

            JTLSDK.Time.Scale = paused ? PausedScale : RunningScale;
        }

        public void SetAudioPaused(bool paused)
        {
            if (JTLSDK.IsCreated == false)
            {
                return;
            }

            JTLSDK.Audio.Paused = paused;
        }
    }
}
