using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShipSim.Core
{
    /// <summary>
    /// Explicit, validated state machine governing the simulation lifecycle.
    /// </summary>
    public sealed class GameStateMachine
    {
        private static readonly Dictionary<GameState, HashSet<GameState>> AllowedTransitions =
            new Dictionary<GameState, HashSet<GameState>>
            {
                [GameState.Boot] = new HashSet<GameState> { GameState.MainMenu, GameState.Loading, GameState.Playing },
                [GameState.MainMenu] = new HashSet<GameState> { GameState.Loading, GameState.Shop },
                [GameState.Loading] = new HashSet<GameState> { GameState.MainMenu, GameState.Playing },
                [GameState.Playing] = new HashSet<GameState> { GameState.Mooring, GameState.Paused, GameState.Shop, GameState.Loading, GameState.MainMenu },
                [GameState.Mooring] = new HashSet<GameState> { GameState.Playing, GameState.MissionReceipt, GameState.Paused, GameState.Shop },
                [GameState.MissionReceipt] = new HashSet<GameState> { GameState.Playing, GameState.Shop, GameState.MainMenu, GameState.Loading },
                [GameState.Shop] = new HashSet<GameState> { GameState.MainMenu, GameState.Playing, GameState.Mooring },
                [GameState.Paused] = new HashSet<GameState> { GameState.Playing, GameState.Mooring, GameState.MainMenu, GameState.Loading }
            };

        private readonly GameEventBus _eventBus;

        public GameState CurrentState { get; private set; } = GameState.Boot;
        public GameState PreviousState { get; private set; } = GameState.Boot;

        public event Action<GameState, GameState> OnStateChanged;

        public GameStateMachine(GameEventBus eventBus = null)
        {
            _eventBus = eventBus;
        }

        public bool CanTransitionTo(GameState target)
        {
            if (target == CurrentState)
            {
                return false;
            }

            return AllowedTransitions.TryGetValue(CurrentState, out var allowed) && allowed.Contains(target);
        }

        public bool TryTransitionTo(GameState target)
        {
            if (!CanTransitionTo(target))
            {
                Debug.LogWarning($"[GameStateMachine] Blocked invalid transition: {CurrentState} -> {target}");
                return false;
            }

            PreviousState = CurrentState;
            CurrentState = target;
            ApplyTimeScaleForState(target);

            OnStateChanged?.Invoke(PreviousState, CurrentState);
            _eventBus?.Publish(new GameStateChangedEvent(PreviousState, CurrentState));
            return true;
        }

        public void ForceState(GameState target)
        {
            if (target == CurrentState)
            {
                return;
            }

            PreviousState = CurrentState;
            CurrentState = target;
            ApplyTimeScaleForState(target);

            OnStateChanged?.Invoke(PreviousState, CurrentState);
            _eventBus?.Publish(new GameStateChangedEvent(PreviousState, CurrentState));
        }

        private static void ApplyTimeScaleForState(GameState state)
        {
            Time.timeScale = state == GameState.Paused ? 0f : 1f;
        }
    }
}
