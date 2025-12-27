using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// Manages storage and retrieval of captured packet data.
    /// </summary>
    [AddComponentMenu("FishNet/PacketReplay/PacketStorageManager")]
    public class PacketStorageManager : MonoBehaviour
    {
        #region Private Fields
        /// <summary>
        /// Directory path for saving replay files.
        /// </summary>
        private string _replayDirectory;
        
        /// <summary>
        /// Whether to use compression for packet data.
        /// </summary>
        [SerializeField]
        private bool _useCompression = true;
        
        /// <summary>
        /// Compression level (0-9, where 9 is maximum compression).
        /// </summary>
        [SerializeField]
        private CompressionLevel _compressionLevel = CompressionLevel.Optimal;
        
        /// <summary>
        /// Maximum file size in bytes before splitting.
        /// </summary>
        [SerializeField]
        private long _maxFileSize = 500 * 1024 * 1024; // 500MB
        #endregion

        #region Events
        /// <summary>
        /// Called when replay save starts.
        /// </summary>
        public event Action<string> OnSaveStarted;
        
        /// <summary>
        /// Called when replay save completes.
        /// </summary>
        public event Action<string, bool> OnSaveCompleted;
        
        /// <summary>
        /// Called when replay load starts.
        /// </summary>
        public event Action<string> OnLoadStarted;
        
        /// <summary>
        /// Called when replay load completes.
        /// </summary>
        public event Action<string, bool> OnLoadCompleted;
        #endregion

        #region Unity Methods
        private void Awake()
        {
            // Initialize replay directory
            _replayDirectory = Path.Combine(Application.persistentDataPath, "Replays");
            
            if (!Directory.Exists(_replayDirectory))
            {
                Directory.CreateDirectory(_replayDirectory);
                Debug.Log($"PacketStorageManager: Created replay directory at {_replayDirectory}");
            }
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Saves captured packet data to a replay file.
        /// </summary>
        /// <param name="captureManager">Source capture manager.</param>
        /// <param name="customFileName">Custom filename (optional).</param>
        /// <returns>Path to saved file, or null if failed.</returns>
        public string SaveReplay(PacketCaptureManager captureManager, string customFileName = null)
        {
            if (captureManager == null)
            {
                Debug.LogError("PacketStorageManager: CaptureManager is null!");
                return null;
            }

            if (captureManager.PacketCount == 0)
            {
                Debug.LogWarning("PacketStorageManager: No packets to save!");
                return null;
            }

            try
            {
                string fileName = customFileName ?? GenerateFileName(captureManager.SessionId);
                string filePath = Path.Combine(_replayDirectory, fileName);
                
                OnSaveStarted?.Invoke(filePath);
                Debug.Log($"PacketStorageManager: Saving replay to {filePath}");

                var packetHeaders = captureManager.GetPacketHeaders();
                var packetData = captureManager.GetPacketData();

                SaveReplayFile(filePath, captureManager.SessionId, packetHeaders, packetData);
                
                OnSaveCompleted?.Invoke(filePath, true);
                Debug.Log($"PacketStorageManager: Successfully saved {packetHeaders.Count} packets to {filePath}");
                
                return filePath;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketStorageManager: Failed to save replay - {ex.Message}");
                OnSaveCompleted?.Invoke(null, false);
                return null;
            }
        }

        /// <summary>
        /// Loads a replay file.
        /// </summary>
        /// <param name="filePath">Path to replay file.</param>
        /// <returns>ReplayReader instance, or null if failed.</returns>
        public ReplayReader LoadReplay(string filePath)
        {
            if (!File.Exists(filePath))
            {
                Debug.LogError($"PacketStorageManager: Replay file not found: {filePath}");
                return null;
            }

            try
            {
                OnLoadStarted?.Invoke(filePath);
                Debug.Log($"PacketStorageManager: Loading replay from {filePath}");

                var reader = new ReplayReader(filePath);
                
                OnLoadCompleted?.Invoke(filePath, true);
                Debug.Log($"PacketStorageManager: Successfully loaded replay with {reader.PacketCount} packets");
                
                return reader;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketStorageManager: Failed to load replay - {ex.Message}");
                OnLoadCompleted?.Invoke(filePath, false);
                return null;
            }
        }

        /// <summary>
        /// Lists all available replay files.
        /// </summary>
        /// <returns>Array of replay file paths.</returns>
        public string[] GetAvailableReplays()
        {
            try
            {
                return Directory.GetFiles(_replayDirectory, "*.fnreplay", SearchOption.TopDirectoryOnly);
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketStorageManager: Failed to list replays - {ex.Message}");
                return new string[0];
            }
        }

        /// <summary>
        /// Deletes a replay file.
        /// </summary>
        /// <param name="filePath">Path to replay file.</param>
        /// <returns>True if successful.</returns>
        public bool DeleteReplay(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    Debug.Log($"PacketStorageManager: Deleted replay file {filePath}");
                    return true;
                }
                else
                {
                    Debug.LogWarning($"PacketStorageManager: File not found for deletion: {filePath}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketStorageManager: Failed to delete replay - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Gets replay file info without fully loading it.
        /// </summary>
        /// <param name="filePath">Path to replay file.</param>
        /// <returns>Replay file header info.</returns>
        public ReplayFileHeader? GetReplayInfo(string filePath)
        {
            try
            {
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                using (var reader = new BinaryReader(fs))
                {
                    return ReadHeader(reader);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"PacketStorageManager: Failed to read replay info - {ex.Message}");
                return null;
            }
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Saves replay data to a binary file.
        /// </summary>
        private void SaveReplayFile(string filePath, Guid sessionId, 
                                   List<PacketCaptureManager.CapturedPacket> packetHeaders, 
                                   byte[] packetData)
        {
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            using (var writer = new BinaryWriter(fs))
            {
                // Compress packet data if enabled
                byte[] finalPacketData = packetData;
                if (_useCompression && packetData.Length > 0)
                {
                    finalPacketData = CompressData(packetData);
                }

                // Write header
                var header = ReplayFileHeader.Create(sessionId, (uint)packetHeaders.Count, 
                                                   (uint)finalPacketData.Length, (uint)packetData.Length);
                WriteHeader(writer, header);

                // Write packet indices
                uint dataOffset = 0;
                foreach (var packet in packetHeaders)
                {
                    WritePacketIndex(writer, packet, dataOffset);
                    dataOffset += packet.DataLength;
                }

                // Write compressed packet data
                writer.Write(finalPacketData);
            }
        }

        /// <summary>
        /// Writes file header to binary stream.
        /// </summary>
        private void WriteHeader(BinaryWriter writer, ReplayFileHeader header)
        {
            writer.Write(header.MagicNumber);
            writer.Write(header.Version);
            writer.Write(header.SessionId.ToByteArray());
            writer.Write(header.StartTimeTicks);
            writer.Write(header.PacketCount);
            writer.Write(header.MetadataLength);
            writer.Write(header.CompressedDataSize);
            writer.Write(header.UncompressedDataSize);
            writer.Write(header.Reserved1);
            writer.Write(header.Reserved2);
            writer.Write(header.Reserved3);
            writer.Write(header.Reserved4);
        }

        /// <summary>
        /// Reads file header from binary stream.
        /// </summary>
        private ReplayFileHeader ReadHeader(BinaryReader reader)
        {
            var header = new ReplayFileHeader
            {
                MagicNumber = reader.ReadUInt32(),
                Version = reader.ReadUInt32(),
                SessionId = new Guid(reader.ReadBytes(16)),
                StartTimeTicks = reader.ReadInt64(),
                PacketCount = reader.ReadUInt32(),
                MetadataLength = reader.ReadUInt32(),
                CompressedDataSize = reader.ReadUInt32(),
                UncompressedDataSize = reader.ReadUInt32(),
                Reserved1 = reader.ReadUInt32(),
                Reserved2 = reader.ReadUInt32(),
                Reserved3 = reader.ReadUInt32(),
                Reserved4 = reader.ReadUInt32()
            };

            if (!header.IsValid())
            {
                throw new InvalidDataException("Invalid replay file header");
            }

            return header;
        }

        /// <summary>
        /// Writes packet index entry to binary stream.
        /// </summary>
        private void WritePacketIndex(BinaryWriter writer, PacketCaptureManager.CapturedPacket packet, uint dataOffset)
        {
            writer.Write(packet.Timestamp);
            writer.Write(packet.TickStamp);
            writer.Write(dataOffset);
            writer.Write(packet.DataLength);
            writer.Write(packet.ConnectionId);
        }

        /// <summary>
        /// Compresses byte array using GZip.
        /// </summary>
        private byte[] CompressData(byte[] data)
        {
            using (var output = new MemoryStream())
            {
                using (var gzip = new GZipStream(output, _compressionLevel))
                {
                    gzip.Write(data, 0, data.Length);
                }
                return output.ToArray();
            }
        }

        /// <summary>
        /// Decompresses byte array using GZip.
        /// </summary>
        private byte[] DecompressData(byte[] compressedData, int originalSize)
        {
            using (var input = new MemoryStream(compressedData))
            using (var gzip = new GZipStream(input, CompressionMode.Decompress))
            {
                var result = new byte[originalSize];
                int offset = 0;
                int remaining = originalSize;
                
                while (remaining > 0)
                {
                    int read = gzip.Read(result, offset, remaining);
                    if (read == 0)
                        break;
                    offset += read;
                    remaining -= read;
                }
                
                return result;
            }
        }

        /// <summary>
        /// Generates filename for replay file.
        /// </summary>
        private string GenerateFileName(Guid sessionId)
        {
            return $"replay_{sessionId}_{DateTime.Now:yyyyMMdd_HHmmss}.fnreplay";
        }
        #endregion
    }
}