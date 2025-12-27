using System;
using UnityEngine;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// Global replay state manager providing static access to replay information.
    /// </summary>
    public static class ReplayState
    {
        #region Private Fields
        /// <summary>
        /// Current replay manager instance.
        /// </summary>
        private static ReplayManager _currentReplayManager;
        
        /// <summary>
        /// Whether replay state has been initialized.
        /// </summary>
        private static bool _initialized = false;
        #endregion

        #region Public Properties
        /// <summary>
        /// Whether the application is currently in replay mode.
        /// </summary>
        public static bool IsInReplayMode
        {
            get
            {
                EnsureInitialized();
                return _currentReplayManager != null && _currentReplayManager.IsInReplayMode;
            }
        }

        /// <summary>
        /// Whether a replay is actively playing.
        /// </summary>
        public static bool IsReplayActive
        {
            get
            {
                EnsureInitialized();
                return _currentReplayManager != null && _currentReplayManager.IsReplayActive;
            }
        }

        /// <summary>
        /// Current replay manager instance.
        /// </summary>
        public static ReplayManager CurrentReplayManager
        {
            get
            {
                EnsureInitialized();
                return _currentReplayManager;
            }
        }

        /// <summary>
        /// Current playback state.
        /// </summary>
        public static ReplayManager.PlaybackState PlaybackState
        {
            get
            {
                EnsureInitialized();
                return _currentReplayManager?.CurrentState ?? ReplayManager.PlaybackState.Stopped;
            }
        }

        /// <summary>
        /// Current replay session ID (if any).
        /// </summary>
        public static Guid? CurrentSessionId
        {
            get
            {
                EnsureInitialized();
                return _currentReplayManager?.CurrentReplaySessionId;
            }
        }

        /// <summary>
        /// Current replay time in seconds.
        /// </summary>
        public static float CurrentTime
        {
            get
            {
                EnsureInitialized();
                return _currentReplayManager?.CurrentTime ?? 0f;
            }
        }

        /// <summary>
        /// Total replay duration in seconds.
        /// </summary>
        public static float TotalDuration
        {
            get
            {
                EnsureInitialized();
                return _currentReplayManager?.TotalDuration ?? 0f;
            }
        }

        /// <summary>
        /// Current playback progress (0-1).
        /// </summary>
        public static float Progress
        {
            get
            {
                EnsureInitialized();
                return _currentReplayManager?.Progress ?? 0f;
            }
        }
        #endregion

        #region Events
        /// <summary>
        /// Called when any replay mode is entered globally.
        /// </summary>
        public static event Action<Guid> OnGlobalReplayModeEntered;

        /// <summary>
        /// Called when replay mode is exited globally.
        /// </summary>
        public static event Action OnGlobalReplayModeExited;

        /// <summary>
        /// Called when replay playback state changes globally.
        /// </summary>
        public static event Action<ReplayManager.PlaybackState> OnGlobalPlaybackStateChanged;
        #endregion

        #region Public Methods
        /// <summary>
        /// Registers a replay manager as the current active manager.
        /// </summary>
        /// <param name="replayManager">Replay manager to register.</param>
        public static void RegisterReplayManager(ReplayManager replayManager)
        {
            if (replayManager == null)
                return;

            // Unregister previous manager
            if (_currentReplayManager != null && _currentReplayManager != replayManager)
            {
                UnregisterReplayManager(_currentReplayManager);
            }

            _currentReplayManager = replayManager;

            // Subscribe to events
            _currentReplayManager.OnReplayModeEntered += OnReplayModeEntered;
            _currentReplayManager.OnReplayModeExited += OnReplayModeExited;
            _currentReplayManager.OnStateChanged += OnStateChanged;

            Debug.Log("ReplayState: Registered new replay manager");
        }

        /// <summary>
        /// Unregisters a replay manager.
        /// </summary>
        /// <param name="replayManager">Replay manager to unregister.</param>
        public static void UnregisterReplayManager(ReplayManager replayManager)
        {
            if (_currentReplayManager == replayManager)
            {
                // Unsubscribe from events
                if (_currentReplayManager != null)
                {
                    _currentReplayManager.OnReplayModeEntered -= OnReplayModeEntered;
                    _currentReplayManager.OnReplayModeExited -= OnReplayModeExited;
                    _currentReplayManager.OnStateChanged -= OnStateChanged;
                }

                _currentReplayManager = null;
                Debug.Log("ReplayState: Unregistered replay manager");
            }
        }

        /// <summary>
        /// Forces refresh of the current replay manager (finds in scene).
        /// </summary>
        public static void RefreshReplayManager()
        {
            var replayManager = UnityEngine.Object.FindObjectOfType<ReplayManager>();
            if (replayManager != null)
            {
                RegisterReplayManager(replayManager);
            }
            else
            {
                _currentReplayManager = null;
            }
        }

        /// <summary>
        /// Checks if the current context is safe for gameplay operations.
        /// </summary>
        /// <returns>True if safe for normal gameplay operations.</returns>
        public static bool IsSafeForGameplay()
        {
            // In replay mode, some operations might need to be disabled
            return !IsReplayActive;
        }

        /// <summary>
        /// Checks if network operations should be blocked.
        /// </summary>
        /// <returns>True if network operations should be blocked.</returns>
        public static bool ShouldBlockNetworkOperations()
        {
            // Block certain network operations during replay
            return IsReplayActive;
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Ensures the replay state is initialized.
        /// </summary>
        private static void EnsureInitialized()
        {
            if (!_initialized)
            {
                _initialized = true;
                RefreshReplayManager();
            }
        }

        /// <summary>
        /// Handles replay mode entered event.
        /// </summary>
        private static void OnReplayModeEntered(Guid sessionId)
        {
            Debug.Log($"ReplayState: Globally entered replay mode (Session: {sessionId})");
            OnGlobalReplayModeEntered?.Invoke(sessionId);
        }

        /// <summary>
        /// Handles replay mode exited event.
        /// </summary>
        private static void OnReplayModeExited()
        {
            Debug.Log("ReplayState: Globally exited replay mode");
            OnGlobalReplayModeExited?.Invoke();
        }

        /// <summary>
        /// Handles playback state change event.
        /// </summary>
        private static void OnStateChanged(ReplayManager.PlaybackState state)
        {
            Debug.Log($"ReplayState: Global playback state changed to {state}");
            OnGlobalPlaybackStateChanged?.Invoke(state);
        }
        #endregion

        #region Unity Integration
        /// <summary>
        /// Component to automatically manage ReplayState integration.
        /// </summary>
        [AddComponentMenu("FishNet/PacketReplay/ReplayStateManager")]
        public class ReplayStateManager : MonoBehaviour
        {
            private void Awake()
            {
                var replayManager = GetComponent<ReplayManager>();
                if (replayManager != null)
                {
                    ReplayState.RegisterReplayManager(replayManager);
                }
            }

            private void OnDestroy()
            {
                var replayManager = GetComponent<ReplayManager>();
                if (replayManager != null)
                {
                    ReplayState.UnregisterReplayManager(replayManager);
                }
            }
        }
        #endregion
    }
}