namespace Game.Scripts.StateServices
{
    public interface IGameplayEvents
    {
        void ReportGameReady();
        void ReportGameplayStarted();
        void ReportGameplayStopped();
    }
}
