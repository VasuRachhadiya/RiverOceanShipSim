using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShipSim.Core
{
    /// <summary>
    /// Marker interface for strongly typed events published over <see cref="GameEventBus"/>.
    /// Struct implementations avoid GC allocations on mobile.
    /// </summary>
    public interface IGameEvent { }

    public readonly struct GameStateChangedEvent : IGameEvent
    {
        public readonly GameState Previous;
        public readonly GameState Current;

        public GameStateChangedEvent(GameState previous, GameState current)
        {
            Previous = previous;
            Current = current;
        }
    }

    public readonly struct QualityTierChangedEvent : IGameEvent
    {
        public readonly GraphicsQualityTier Tier;

        public QualityTierChangedEvent(GraphicsQualityTier tier)
        {
            Tier = tier;
        }
    }

    public readonly struct FloatingOriginShiftedEvent : IGameEvent
    {
        public readonly Vector3 ShiftDelta;

        public FloatingOriginShiftedEvent(Vector3 shiftDelta)
        {
            ShiftDelta = shiftDelta;
        }
    }

    public readonly struct ControlSettingsChangedEvent : IGameEvent
    {
        public readonly SteeringInputMode SteeringMode;
        public readonly ThrottleInputStyle ThrottleStyle;

        public ControlSettingsChangedEvent(SteeringInputMode steeringMode, ThrottleInputStyle throttleStyle)
        {
            SteeringMode = steeringMode;
            ThrottleStyle = throttleStyle;
        }
    }

    public readonly struct SaveCompletedEvent : IGameEvent
    {
        public readonly bool Success;
        public readonly string Message;

        public SaveCompletedEvent(bool success, string message)
        {
            Success = success;
            Message = message;
        }
    }

    /// <summary>
    /// Lightweight typed publish/subscribe event bus eliminating cross-module singletons.
    /// </summary>
    public sealed class GameEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _subscribers = new Dictionary<Type, List<Delegate>>();
        private readonly List<Delegate> _dispatchBuffer = new List<Delegate>(16);

        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
        {
            if (handler == null) return;
            var key = typeof(TEvent);
            if (!_subscribers.TryGetValue(key, out var list))
            {
                list = new List<Delegate>(8);
                _subscribers[key] = list;
            }

            if (!list.Contains(handler))
            {
                list.Add(handler);
            }
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
        {
            if (handler == null) return;
            if (_subscribers.TryGetValue(typeof(TEvent), out var list))
            {
                list.Remove(handler);
            }
        }

        public void Publish<TEvent>(in TEvent evt) where TEvent : struct, IGameEvent
        {
            if (!_subscribers.TryGetValue(typeof(TEvent), out var list) || list.Count == 0)
            {
                return;
            }

            // Snapshot list so handlers can safely unsubscribe during dispatch.
            _dispatchBuffer.Clear();
            _dispatchBuffer.AddRange(list);

            for (int i = 0; i < _dispatchBuffer.Count; i++)
            {
                if (_dispatchBuffer[i] is Action<TEvent> typed)
                {
                    try
                    {
                        typed.Invoke(evt);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }
            }

            _dispatchBuffer.Clear();
        }

        public void ClearAll()
        {
            _subscribers.Clear();
            _dispatchBuffer.Clear();
        }
    }
}
