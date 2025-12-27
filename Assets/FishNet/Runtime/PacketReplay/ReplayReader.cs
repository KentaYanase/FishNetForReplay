using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// Reads replay files and provides access to packet data.
    /// </summary>
    public class ReplayReader : IDisposable
    {
        #region Private Fields
        /// <summary>
        /// File stream for reading replay data.
        /// </summary>
        private FileStream _fileStream;
        
        /// <summary>
        /// Binary reader for structured data access.
        /// </summary>
        private BinaryReader _reader;
        
        /// <summary>
        /// File header information.
        /// </summary>
        private ReplayFileHeader _header;
        
        /// <summary>
        /// Array of packet indices for fast access.
        /// </summary>
        private PacketIndex[] _packetIndices;
        
        /// <summary>
        /// Decompressed packet data.
        /// </summary>
        private byte[] _packetData;
        
        /// <summary>
        /// Whether the reader has been disposed.
        /// </summary>
        private bool _disposed = false;
        
        /// <summary>
        /// File path for debugging.
        /// </summary>
        private string _filePath;
        #endregion

        #region Public Properties
        /// <summary>
        /// Number of packets in the replay.
        /// </summary>
        public uint PacketCount => _header.PacketCount;
        
        /// <summary>
        /// Session ID of the replay.
        /// </summary>
        public Guid SessionId => _header.SessionId;
        
        /// <summary>
        /// Start time of the capture session.
        /// </summary>
        public DateTime StartTime => new DateTime(_header.StartTimeTicks);
        
        /// <summary>
        /// File format version.
        /// </summary>
        public uint Version => _header.Version;
        
        /// <summary>
        /// Whether the reader is valid and ready for use.
        /// </summary>
        public bool IsValid => !_disposed && _packetData != null;
        
        /// <summary>
        /// Size of uncompressed packet data.
        /// </summary>
        public uint DataSize => _header.UncompressedDataSize;
        #endregion

        #region Constructor / Destructor
        /// <summary>
        /// Creates a new ReplayReader from file path.
        /// </summary>
        /// <param name="filePath">Path to replay file.</param>
        public ReplayReader(string filePath)
        {
            _filePath = filePath;
            InitializeReader(filePath);
        }

        /// <summary>
        /// Finalizer.
        /// </summary>
        ~ReplayReader()
        {
            Dispose(false);
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Gets packet index information at specified position.
        /// </summary>
        /// <param name="index">Packet index.</param>
        /// <returns>Packet index data.</returns>
        public PacketIndex GetPacketAt(int index)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ReplayReader));
                
            if (index < 0 || index >= _packetIndices.Length)
                throw new ArgumentOutOfRangeException(nameof(index));

            return _packetIndices[index];
        }

        /// <summary>
        /// Gets packet data at specified index.
        /// </summary>
        /// <param name="index">Packet index.</param>
        /// <returns>Packet data as ArraySegment.</returns>
        public ArraySegment<byte> GetPacketData(int index)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ReplayReader));
                
            if (index < 0 || index >= _packetIndices.Length)
                throw new ArgumentOutOfRangeException(nameof(index));

            var packetIndex = _packetIndices[index];
            return new ArraySegment<byte>(_packetData, (int)packetIndex.DataOffset, packetIndex.DataLength);
        }

        /// <summary>
        /// Gets all packets that should be played at the specified time.
        /// </summary>
        /// <param name="replayTime">Time since replay start.</param>
        /// <returns>Array of packet indices to play.</returns>
        public int[] GetPacketsAtTime(float replayTime)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ReplayReader));

            var result = new System.Collections.Generic.List<int>();
            
            for (int i = 0; i < _packetIndices.Length; i++)
            {
                if (_packetIndices[i].Timestamp <= replayTime)
                {
                    result.Add(i);
                }
                else
                {
                    break; // Indices are sorted by timestamp
                }
            }
            
            return result.ToArray();
        }

        /// <summary>
        /// Finds the next packet index after the specified time.
        /// </summary>
        /// <param name="replayTime">Current replay time.</param>
        /// <returns>Next packet index, or -1 if none found.</returns>
        public int FindNextPacketIndex(float replayTime)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ReplayReader));

            for (int i = 0; i < _packetIndices.Length; i++)
            {
                if (_packetIndices[i].Timestamp > replayTime)
                {
                    return i;
                }
            }
            
            return -1; // No more packets
        }

        /// <summary>
        /// Gets the total duration of the replay.
        /// </summary>
        /// <returns>Duration in seconds.</returns>
        public float GetDuration()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ReplayReader));
                
            if (_packetIndices.Length == 0)
                return 0f;

            return _packetIndices[_packetIndices.Length - 1].Timestamp;
        }

        /// <summary>
        /// Disposes the reader and releases resources.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Initializes the reader with file data.
        /// </summary>
        private void InitializeReader(string filePath)
        {
            try
            {
                _fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                _reader = new BinaryReader(_fileStream);
                
                // Load header
                LoadHeader();
                
                // Load packet indices
                LoadPacketIndices();
                
                // Load and decompress packet data
                LoadPacketData();
                
                Debug.Log($"ReplayReader: Loaded replay with {PacketCount} packets from {filePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"ReplayReader: Failed to initialize - {ex.Message}");
                Dispose();
                throw;
            }
        }

        /// <summary>
        /// Loads file header.
        /// </summary>
        private void LoadHeader()
        {
            _header = new ReplayFileHeader
            {
                MagicNumber = _reader.ReadUInt32(),
                Version = _reader.ReadUInt32(),
                SessionId = new Guid(_reader.ReadBytes(16)),
                StartTimeTicks = _reader.ReadInt64(),
                PacketCount = _reader.ReadUInt32(),
                MetadataLength = _reader.ReadUInt32(),
                CompressedDataSize = _reader.ReadUInt32(),
                UncompressedDataSize = _reader.ReadUInt32(),
                Reserved1 = _reader.ReadUInt32(),
                Reserved2 = _reader.ReadUInt32(),
                Reserved3 = _reader.ReadUInt32(),
                Reserved4 = _reader.ReadUInt32()
            };

            if (!_header.IsValid())
            {
                throw new InvalidDataException($"Invalid replay file header in {_filePath}");
            }
        }

        /// <summary>
        /// Loads packet index array.
        /// </summary>
        private void LoadPacketIndices()
        {
            _packetIndices = new PacketIndex[_header.PacketCount];
            
            for (int i = 0; i < _header.PacketCount; i++)
            {
                _packetIndices[i] = new PacketIndex
                {
                    Timestamp = _reader.ReadSingle(),
                    TickStamp = _reader.ReadUInt32(),
                    DataOffset = _reader.ReadUInt32(),
                    DataLength = _reader.ReadUInt16(),
                    ConnectionId = _reader.ReadUInt16()
                };
            }
        }

        /// <summary>
        /// Loads and decompresses packet data.
        /// </summary>
        private void LoadPacketData()
        {
            // Read compressed data
            byte[] compressedData = _reader.ReadBytes((int)_header.CompressedDataSize);
            
            // Decompress if needed
            if (_header.CompressedDataSize != _header.UncompressedDataSize)
            {
                _packetData = DecompressData(compressedData, (int)_header.UncompressedDataSize);
            }
            else
            {
                _packetData = compressedData;
            }
            
            if (_packetData.Length != _header.UncompressedDataSize)
            {
                throw new InvalidDataException($"Decompressed data size mismatch in {_filePath}");
            }
        }

        /// <summary>
        /// Decompresses packet data using GZip.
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
                    {
                        throw new InvalidDataException("Unexpected end of compressed stream");
                    }
                    offset += read;
                    remaining -= read;
                }
                
                return result;
            }
        }

        /// <summary>
        /// Disposes resources.
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _reader?.Dispose();
                    _fileStream?.Dispose();
                }
                
                _reader = null;
                _fileStream = null;
                _packetData = null;
                _packetIndices = null;
                _disposed = true;
            }
        }
        #endregion
    }
}