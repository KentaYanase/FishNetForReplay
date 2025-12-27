using FishNet.Managing;
using FishNet.Managing.Transporting;
using FishNet.Transporting;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// Captures network packets for replay functionality.
    /// </summary>
    [AddComponentMenu("FishNet/PacketReplay/PacketCaptureManager")]
    public class PacketCaptureManager : MonoBehaviour
    {
        #region Types
        /// <summary>
        /// Structure representing a captured packet header.
        /// </summary>
        [Serializable]
        public struct CapturedPacket
        {
            public float Timestamp;
            public uint TickStamp;
            public ushort DataLength;
            public ushort ConnectionId;
            public byte Channel;
            public bool IsServerPacket;
        }
        #endregion

        #region Private
        /// <summary>
        /// NetworkManager reference.
        /// </summary>
        private NetworkManager _networkManager;
        
        /// <summary>
        /// List of captured packet headers.
        /// </summary>
        private List<CapturedPacket> _packetHeaders = new List<CapturedPacket>();
        
        /// <summary>
        /// Stream containing raw packet data.
        /// </summary>
        private MemoryStream _packetDataStream = new MemoryStream();
        
        /// <summary>
        /// Whether packet capture is currently active.
        /// </summary>
        private bool _isCapturing = false;
        
        /// <summary>
        /// Session ID for current capture session.
        /// </summary>
        private Guid _sessionId = Guid.NewGuid();
        
        /// <summary>
        /// Start time of capture session.
        /// </summary>
        private DateTime _captureStartTime;
        
        /// <summary>
        /// Maximum number of packets to capture before auto-stop.
        /// </summary>
        [SerializeField]
        private int _maxPackets = 100000;
        
        /// <summary>
        /// Maximum memory usage for packet data (in bytes).
        /// </summary>
        [SerializeField]
        private long _maxMemoryUsage = 100 * 1024 * 1024; // 100MB
        #endregion

        #region Public Properties
        /// <summary>
        /// Whether packet capture is currently active.
        /// </summary>
        public bool IsCapturing => _isCapturing;
        
        /// <summary>
        /// Current session ID.
        /// </summary>
        public Guid SessionId => _sessionId;
        
        /// <summary>
        /// Number of packets captured in current session.
        /// </summary>
        public int PacketCount => _packetHeaders.Count;
        
        /// <summary>
        /// Memory usage of captured packet data.
        /// </summary>
        public long MemoryUsage => _packetDataStream.Length;
        
        /// <summary>
        /// Start time of current capture session.
        /// </summary>
        public DateTime CaptureStartTime => _captureStartTime;
        #endregion

        #region Events
        /// <summary>
        /// Called when packet capture starts.
        /// </summary>
        public event Action<Guid> OnCaptureStarted;
        
        /// <summary>
        /// Called when packet capture stops.
        /// </summary>
        public event Action<Guid, int> OnCaptureStopped;
        
        /// <summary>
        /// Called when a packet is captured.
        /// </summary>
        public event Action<CapturedPacket> OnPacketCaptured;
        
        /// <summary>
        /// Called when capture limits are reached.
        /// </summary>
        public event Action<string> OnCaptureLimitReached;
        #endregion

        #region Unity Methods
        private void Awake()
        {
            _networkManager = FindObjectOfType<NetworkManager>();
            if (_networkManager == null)
            {
                Debug.LogError("PacketCaptureManager: NetworkManager not found!");
                enabled = false;
                return;
            }
        }

        private void Start()
        {
            // Subscribe to transport events
            SubscribeToTransportEvents();
        }

        private void OnDestroy()
        {
            // Unsubscribe from transport events
            UnsubscribeFromTransportEvents();
            
            // Stop capture if active
            if (_isCapturing)
            {
                StopCapture();
            }
            
            // Dispose streams
            _packetDataStream?.Dispose();
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Starts packet capture.
        /// </summary>
        /// <returns>Session ID for the capture session.</returns>
        public Guid StartCapture()
        {
            if (_isCapturing)
            {
                Debug.LogWarning("PacketCaptureManager: Capture already in progress!");
                return _sessionId;
            }

            // Reset capture state
            _sessionId = Guid.NewGuid();
            _captureStartTime = DateTime.Now;
            _packetHeaders.Clear();
            _packetDataStream.Position = 0;
            _packetDataStream.SetLength(0);
            
            _isCapturing = true;
            
            Debug.Log($"PacketCaptureManager: Started capture session {_sessionId}");
            OnCaptureStarted?.Invoke(_sessionId);
            
            return _sessionId;
        }

        /// <summary>
        /// Stops packet capture.
        /// </summary>
        /// <returns>Number of packets captured.</returns>
        public int StopCapture()
        {
            if (!_isCapturing)
            {
                Debug.LogWarning("PacketCaptureManager: No capture in progress!");
                return 0;
            }

            _isCapturing = false;
            int packetCount = _packetHeaders.Count;
            
            Debug.Log($"PacketCaptureManager: Stopped capture session {_sessionId}. Captured {packetCount} packets ({MemoryUsage / 1024}KB)");
            OnCaptureStopped?.Invoke(_sessionId, packetCount);
            
            return packetCount;
        }

        /// <summary>
        /// Gets the captured packet headers.
        /// </summary>
        /// <returns>List of captured packet headers.</returns>
        public List<CapturedPacket> GetPacketHeaders()
        {
            return new List<CapturedPacket>(_packetHeaders);
        }

        /// <summary>
        /// Gets the raw packet data.
        /// </summary>
        /// <returns>Raw packet data as byte array.</returns>
        public byte[] GetPacketData()
        {
            return _packetDataStream.ToArray();
        }

        /// <summary>
        /// Clears all captured data.
        /// </summary>
        public void ClearCapturedData()
        {
            _packetHeaders.Clear();
            _packetDataStream.Position = 0;
            _packetDataStream.SetLength(0);
            
            Debug.Log("PacketCaptureManager: Cleared captured data");
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Subscribes to transport events for packet capture.
        /// </summary>
        private void SubscribeToTransportEvents()
        {
            if (_networkManager?.TransportManager != null)
            {
                _networkManager.TransportManager.OnClientReceivedData += OnClientReceivedData;
                _networkManager.TransportManager.OnServerReceivedData += OnServerReceivedData;
            }
        }

        /// <summary>
        /// Unsubscribes from transport events.
        /// </summary>
        private void UnsubscribeFromTransportEvents()
        {
            if (_networkManager?.TransportManager != null)
            {
                _networkManager.TransportManager.OnClientReceivedData -= OnClientReceivedData;
                _networkManager.TransportManager.OnServerReceivedData -= OnServerReceivedData;
            }
        }

        /// <summary>
        /// Handles client received data events.
        /// </summary>
        private void OnClientReceivedData(ClientReceivedDataArgs args)
        {
            if (!_isCapturing) return;
            
            CapturePacket(args.Data, 0, args.Channel, false);
        }

        /// <summary>
        /// Handles server received data events.
        /// </summary>
        private void OnServerReceivedData(ServerReceivedDataArgs args)
        {
            if (!_isCapturing) return;
            
            // In host mode, we want to capture server-side packets too
            // This includes ServerRpc calls from the local client to the local server
            CapturePacket(args.Data, (ushort)args.ConnectionId, args.Channel, true);
        }

        /// <summary>
        /// Captures a network packet.
        /// </summary>
        private void CapturePacket(ArraySegment<byte> data, ushort connectionId, byte channel, bool isServerPacket)
        {
            if (!_isCapturing) return;
            
            // Check limits
            if (CheckCaptureLimits())
                return;

            var packet = new CapturedPacket
            {
                Timestamp = Time.time,
                TickStamp = _networkManager?.TimeManager?.Tick ?? 0,
                DataLength = (ushort)data.Count,
                ConnectionId = connectionId,
                Channel = channel,
                IsServerPacket = isServerPacket
            };

            // Add packet header
            _packetHeaders.Add(packet);
            
            // Write packet data to stream
            _packetDataStream.Write(data.Array, data.Offset, data.Count);
            
            // Trigger event
            OnPacketCaptured?.Invoke(packet);

            // Log periodically for debugging
            if (_packetHeaders.Count % 1000 == 0)
            {
                Debug.Log($"PacketCaptureManager: Captured {_packetHeaders.Count} packets ({MemoryUsage / 1024}KB)");
            }
        }

        /// <summary>
        /// Checks if capture limits have been reached.
        /// </summary>
        /// <returns>True if limits reached and capture should stop.</returns>
        private bool CheckCaptureLimits()
        {
            // Check packet count limit
            if (_packetHeaders.Count >= _maxPackets)
            {
                string message = $"Reached maximum packet limit ({_maxPackets}). Stopping capture.";
                Debug.LogWarning($"PacketCaptureManager: {message}");
                OnCaptureLimitReached?.Invoke(message);
                StopCapture();
                return true;
            }

            // Check memory usage limit
            if (_packetDataStream.Length >= _maxMemoryUsage)
            {
                string message = $"Reached maximum memory usage ({_maxMemoryUsage / (1024 * 1024)}MB). Stopping capture.";
                Debug.LogWarning($"PacketCaptureManager: {message}");
                OnCaptureLimitReached?.Invoke(message);
                StopCapture();
                return true;
            }

            return false;
        }
        #endregion
    }
}