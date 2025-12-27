using FishNet.Object;
using UnityEngine;

namespace FishNet.PacketReplay.Examples
{
    /// <summary>
    /// FishNetパケットリプレイシステムの使用例集。
    /// </summary>
    public class ReplayUsageExamples : NetworkBehaviour
    {
        [Header("リプレイシステム参照")]
        [SerializeField] private PacketCaptureManager _captureManager;
        [SerializeField] private PacketStorageManager _storageManager;
        [SerializeField] private ReplayManager _replayManager;

        private void Start()
        {
            // 割り当てられていない場合はコンポーネントを検索
            if (_captureManager == null)
                _captureManager = FindObjectOfType<PacketCaptureManager>();
            if (_storageManager == null)
                _storageManager = FindObjectOfType<PacketStorageManager>();
            if (_replayManager == null)
                _replayManager = FindObjectOfType<ReplayManager>();

            // リプレイ状態変更を購読
            ReplayState.OnGlobalReplayModeEntered += OnReplayModeEntered;
            ReplayState.OnGlobalReplayModeExited += OnReplayModeExited;
        }

        private void OnDestroy()
        {
            ReplayState.OnGlobalReplayModeEntered -= OnReplayModeEntered;
            ReplayState.OnGlobalReplayModeExited -= OnReplayModeExited;
        }

        #region 基本的なリプレイ操作
        /// <summary>
        /// 例1: 基本的なキャプチャと保存のワークフロー。
        /// </summary>
        [ContextMenu("例1: キャプチャと保存")]
        public void Example1_CaptureAndSave()
        {
            if (_captureManager == null)
            {
                Debug.LogError("PacketCaptureManagerが見つかりません！");
                return;
            }

            if (!_captureManager.IsCapturing)
            {
                // キャプチャを開始
                var sessionId = _captureManager.StartCapture();
                Debug.Log($"キャプチャセッションを開始: {sessionId}");

                // ここでゲームをプレイします...
                // しばらくしてから、停止して保存:
                Invoke(nameof(StopAndSave), 10f); // 10秒後に停止
            }
            else
            {
                StopAndSave();
            }
        }

        private void StopAndSave()
        {
            if (_captureManager?.IsCapturing == true)
            {
                int packetCount = _captureManager.StopCapture();
                Debug.Log($"キャプチャを停止。{packetCount} パケットをキャプチャしました");

                if (packetCount > 0 && _storageManager != null)
                {
                    string filePath = _storageManager.SaveReplay(_captureManager);
                    Debug.Log($"リプレイを保存しました: {filePath}");
                }
            }
        }

        /// <summary>
        /// Example 2: Load and play a replay.
        /// </summary>
        [ContextMenu("Example 2: Load and Play Replay")]
        public void Example2_LoadAndPlay()
        {
            if (_storageManager == null || _replayManager == null)
            {
                Debug.LogError("Storage or Replay manager not found!");
                return;
            }

            // Get available replay files
            string[] replayFiles = _storageManager.GetAvailableReplays();
            if (replayFiles.Length == 0)
            {
                Debug.Log("No replay files found!");
                return;
            }

            // Load the first available replay
            string replayFile = replayFiles[0];
            if (_replayManager.LoadReplay(replayFile))
            {
                Debug.Log($"Loaded replay: {replayFile}");
                _replayManager.StartReplay();
            }
        }

        /// <summary>
        /// Example 3: Replay control operations.
        /// </summary>
        [ContextMenu("Example 3: Replay Controls")]
        public void Example3_ReplayControls()
        {
            if (_replayManager?.HasReplayLoaded != true)
            {
                Debug.Log("No replay loaded!");
                return;
            }

            // Demonstrate various controls
            switch (_replayManager.CurrentState)
            {
                case ReplayManager.PlaybackState.Stopped:
                    _replayManager.StartReplay();
                    Debug.Log("Started replay");
                    break;

                case ReplayManager.PlaybackState.Playing:
                    _replayManager.PauseReplay();
                    Debug.Log("Paused replay");
                    break;

                case ReplayManager.PlaybackState.Paused:
                    _replayManager.StartReplay(); // Resume
                    Debug.Log("Resumed replay");
                    break;
            }
        }
        #endregion

        #region Advanced Usage Examples
        /// <summary>
        /// Example 4: Conditional behavior based on replay mode.
        /// </summary>
        private void Example4_ConditionalBehavior()
        {
            // Method 1: Direct property check
            if (ReplayState.IsInReplayMode)
            {
                Debug.Log("In replay mode - disabling user input");
                return;
            }

            // Method 2: Extension method
            this.ExecuteIfNotReplay(() =>
            {
                Debug.Log("Executing normal gameplay logic");
                // Normal game logic here
            });

            // Method 3: Conditional execution
            this.ExecuteByMode(
                replayAction: () => Debug.Log("Replay-specific logic"),
                normalAction: () => Debug.Log("Normal game logic")
            );

            // Method 4: Using guard
            using (var guard = ReplayConditional.CreateReplayGuard())
            {
                if (guard.IsSafeForOperations)
                {
                    // Safe to perform normal operations
                    Debug.Log("Safe for normal operations");
                }
            }
        }

        /// <summary>
        /// Example 5: Network operation blocking.
        /// </summary>
        [ServerRpc]
        private void Example5_NetworkOperation()
        {
            // Check if network operations should be blocked
            if (this.ShouldBlockNetworkOperations())
            {
                Debug.Log("Network operation blocked during replay");
                return;
            }

            Debug.Log("Performing network operation");
            // Normal network logic here
        }

