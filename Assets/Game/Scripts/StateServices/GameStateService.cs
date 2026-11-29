using System;

namespace Game.Scripts.StateServices
{
    public class GameStateService : IGameStateService
    {
        private readonly IGameplayEvents _gameplayEvents;

        public GameStateService(IGameplayEvents gameplayEvents)
        {
            _gameplayEvents = gameplayEvents ?? throw new ArgumentNullException(nameof(gameplayEvents));
        }

        public event Action GameStarted;

        public bool IsGameStarted { get; private set; }

        public void StartGame()
        {
            if (IsGameStarted)
            {
                return;
            }

            IsGameStarted = true;
            _gameplayEvents.ReportGameplayStarted();
            GameStarted?.Invoke();
        }

        public void Reset()
        {
            IsGameStarted = false;
        }
    }
}
