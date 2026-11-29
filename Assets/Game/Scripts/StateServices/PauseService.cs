using System;
using System.Collections.Generic;

namespace Game.Scripts.StateServices
{
    public class PauseService : IPauseService
    {
        private readonly HashSet<object> _owners = new();
        private readonly IGameTimeService _gameTime;
        private readonly IGameplayEvents _gameplayEvents;
        private readonly IGameStateService _gameState;

        public PauseService(IGameTimeService gameTime, IGameplayEvents gameplayEvents, IGameStateService gameState)
        {
            _gameTime = gameTime ?? throw new ArgumentNullException(nameof(gameTime));
            _gameplayEvents = gameplayEvents ?? throw new ArgumentNullException(nameof(gameplayEvents));
            _gameState = gameState ?? throw new ArgumentNullException(nameof(gameState));
        }

        public event Action<bool> PauseChanged;

        public bool IsPaused => _owners.Count > 0;

        public void Pause(object owner)
        {
            if (owner == null)
            {
                return;
            }

            if (_owners.Add(owner))
            {
                ApplyPause();
            }
        }

        public void Resume(object owner)
        {
            if (owner == null)
            {
                return;
            }

            if (_owners.Remove(owner))
            {
                ApplyPause();
            }
        }

        public void Reset()
        {
            _owners.Clear();
            ApplyPause();
        }

        private void ApplyPause()
        {
            bool paused = IsPaused;
            _gameTime.SetPaused(paused);
            ReportGameplayState(paused);
            PauseChanged?.Invoke(paused);
        }

        private void ReportGameplayState(bool paused)
        {
            if (paused)
            {
                _gameplayEvents.ReportGameplayStopped();
                return;
            }

            if (_gameState.IsGameStarted)
            {
                _gameplayEvents.ReportGameplayStarted();
            }
        }
    }
}
