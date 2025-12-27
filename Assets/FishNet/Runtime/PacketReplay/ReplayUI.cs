using UnityEngine;
using UnityEngine.UI;
using System.IO;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// UI controller for packet replay functionality.
    /// </summary>
    [AddComponentMenu("FishNet/PacketReplay/ReplayUI")]
    public class ReplayUI : MonoBehaviour
    {
        [Header("Managers")]
        [SerializeField] private PacketCaptureManager _captureManager;
        [SerializeField] private PacketStorageManager _storageManager;
        [SerializeField] private ReplayManager _replayManager;

        [Header("Capture UI")]
        [SerializeField] private Button _startCaptureButton;
        [SerializeField] private Button _stopCaptureButton;
        [SerializeField] private Text _captureStatusText;
        [SerializeField] private Text _packetCountText;
        [SerializeField] private Text _memorySizeText;

        [Header("Storage UI")]
        [SerializeField] private Button _saveReplayButton;
        [SerializeField] private Dropdown _replayFilesDropdown;
        [SerializeField] private Button _refreshFilesButton;
        [SerializeField] private Button _deleteReplayButton;

        [Header("Playback UI")]
        [SerializeField] private Button _loadReplayButton;
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private Button _stopReplayButton;
        [SerializeField] private Slider _progressSlider;
        [SerializeField] private Text _timeDisplayText;
        [SerializeField] private Dropdown _speedDropdown;

        [Header("Status UI")]
        [SerializeField] private Text _statusText;

        private void Start()
        {
            InitializeUI();
            SetupEventHandlers();
            RefreshUI();
        }

        private void Update()
        {
            UpdateReplayProgress();
        }

        #region UI Initialization
        private void InitializeUI()
        {
            // Find managers if not assigned
            if (_captureManager == null)
                _captureManager = FindObjectOfType<PacketCaptureManager>();
            if (_storageManager == null)
                _storageManager = FindObjectOfType<PacketStorageManager>();
            if (_replayManager == null)
                _replayManager = FindObjectOfType<ReplayManager>();

            // Setup speed dropdown
            if (_speedDropdown != null)
            {
                _speedDropdown.options.Clear();
                _speedDropdown.options.Add(new Dropdown.OptionData("0.25x"));
                _speedDropdown.options.Add(new Dropdown.OptionData("0.5x"));
                _speedDropdown.options.Add(new Dropdown.OptionData("1.0x"));
                _speedDropdown.options.Add(new Dropdown.OptionData("2.0x"));
                _speedDropdown.options.Add(new Dropdown.OptionData("4.0x"));
                _speedDropdown.value = 2; // Default to 1.0x
            }

            RefreshReplayFilesList();
        }

        private void SetupEventHandlers()
        {
            // Capture buttons
            if (_startCaptureButton != null)
                _startCaptureButton.onClick.AddListener(StartCapture);
            if (_stopCaptureButton != null)
                _stopCaptureButton.onClick.AddListener(StopCapture);

            // Storage buttons
            if (_saveReplayButton != null)
                _saveReplayButton.onClick.AddListener(SaveReplay);
            if (_refreshFilesButton != null)
                _refreshFilesButton.onClick.AddListener(RefreshReplayFilesList);
            if (_deleteReplayButton != null)
                _deleteReplayButton.onClick.AddListener(DeleteSelectedReplay);

            // Playback buttons
            if (_loadReplayButton != null)
                _loadReplayButton.onClick.AddListener(LoadSelectedReplay);
            if (_playButton != null)
                _playButton.onClick.AddListener(PlayReplay);
            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(PauseReplay);
            if (_stopReplayButton != null)
                _stopReplayButton.onClick.AddListener(StopReplay);

            // Sliders and dropdowns
            if (_progressSlider != null)
                _progressSlider.onValueChanged.AddListener(OnProgressSliderChanged);
            if (_speedDropdown != null)
                _speedDropdown.onValueChanged.AddListener(OnSpeedDropdownChanged);

            // Manager events
            if (_captureManager != null)
            {
                _captureManager.OnCaptureStarted += OnCaptureStarted;
                _captureManager.OnCaptureStopped += OnCaptureStopped;
            }

            if (_storageManager != null)
            {
                _storageManager.OnSaveCompleted += OnSaveCompleted;
            }

            if (_replayManager != null)
            {
                _replayManager.OnStateChanged += OnReplayStateChanged;
            }
        }
        #endregion

        #region Capture Functions
        private void StartCapture()
        {
            if (_captureManager != null)
            {
                _captureManager.StartCapture();
                UpdateStatus("Started packet capture");
            }
        }

        private void StopCapture()
        {
            if (_captureManager != null)
            {
                int packetCount = _captureManager.StopCapture();
                UpdateStatus($"Stopped capture. Captured {packetCount} packets");
            }
        }
        #endregion

        #region Storage Functions
        private void SaveReplay()
        {
            if (_storageManager != null && _captureManager != null)
            {
                if (_captureManager.PacketCount > 0)
                {
                    string filePath = _storageManager.SaveReplay(_captureManager);
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        UpdateStatus($"Saved replay to: {Path.GetFileName(filePath)}");
                        RefreshReplayFilesList();
                    }
                    else
                    {
                        UpdateStatus("Failed to save replay");
                    }
                }
                else
                {
                    UpdateStatus("No packets to save");
                }
            }
        }

        private void RefreshReplayFilesList()
        {
            if (_replayFilesDropdown == null || _storageManager == null)
                return;

            _replayFilesDropdown.options.Clear();

            string[] replayFiles = _storageManager.GetAvailableReplays();
            foreach (string filePath in replayFiles)
            {
                string fileName = Path.GetFileName(filePath);
                _replayFilesDropdown.options.Add(new Dropdown.OptionData(fileName));
            }

            _replayFilesDropdown.RefreshShownValue();
            UpdateStatus($"Found {replayFiles.Length} replay files");
        }

        private void DeleteSelectedReplay()
        {
            if (_replayFilesDropdown == null || _storageManager == null)
                return;

            int selectedIndex = _replayFilesDropdown.value;
            if (selectedIndex >= 0 && selectedIndex < _replayFilesDropdown.options.Count)
            {
                string[] replayFiles = _storageManager.GetAvailableReplays();
                if (selectedIndex < replayFiles.Length)
                {
                    string filePath = replayFiles[selectedIndex];
                    if (_storageManager.DeleteReplay(filePath))
                    {
                        UpdateStatus($"Deleted replay: {Path.GetFileName(filePath)}");
                        RefreshReplayFilesList();
                    }
                    else
                    {
                        UpdateStatus("Failed to delete replay");
                    }
                }
            }
        }
        #endregion

        #region Playback Functions
        private void LoadSelectedReplay()
        {
            if (_replayFilesDropdown == null || _storageManager == null || _replayManager == null)
                return;

            int selectedIndex = _replayFilesDropdown.value;
            if (selectedIndex >= 0 && selectedIndex < _replayFilesDropdown.options.Count)
            {
                string[] replayFiles = _storageManager.GetAvailableReplays();
                if (selectedIndex < replayFiles.Length)
                {
                    string filePath = replayFiles[selectedIndex];
                    if (_replayManager.LoadReplay(filePath))
                    {
                        UpdateStatus($"Loaded replay: {Path.GetFileName(filePath)}");
                        if (_progressSlider != null)
                        {
                            _progressSlider.value = 0f;
                        }
                    }
                    else
                    {
                        UpdateStatus("Failed to load replay");
                    }
                }
            }
        }

        private void PlayReplay()
        {
            if (_replayManager != null)
            {
                _replayManager.StartReplay();
            }
        }

        private void PauseReplay()
        {
            if (_replayManager != null)
            {
                _replayManager.PauseReplay();
            }
        }

        private void StopReplay()
        {
            if (_replayManager != null)
            {
                _replayManager.StopReplay();
                if (_progressSlider != null)
                {
                    _progressSlider.value = 0f;
                }
            }
        }

        private void OnProgressSliderChanged(float value)
        {
            if (_replayManager != null && _replayManager.HasReplayLoaded)
            {
                float targetTime = value * _replayManager.TotalDuration;
                _replayManager.SeekTo(targetTime);
            }
        }

        private void OnSpeedDropdownChanged(int value)
        {
            if (_replayManager != null)
            {
                _replayManager.SetPlaybackSpeed((ReplayManager.PlaybackSpeed)value);
            }
        }
        #endregion

        #region UI Updates
        private void RefreshUI()
        {
            UpdateCaptureUI();
            UpdatePlaybackUI();
        }

        private void UpdateCaptureUI()
        {
            if (_captureManager == null) return;

            bool isCapturing = _captureManager.IsCapturing;

            // Update buttons
            if (_startCaptureButton != null)
                _startCaptureButton.interactable = !isCapturing;
            if (_stopCaptureButton != null)
                _stopCaptureButton.interactable = isCapturing;
            if (_saveReplayButton != null)
                _saveReplayButton.interactable = !isCapturing && _captureManager.PacketCount > 0;

            // Update status text
            if (_captureStatusText != null)
            {
                _captureStatusText.text = isCapturing ? "CAPTURING" : "STOPPED";
                _captureStatusText.color = isCapturing ? Color.red : Color.gray;
            }

            // Update packet count
            if (_packetCountText != null)
                _packetCountText.text = $"Packets: {_captureManager.PacketCount}";

            // Update memory size
            if (_memorySizeText != null)
            {
                float sizeKB = _captureManager.MemoryUsage / 1024f;
                _memorySizeText.text = $"Memory: {sizeKB:F1} KB";
            }
        }

        private void UpdatePlaybackUI()
        {
            if (_replayManager == null) return;

            bool hasReplay = _replayManager.HasReplayLoaded;
            bool isPlaying = _replayManager.CurrentState == ReplayManager.PlaybackState.Playing;

            // Update buttons
            if (_loadReplayButton != null)
                _loadReplayButton.interactable = !isPlaying;
            if (_playButton != null)
                _playButton.interactable = hasReplay && !isPlaying;
            if (_pauseButton != null)
                _pauseButton.interactable = hasReplay && isPlaying;
            if (_stopReplayButton != null)
                _stopReplayButton.interactable = hasReplay;
        }

        private void UpdateReplayProgress()
        {
            if (_replayManager == null || !_replayManager.HasReplayLoaded)
                return;

            // Update progress slider
            if (_progressSlider != null && _replayManager.CurrentState == ReplayManager.PlaybackState.Playing)
            {
                _progressSlider.value = _replayManager.Progress;
            }

            // Update time display
            if (_timeDisplayText != null)
            {
                float currentTime = _replayManager.CurrentTime;
                float totalTime = _replayManager.TotalDuration;
                _timeDisplayText.text = $"{currentTime:F1}s / {totalTime:F1}s";
            }
        }

        private void UpdateStatus(string message)
        {
            if (_statusText != null)
            {
                _statusText.text = $"[{System.DateTime.Now:HH:mm:ss}] {message}";
            }
            Debug.Log($"ReplayUI: {message}");
        }
        #endregion

        #region Event Handlers
        private void OnCaptureStarted(System.Guid sessionId)
        {
            RefreshUI();
        }

        private void OnCaptureStopped(System.Guid sessionId, int packetCount)
        {
            RefreshUI();
        }

        private void OnSaveCompleted(string filePath, bool success)
        {
            RefreshUI();
        }

        private void OnReplayStateChanged(ReplayManager.PlaybackState state)
        {
            RefreshUI();
            UpdateStatus($"Replay state: {state}");
        }
        #endregion

        #region Unity Events
        private void OnDestroy()
        {
            // Unsubscribe from events
            if (_captureManager != null)
            {
                _captureManager.OnCaptureStarted -= OnCaptureStarted;
                _captureManager.OnCaptureStopped -= OnCaptureStopped;
            }

            if (_storageManager != null)
            {
                _storageManager.OnSaveCompleted -= OnSaveCompleted;
            }

            if (_replayManager != null)
            {
                _replayManager.OnStateChanged -= OnReplayStateChanged;
            }
        }
        #endregion
    }
}