using System;
using UnityEngine;

namespace DeadSignal.Core
{
    public enum GameState
    {
        MainMenu = 0,
        Playing = 1,
        Paused = 2,
        ReadingNote = 3,
        Caught = 4,
        Won = 5
    }

    public enum StalkerState
    {
        Patrol = 0,
        Investigate = 1,
        Chase = 2,
        Search = 3,
        Catching = 4,
        Caught = 5
    }

    public enum NoiseType
    {
        FootstepCrouch = 0,
        FootstepWalk = 1,
        FootstepSprint = 2,
        Door = 3,
        Vent = 4,
        PowerCell = 5,
        Locker = 6,
        Ambient = 7
    }

    public readonly struct NoiseEvent
    {
        public Vector3 Position { get; }
        public float Radius { get; }
        public NoiseType Type { get; }

        public NoiseEvent(Vector3 position, float radius, NoiseType type)
        {
            Position = position;
            Radius = radius;
            Type = type;
        }
    }

    /// <summary>
    /// Decoupled static event bus for cross-system communication across Dead Signal.
    /// Subscribers must unregister in OnDisable/OnDestroy.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<NoiseEvent> OnNoiseEmitted;
        public static event Action<int> OnPowerCellCollected;
        public static event Action<int> OnPowerCellInstalled;
        public static event Action<float> OnTensionChanged;
        public static event Action<StalkerState> OnStalkerStateChanged;
        public static event Action OnPlayerCaught;
        public static event Action OnPlayerWon;
        public static event Action<bool> OnPauseToggled;
        public static event Action OnGameRestarted;
        public static event Action<string> OnDoorUnlocked;
        public static event Action<string> OnToastMessage;
        public static event Action<float, float> OnCameraImpulse;

        public static void EmitNoise(Vector3 position, float radius, NoiseType type)
        {
            OnNoiseEmitted?.Invoke(new NoiseEvent(position, radius, type));
        }

        public static void EmitNoise(NoiseEvent noiseEvent)
        {
            OnNoiseEmitted?.Invoke(noiseEvent);
        }

        public static void EmitPowerCellCollected(int totalCollected)
        {
            OnPowerCellCollected?.Invoke(totalCollected);
        }

        public static void EmitPowerCellInstalled(int totalInstalled)
        {
            OnPowerCellInstalled?.Invoke(totalInstalled);
        }

        public static void EmitTensionChanged(float normalizedTension)
        {
            OnTensionChanged?.Invoke(Mathf.Clamp01(normalizedTension));
        }

        public static void EmitStalkerStateChanged(StalkerState newState)
        {
            OnStalkerStateChanged?.Invoke(newState);
        }

        public static void EmitPlayerCaught()
        {
            OnPlayerCaught?.Invoke();
        }

        public static void EmitPlayerWon()
        {
            OnPlayerWon?.Invoke();
        }

        public static void EmitPauseToggled(bool isPaused)
        {
            OnPauseToggled?.Invoke(isPaused);
        }

        public static void EmitGameRestarted()
        {
            OnGameRestarted?.Invoke();
        }

        public static void EmitDoorUnlocked(string doorId)
        {
            OnDoorUnlocked?.Invoke(doorId);
        }

        public static void EmitToast(string message)
        {
            OnToastMessage?.Invoke(message);
        }

        public static void EmitCameraImpulse(float amplitude, float duration)
        {
            OnCameraImpulse?.Invoke(amplitude, duration);
        }
    }
}
