namespace Game.Scripts.StateServices
{
    public interface IGameTimeService
    {
        void SetPaused(bool paused);
        void SetAudioPaused(bool paused);
    }
}