        /// <summary>
        /// Example 6: Custom replay event handling.
        /// </summary>
        private void Example6_CustomReplayEvents()
        {
            // Subscribe to specific replay events
            if (_replayManager != null)
            {
                _replayManager.OnReplayStarted += () =>
                {
                    Debug.Log("Replay started - setting up replay environment");
                    // Setup replay-specific UI, disable certain systems, etc.
                };

                _replayManager.OnReplayStopped += () =>
                {
                    Debug.Log("Replay stopped - restoring normal environment");
                    // Restore normal UI, re-enable systems, etc.
                };

                _replayManager.OnProgressUpdate += (currentTime, totalTime) =>
                {
                    float progress = currentTime / totalTime * 100f;
                    Debug.Log($"Replay progress: {progress:F1}% ({currentTime:F1}s / {totalTime:F1}s)");
                };
            }
        }

        /// <summary>
        /// Example 7: Advanced replay controls.
        /// </summary>
        [ContextMenu("Example 7: Advanced Controls")]
        public void Example7_AdvancedControls()
        {
            if (_replayManager?.HasReplayLoaded != true)
            {
                Debug.Log("No replay loaded!");
                return;
            }

            // Seek to specific time (30 seconds)
            _replayManager.SeekTo(30f);

            // Change playback speed to 2x
            _replayManager.SetPlaybackSpeed(ReplayManager.PlaybackSpeed.Double);

            // Get replay information
            float duration = _replayManager.TotalDuration;
            int packetCount = _replayManager.TotalPackets;
            var sessionId = _replayManager.CurrentReplaySessionId;

            Debug.Log($"Replay info - Duration: {duration:F2}s, Packets: {packetCount}, Session: {sessionId}");
        }

        /// <summary>
        /// Example 8: File management operations.
        /// </summary>
        [ContextMenu("Example 8: File Management")]
        public void Example8_FileManagement()
        {
            if (_storageManager == null)
            {
                Debug.LogError("Storage manager not found!");
                return;
            }

            // List all replay files
            string[] replayFiles = _storageManager.GetAvailableReplays();
            Debug.Log($"Found {replayFiles.Length} replay files:");

            foreach (string filePath in replayFiles)
            {
                // Get replay info without loading the full file
                var replayInfo = _storageManager.GetReplayInfo(filePath);
                if (replayInfo.HasValue)
                {
                    var info = replayInfo.Value;
                    var fileName = System.IO.Path.GetFileName(filePath);
                    var startTime = new System.DateTime(info.StartTimeTicks);

                    Debug.Log($"  {fileName} - {info.PacketCount} packets, recorded at {startTime:yyyy-MM-dd HH:mm:ss}");
                }
            }

            // Delete old replays (optional)
            // DeleteOldReplays();
        }

        private void DeleteOldReplays()
        {
            string[] replayFiles = _storageManager.GetAvailableReplays();
            var cutoffDate = System.DateTime.Now.AddDays(-7); // Delete replays older than 7 days

            foreach (string filePath in replayFiles)
            {
                var replayInfo = _storageManager.GetReplayInfo(filePath);
                if (replayInfo.HasValue)
                {
                    var startTime = new System.DateTime(replayInfo.Value.StartTimeTicks);
                    if (startTime < cutoffDate)
                    {
                        _storageManager.DeleteReplay(filePath);
                        Debug.Log($"Deleted old replay: {System.IO.Path.GetFileName(filePath)}");
                    }
                }
            }
        }
        #endregion

        #region Integration Examples
        /// <summary>
        /// Example 9: Game state management during replay.
        /// </summary>
        private void Example9_GameStateManagement()
        {
            if (ReplayState.IsInReplayMode)
            {
                // Disable game systems that shouldn't run during replay
                DisableGameplaySystems();
                ShowReplayUI();
            }
            else
            {
                // Enable normal game systems
                EnableGameplaySystems();
                ShowNormalUI();
            }
        }

        private void DisableGameplaySystems()
        {
            // Example: Disable input, AI, physics interactions, etc.
            Debug.Log("Disabling gameplay systems for replay mode");
        }

        private void EnableGameplaySystems()
        {
            // Example: Re-enable normal systems
            Debug.Log("Enabling gameplay systems for normal mode");
        }

        private void ShowReplayUI()
        {
            // Show replay-specific UI elements
            Debug.Log("Showing replay UI");
        }

        private void ShowNormalUI()
        {
            // Show normal game UI
            Debug.Log("Showing normal UI");
        }

        /// <summary>
        /// Example 10: Performance monitoring during capture.
        /// </summary>
        private void Example10_PerformanceMonitoring()
        {
            if (_captureManager?.IsCapturing == true)
            {
                int packetCount = _captureManager.PacketCount;
                long memoryUsage = _captureManager.MemoryUsage;
                float memoryMB = memoryUsage / (1024f * 1024f);

                Debug.Log($"Capture Status - Packets: {packetCount}, Memory: {memoryMB:F2} MB");

                // Warn if approaching limits
                if (memoryMB > 80f) // Assuming 100MB limit
                {
                    Debug.LogWarning("Approaching memory limit for packet capture!");
                }

                if (packetCount > 80000) // Assuming 100k packet limit
                {
                    Debug.LogWarning("Approaching packet count limit for capture!");
                }
            }
        }
        #endregion

        #region Event Handlers
        private void OnReplayModeEntered(System.Guid sessionId)
        {
            Debug.Log($"Global replay mode entered - Session: {sessionId}");
            Example9_GameStateManagement();
        }

        private void OnReplayModeExited()
        {
            Debug.Log("Global replay mode exited");
            Example9_GameStateManagement();
        }
        #endregion
    }
}