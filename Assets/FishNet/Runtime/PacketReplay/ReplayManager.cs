using FishNet.Managing;
using System;
using System.Collections;
using UnityEngine;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// Manages replay playback of captured network packets.
    /// </summary>
    [AddComponentMenu("FishNet/PacketReplay/ReplayManager")]
    public class ReplayManager : MonoBehaviour
    {
        #region Types
        /// <summary>
        /// Replay playback state.
        /// </summary>
        public enum PlaybackState
        {
            Stopped,
            Playing,
            Paused,
            Loading
        }

        /// <summary>
        /// Replay speed options.
        /// </summary>
        public enum PlaybackSpeed
        {
            Quarter = 0,    // 0.25x
            Half = 1,       // 0.5x
            Normal = 2,     // 1.0x
            Double = 3,     // 2.0x
            Quadruple = 4   // 4.0x
        }
        #endregion

        #region Private Fields
        /// <summary>
        /// NetworkManager reference.
        /// </summary>
        private NetworkManager _networkManager;
        
        /// <summary>
        /// Packet injector for sending packets to FishNet.
        /// </summary>
        private PacketInjector _packetInjector;
        
        /// <summary>
        /// Current replay reader.
        /// </summary>
        private ReplayReader _replayReader;
        
        /// <summary>
        /// Current playback state.
        /// </summary>
        private PlaybackState _playbackState = PlaybackState.Stopped;
        
        /// <summary>
        /// Current packet index being processed.
        /// </summary>
        private int _currentPacketIndex = 0;
        
        /// <summary>
        /// Time when replay started.
        /// </summary>
        private float _replayStartTime;
        
        /// <summary>
        /// Current replay time.
        /// </summary>
        private float _currentReplayTime;
        
        /// <summary>
        /// Playback speed multiplier.
        /// </summary>
        private float _speedMultiplier = 1.0f;
        
        /// <summary>
        /// Whether to loop the replay.
        /// </summary>
        [SerializeField]
        private bool _loopReplay = false;
        
        /// <summary>
        /// Whether to auto-start replay when loaded.
        /// </summary>
        [SerializeField]
        private bool _autoStartReplay = true;
        #endregion

        #region Public Properties
        /// <summary>
        /// Current playback state.
        /// </summary>
        public PlaybackState CurrentState => _playbackState;
        
        /// <summary>
        /// Whether the system is currently in replay mode (playing, paused, or loaded).
        /// </summary>
        public bool IsInReplayMode => HasReplayLoaded;
        
        /// <summary>
        /// Whether a replay is currently being played back.
        /// </summary>
        public bool IsReplayActive => _playbackState == PlaybackState.Playing;
        
        /// <summary>
        /// Current replay time in seconds.
        /// </summary>
        public float CurrentTime => _currentReplayTime;
        
        /// <summary>
        /// Total replay duration in seconds.
        /// </summary>
        public float TotalDuration => _replayReader?.GetDuration() ?? 0f;
        
        /// <summary>
        /// Current playback position as percentage (0-1).
        /// </summary>
        public float Progress => TotalDuration > 0 ? Mathf.Clamp01(_currentReplayTime / TotalDuration) : 0f;
        
        /// <summary>
        /// Current packet index.
        /// </summary>
        public int CurrentPacketIndex => _currentPacketIndex;
        
        /// <summary>
        /// Total number of packets.
        /// </summary>
        public int TotalPackets => (int)(_replayReader?.PacketCount ?? 0);
        
        /// <summary>
        /// Current playback speed.
        /// </summary>
        public float PlaybackSpeedMultiplier => _speedMultiplier;
        
        /// <summary>
        /// Whether a replay is loaded.
        /// </summary>
        public bool HasReplayLoaded => _replayReader != null && _replayReader.IsValid;
        
        /// <summary>
        /// Session ID of the currently loaded replay.
        /// </summary>
        public Guid? CurrentReplaySessionId => _replayReader?.SessionId;
        #endregion

        #region Events
        /// <summary>
        /// Called when replay starts playing.
        /// </summary>
        public event Action OnReplayStarted;
        
        /// <summary>
        /// Called when replay is paused.
        /// </summary>
        public event Action OnReplayPaused;
        
        /// <summary>
        /// Called when replay stops/ends.
        /// </summary>
        public event Action OnReplayStopped;
        
        /// <summary>
        /// Called when replay finishes naturally.
        /// </summary>
        public event Action OnReplayFinished;
        
        /// <summary>
        /// Called when playback state changes.
        /// </summary>
        public event Action<PlaybackState> OnStateChanged;
        
        /// <summary>
        /// Called periodically during playback with progress info.
        /// </summary>
        public event Action<float, float> OnProgressUpdate; // (currentTime, totalTime)
        
        /// <summary>
        /// Called when replay mode is entered (replay loaded).
        /// </summary>
        public event Action<Guid> OnReplayModeEntered;
        
        /// <summary>
        /// Called when replay mode is exited (replay unloaded or cleared).
        /// </summary>
        public event Action OnReplayModeExited;
        #endregion

        #region Unity Methods
        private void Awake()
        {
            _networkManager = FindObjectOfType<NetworkManager>();
            if (_networkManager == null)
            {
                Debug.LogError("ReplayManager: NetworkManager not found!");
                enabled = false;
                return;
            }
            
            _packetInjector = new PacketInjector(_networkManager);
        }

        private void Update()
        {
            if (_playbackState == PlaybackState.Playing)
            {
                UpdateReplayPlayback();
            }
        }

        private void OnDestroy()
        {
            StopReplay();
            _replayReader?.Dispose();
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Loads a replay file for playback.
        /// </summary>
        /// <param name="filePath">Path to replay file.</param>
        /// <returns>True if loaded successfully.</returns>
        public bool LoadReplay(string filePath)
        {
            try
            {
                SetState(PlaybackState.Loading);
                
                // Dispose existing reader
                _replayReader?.Dispose();
                
                // Load new replay
                _replayReader = new ReplayReader(filePath);
                
                if (!_replayReader.IsValid)
                {
                    Debug.LogError($"ReplayManager: Failed to load replay file: {filePath}");
                    SetState(PlaybackState.Stopped);
                    return false;
                }
                
                // Reset state
                _currentPacketIndex = 0;
                _currentReplayTime = 0f;
                
                SetState(PlaybackState.Stopped);
                
                Debug.Log($"ReplayManager: Loaded replay with {TotalPackets} packets, duration: {TotalDuration:F2}s");
                
                // Trigger replay mode entered event
                OnReplayModeEntered?.Invoke(_replayReader.SessionId);
                
                // Auto-start if enabled
                if (_autoStartReplay)
                {
                    StartReplay();
                }
                
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"ReplayManager: Failed to load replay - {ex.Message}");
                SetState(PlaybackState.Stopped);
                return false;
            }
        }

        /// <summary>
        /// Starts or resumes replay playback.
        /// </summary>
        public void StartReplay()
        {
            if (!HasReplayLoaded)
            {
                Debug.LogWarning("ReplayManager: No replay loaded!");
                return;
            }

            if (_playbackState == PlaybackState.Playing)
            {
                Debug.LogWarning("ReplayManager: Replay already playing!");
                return;
            }

            // Reset game state before starting
            if (_playbackState == PlaybackState.Stopped)
            {
                ResetGameState();
                _currentPacketIndex = 0;
                _currentReplayTime = 0f;
            }

            _replayStartTime = Time.time - _currentReplayTime / _speedMultiplier;
            SetState(PlaybackState.Playing);
            
            OnReplayStarted?.Invoke();
            Debug.Log("ReplayManager: Started replay playback");
        }

        /// <summary>
        /// Pauses replay playback.
        /// </summary>
        public void PauseReplay()
        {
            if (_playbackState != PlaybackState.Playing)
            {
                Debug.LogWarning("ReplayManager: Replay not playing!");
                return;
            }

            SetState(PlaybackState.Paused);
            OnReplayPaused?.Invoke();
            Debug.Log("ReplayManager: Paused replay playback");
        }

        /// <summary>
        /// Stops replay playback.
        /// </summary>
        public void StopReplay()
        {
            if (_playbackState == PlaybackState.Stopped)
                return;

            SetState(PlaybackState.Stopped);
            _currentPacketIndex = 0;
            _currentReplayTime = 0f;
            
            OnReplayStopped?.Invoke();
            Debug.Log("ReplayManager: Stopped replay playback");
        }

        /// <summary>
        /// Seeks to a specific time in the replay.
        /// </summary>
        /// <param name="time">Target time in seconds.</param>
        public void SeekTo(float time)
        {
            if (!HasReplayLoaded)
            {
                Debug.LogWarning("ReplayManager: No replay loaded!");
                return;
            }

            time = Mathf.Clamp(time, 0f, TotalDuration);
            _currentReplayTime = time;
            
            // Find appropriate packet index
            _currentPacketIndex = _replayReader.FindNextPacketIndex(time);
            if (_currentPacketIndex == -1)
            {
                _currentPacketIndex = TotalPackets;
            }
            
            // Update start time if playing
            if (_playbackState == PlaybackState.Playing)
            {
                _replayStartTime = Time.time - _currentReplayTime / _speedMultiplier;
            }
            
            Debug.Log($"ReplayManager: Seeked to {time:F2}s (packet {_currentPacketIndex})");
        }

        /// <summary>
        /// Sets playback speed.
        /// </summary>
        /// <param name="speed">Playback speed option.</param>
        public void SetPlaybackSpeed(PlaybackSpeed speed)
        {
            float[] speeds = { 0.25f, 0.5f, 1.0f, 2.0f, 4.0f };
            SetPlaybackSpeed(speeds[(int)speed]);
        }

        /// <summary>
        /// Sets playback speed with custom multiplier.
        /// </summary>
        /// <param name="multiplier">Speed multiplier.</param>
        public void SetPlaybackSpeed(float multiplier)
        {
            multiplier = Mathf.Clamp(multiplier, 0.1f, 10.0f);
            
            if (_playbackState == PlaybackState.Playing)
            {
                // Adjust start time to maintain current position
                _replayStartTime = Time.time - _currentReplayTime / multiplier;
            }
            
            _speedMultiplier = multiplier;
            Debug.Log($"ReplayManager: Set playback speed to {multiplier:F2}x");
        }

        /// <summary>
        /// Clears the currently loaded replay and exits replay mode.
        /// </summary>
        public void ClearReplay()
        {
            if (_replayReader != null)
            {
                StopReplay();
                _replayReader.Dispose();
                _replayReader = null;
                
                OnReplayModeExited?.Invoke();
                Debug.Log("ReplayManager: Cleared replay and exited replay mode");
            }
        }

        /// <summary>
        /// Gets replay information without loading the full file.
        /// </summary>
        /// <param name="filePath">Path to replay file.</param>
        /// <returns>Replay file header or null if failed.</returns>
        public ReplayFileHeader? GetReplayInfo(string filePath)
        {
            try
            {
                var storageManager = FindObjectOfType<PacketStorageManager>();
                return storageManager?.GetReplayInfo(filePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"ReplayManager: Failed to get replay info - {ex.Message}");
                return null;
            }
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Updates replay playback state.
        /// </summary>
        private void UpdateReplayPlayback()
        {
            if (!HasReplayLoaded)
                return;

            // Calculate current replay time
            _currentReplayTime = (Time.time - _replayStartTime) * _speedMultiplier;
            
            // Process packets at current time
            ProcessPacketsAtTime(_currentReplayTime);
            
            // Send progress update
            OnProgressUpdate?.Invoke(_currentReplayTime, TotalDuration);
            
            // Check if replay finished
            if (_currentReplayTime >= TotalDuration)
            {
                if (_loopReplay)
                {
                    // Restart from beginning
                    _currentPacketIndex = 0;
                    _currentReplayTime = 0f;
                    _replayStartTime = Time.time;
                    ResetGameState();
                }
                else
                {
                    // Finish replay
                    SetState(PlaybackState.Stopped);
                    OnReplayFinished?.Invoke();
                    Debug.Log("ReplayManager: Replay finished");
                }
            }
        }

        /// <summary>
        /// Processes packets that should be played at the current time.
        /// </summary>
        /// <param name="replayTime">Current replay time.</param>
        private void ProcessPacketsAtTime(float replayTime)
        {
            if (!HasReplayLoaded)
                return;

            int processedCount = 0;
            
            while (_currentPacketIndex < TotalPackets)
            {
                var packet = _replayReader.GetPacketAt(_currentPacketIndex);
                
                if (packet.Timestamp > replayTime)
                    break; // Not time for this packet yet
                
                // Inject packet into FishNet
                var packetData = _replayReader.GetPacketData(_currentPacketIndex);
                _packetInjector.InjectPacket(packetData, packet.ConnectionId);
                
                _currentPacketIndex++;
                processedCount++;
                
                // Limit packets per frame to prevent lag
                if (processedCount >= 100)
                    break;
            }
            
            if (processedCount > 0)
            {
                //Debug.Log($"ReplayManager: Processed {processedCount} packets at time {replayTime:F3}");
            }
        }

        /// <summary>
        /// Resets game state for replay.
        /// </summary>
        private void ResetGameState()
        {
            // This would typically involve:
            // 1. Despawning all network objects
            // 2. Resetting client/server state
            // 3. Clearing any game-specific state
            
            // For now, just log
            Debug.Log("ReplayManager: Reset game state for replay");
        }

        /// <summary>
        /// Sets the current playback state and triggers events.
        /// </summary>
        /// <param name="newState">New playback state.</param>
        private void SetState(PlaybackState newState)
        {
            if (_playbackState != newState)
            {
                _playbackState = newState;
                OnStateChanged?.Invoke(newState);
            }
        }
        #endregion
    }
}