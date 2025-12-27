using FishNet.Managing;
using FishNet.Serializing;
using FishNet.Transporting;
using System;
using System.Reflection;
using UnityEngine;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// キャプチャしたパケットをFishNetのパケット処理パイプラインに直接注入します。
    /// </summary>
    public class PacketInjector
    {
        #region Private Fields
        /// <summary>
        /// NetworkManager reference.
        /// </summary>
        private NetworkManager _networkManager;
        
        /// <summary>
        /// Whether injection is currently enabled.
        /// </summary>
        private bool _injectionEnabled = true;
        
        /// <summary>
        /// Number of packets injected.
        /// </summary>
        private int _injectedPacketCount = 0;
        
        /// <summary>
        /// Number of failed injection attempts.
        /// </summary>
        private int _failedInjectionCount = 0;
        #endregion

        #region Public Properties
        /// <summary>
        /// Whether packet injection is enabled.
        /// </summary>
        public bool InjectionEnabled
        {
            get => _injectionEnabled;
            set => _injectionEnabled = value;
        }
        
        /// <summary>
        /// Number of packets successfully injected.
        /// </summary>
        public int InjectedPacketCount => _injectedPacketCount;
        
        /// <summary>
        /// Number of failed injection attempts.
        /// </summary>
        public int FailedInjectionCount => _failedInjectionCount;
        #endregion

        #region Events
        /// <summary>
        /// Called when a packet is successfully injected.
        /// </summary>
        public event Action<PacketId, int> OnPacketInjected; // (packetId, connectionId)
        
        /// <summary>
        /// Called when packet injection fails.
        /// </summary>
        public event Action<string> OnInjectionFailed; // (error message)
        #endregion

        #region Constructor
        /// <summary>
        /// Creates a new PacketInjector.
        /// </summary>
        /// <param name="networkManager">NetworkManager instance.</param>
        public PacketInjector(NetworkManager networkManager)
        {
            _networkManager = networkManager ?? throw new ArgumentNullException(nameof(networkManager));
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// FishNetの処理パイプラインにパケットを注入します。
        /// </summary>
        /// <param name="packetData">生のパケットデータ。</param>
        /// <param name="connectionId">送信元接続ID。</param>
        /// <returns>注入が成功した場合はtrue。</returns>
        public bool InjectPacket(ArraySegment<byte> packetData, int connectionId)
        {
            if (!_injectionEnabled)
                return false;

            if (_networkManager == null)
            {
                OnInjectionFailed?.Invoke("NetworkManager is null");
                _failedInjectionCount++;
                return false;
            }

            try
            {
                // Inject packets if we're in client mode (including host mode)
                // Note: Host mode has both IsClient and IsServerStarted as true
                if (!_networkManager.IsClient)
                {
                    OnInjectionFailed?.Invoke("Not in client mode");
                    _failedInjectionCount++;
                    return false;
                }

                return ProcessPacket(packetData, connectionId);
            }
            catch (Exception ex)
            {
                string error = $"Exception during packet injection: {ex.Message}";
                Debug.LogError($"PacketInjector: {error}");
                OnInjectionFailed?.Invoke(error);
                _failedInjectionCount++;
                return false;
            }
        }

        /// <summary>
        /// Resets injection statistics.
        /// </summary>
        public void ResetStatistics()
        {
            _injectedPacketCount = 0;
            _failedInjectionCount = 0;
        }

        /// <summary>
        /// Gets injection success rate.
        /// </summary>
        /// <returns>Success rate as percentage (0-100).</returns>
        public float GetSuccessRate()
        {
            int total = _injectedPacketCount + _failedInjectionCount;
            return total > 0 ? (_injectedPacketCount * 100f / total) : 100f;
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Processes a packet for replay injection.
        /// Handles both client-to-server (ServerRpc) and server-to-client packets.
        /// </summary>
        /// <param name="data">Packet data.</param>
        /// <param name="connectionId">Connection ID.</param>
        /// <returns>True if processed successfully.</returns>
        private bool ProcessPacket(ArraySegment<byte> data, int connectionId)
        {
            try
            {
                // Create reader for the packet data
                using (var reader = new Reader(data, _networkManager))
                {
                    // Read packet ID
                    PacketId packetId = reader.ReadPacketId();
                    
                    // Log packet processing for debugging
                    //Debug.Log($"PacketInjector: Processing {packetId} packet ({data.Count} bytes)");

                    // Route packet to appropriate handler based on packet ID
                    bool success = RoutePacket(packetId, reader, connectionId);
                    
                    if (success)
                    {
                        _injectedPacketCount++;
                        OnPacketInjected?.Invoke(packetId, connectionId);
                        return true;
                    }
                    else
                    {
                        OnInjectionFailed?.Invoke($"Failed to route {packetId} packet");
                        _failedInjectionCount++;
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                OnInjectionFailed?.Invoke($"Error processing packet: {ex.Message}");
                _failedInjectionCount++;
                return false;
            }
        }

        /// <summary>
        /// Routes packet to appropriate handler based on packet ID.
        /// </summary>
        /// <param name="packetId">Packet identifier.</param>
        /// <param name="reader">Reader containing packet data.</param>
        /// <param name="connectionId">Source connection ID.</param>
        /// <returns>True if routed successfully.</returns>
        private bool RoutePacket(PacketId packetId, Reader reader, int connectionId)
        {
            try
            {
                // Get the client manager
                var clientManager = _networkManager.ClientManager;
                if (clientManager == null)
                {
                    Debug.LogError("PacketInjector: ClientManager is null");
                    return false;
                }

                // Use reliable channel as default for replay packets
                Channel channel = Channel.Reliable;

                // Route based on packet type
                switch (packetId)
                {
                    case PacketId.ObjectSpawn:
                        return HandleObjectSpawn(reader, clientManager, channel);
                        
                    case PacketId.ObjectDespawn:
                        return HandleObjectDespawn(reader, clientManager, channel);
                        
                    case PacketId.SyncType:
                        return HandleSyncType(reader, clientManager, channel);
                        
                    case PacketId.ServerRpc:
                        return HandleServerRpc(reader, clientManager, channel);
                        
                    case PacketId.ObserversRpc:
                        return HandleObserversRpc(reader, clientManager, channel);
                        
                    case PacketId.TargetRpc:
                        return HandleTargetRpc(reader, clientManager, channel);
                        
                    case PacketId.OwnershipChange:
                        return HandleOwnershipChange(reader, clientManager, channel);
                        
                    case PacketId.Broadcast:
                        return HandleBroadcast(reader, clientManager, channel);
                        
                    case PacketId.StateUpdate:
                        return HandleStateUpdate(reader, clientManager, channel);
                        
                    case PacketId.BulkSpawnOrDespawn:
                        return HandleBulkSpawnOrDespawn(reader, clientManager, channel);
                        
                    case PacketId.PingPong:
                        // Skip ping/pong packets in replay
                        return true;
                        
                    case PacketId.TimingUpdate:
                        // Skip timing updates in replay
                        return true;
                        
                    default:
                        Debug.LogWarning($"PacketInjector: Unhandled packet type: {packetId}");
                        return true; // Don't fail for unknown packets
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error routing {packetId} packet - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles ObjectSpawn packets.
        /// </summary>
        private bool HandleObjectSpawn(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // Call FishNet's internal object spawn processing
                // This uses the same method that ClientManager.ParseReader calls
                clientManager.Objects.ReadSpawn(reader);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling ObjectSpawn - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles ObjectDespawn packets.
        /// </summary>
        private bool HandleObjectDespawn(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // Call FishNet's internal object despawn processing
                // This uses the same method that ClientManager.ParseReader calls
                clientManager.Objects.CacheDespawn(reader);
                // Need to iterate the object cache to process the despawn
                clientManager.Objects.IterateObjectCache();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling ObjectDespawn - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles SyncType packets.
        /// </summary>
        private bool HandleSyncType(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // Call FishNet's internal SyncType processing
                clientManager.Objects.ParseSyncType(reader, channel);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling SyncType - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles ServerRpc packets.
        /// ServerRpc is sent from client to server, so in replay we need to inject it to the server side.
        /// In host mode, this allows local client RPCs to be properly replayed.
        /// </summary>
        private bool HandleServerRpc(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // ServerRpc packets need to be sent to ServerManager, not ClientManager
                // In host mode (IsServerStarted == true), inject to server pipeline
                // In client-only mode, skip (ServerRpc is not relevant for pure clients in replay)
                
                if (_networkManager.IsServerStarted)
                {
                    // Get the server connection for the local client
                    var serverManager = _networkManager.ServerManager;
                    if (serverManager != null)
                    {
                        // Use ServerManager.Objects.ParseServerRpc to process
                        // Get local connection as sender
                        var conn = clientManager.Connection;
                        if (conn != null)
                        {
                            serverManager.Objects.ParseServerRpc(reader, conn, channel);
                            return true;
                        }
                    }
                }
                
                // If not in host mode or connection not found, just consume the packet
                Debug.Log("PacketInjector: Skipping ServerRpc packet (not in host mode or no connection)");
                reader.Clear();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling ServerRpc - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles ObserversRpc packets.
        /// </summary>
        private bool HandleObserversRpc(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // Call FishNet's internal ObserversRpc processing
                clientManager.Objects.ParseObserversRpc(reader, channel);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling ObserversRpc - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles TargetRpc packets.
        /// </summary>
        private bool HandleTargetRpc(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // Call FishNet's internal TargetRpc processing
                clientManager.Objects.ParseTargetRpc(reader, channel);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling TargetRpc - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles OwnershipChange packets.
        /// </summary>
        private bool HandleOwnershipChange(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // Call FishNet's internal OwnershipChange processing
                clientManager.Objects.ParseOwnershipChange(reader);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling OwnershipChange - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles Broadcast packets.
        /// </summary>
        private bool HandleBroadcast(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // Call FishNet's internal Broadcast processing
                // This should be handled by ClientManager.ParseBroadcast method
                // Use reflection to call the private method
                var parseMethod = typeof(FishNet.Managing.Client.ClientManager)
                    .GetMethod("ParseBroadcast", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (parseMethod != null)
                {
                    parseMethod.Invoke(clientManager, new object[] { reader, channel });
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling Broadcast - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles StateUpdate packets.
        /// </summary>
        private bool HandleStateUpdate(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // Call FishNet's internal StateUpdate processing via PredictionManager
                _networkManager.PredictionManager.ParseStateUpdate(reader, channel);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling StateUpdate - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handles BulkSpawnOrDespawn packets.
        /// </summary>
        private bool HandleBulkSpawnOrDespawn(Reader reader, FishNet.Managing.Client.ClientManager clientManager, Channel channel)
        {
            try
            {
                // BulkSpawnOrDespawn is a performance optimization packet type
                // For replay purposes, we can process it as individual spawn/despawn operations
                // Read the bulk data and process each operation individually
                
                // This is a simplified implementation - actual bulk processing would need
                // more specific handling based on FishNet's internal bulk format
                Debug.Log("PacketInjector: Processing BulkSpawnOrDespawn packet (simplified)");
                
                // For now, just consume the packet data without processing
                // In a full implementation, this would parse the bulk format and
                // call ReadSpawn/CacheDespawn for each object
                reader.Clear();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketInjector: Error handling BulkSpawnOrDespawn - {ex.Message}");
                return false;
            }
        }
        #endregion
    }
}