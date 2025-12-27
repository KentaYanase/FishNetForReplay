using System;
using System.Runtime.InteropServices;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// Defines the binary file structure for FishNet replay files (.fnreplay).
    /// </summary>
    public static class ReplayFileStructure
    {
        public const uint MAGIC_NUMBER = 0x504E5246; // "FNRP"
        public const uint CURRENT_VERSION = 1;
        public const int HEADER_SIZE = 64;
        public const int PACKET_INDEX_SIZE = 16;
    }

    /// <summary>
    /// File header structure for replay files.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    [Serializable]
    public struct ReplayFileHeader
    {
        public uint MagicNumber;        // 4 bytes: "FNRP" 
        public uint Version;            // 4 bytes: File format version
        public Guid SessionId;          // 16 bytes: Session identifier
        public long StartTimeTicks;     // 8 bytes: Start time in ticks
        public uint PacketCount;        // 4 bytes: Number of packets
        public uint MetadataLength;     // 4 bytes: Length of metadata section
        public uint CompressedDataSize; // 4 bytes: Size of compressed packet data
        public uint UncompressedDataSize; // 4 bytes: Size of uncompressed packet data
        public uint Reserved1;          // 4 bytes: Reserved for future use
        public uint Reserved2;          // 4 bytes: Reserved for future use
        public uint Reserved3;          // 4 bytes: Reserved for future use
        public uint Reserved4;          // 4 bytes: Reserved for future use

        public static ReplayFileHeader Create(Guid sessionId, uint packetCount, uint compressedSize, uint uncompressedSize)
        {
            return new ReplayFileHeader
            {
                MagicNumber = ReplayFileStructure.MAGIC_NUMBER,
                Version = ReplayFileStructure.CURRENT_VERSION,
                SessionId = sessionId,
                StartTimeTicks = DateTime.Now.Ticks,
                PacketCount = packetCount,
                MetadataLength = 0, // Future use
                CompressedDataSize = compressedSize,
                UncompressedDataSize = uncompressedSize,
                Reserved1 = 0,
                Reserved2 = 0,
                Reserved3 = 0,
                Reserved4 = 0
            };
        }

        public bool IsValid()
        {
            return MagicNumber == ReplayFileStructure.MAGIC_NUMBER && 
                   Version <= ReplayFileStructure.CURRENT_VERSION;
        }
    }

    /// <summary>
    /// Packet index entry structure.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    [Serializable]
    public struct PacketIndex
    {
        public float Timestamp;         // 4 bytes: Time since capture start
        public uint TickStamp;          // 4 bytes: FishNet tick
        public uint DataOffset;         // 4 bytes: Offset in packet data section
        public ushort DataLength;       // 2 bytes: Length of packet data
        public ushort ConnectionId;     // 2 bytes: Connection ID

        public static PacketIndex Create(float timestamp, uint tickStamp, uint dataOffset, 
                                       ushort dataLength, ushort connectionId)
        {
            return new PacketIndex
            {
                Timestamp = timestamp,
                TickStamp = tickStamp,
                DataOffset = dataOffset,
                DataLength = dataLength,
                ConnectionId = connectionId
            };
        }
    }

    /// <summary>
    /// Session metadata (future use).
    /// </summary>
    [Serializable]
    public class ReplayMetadata
    {
        public string GameVersion = "";
        public string SceneName = "";
        public int PlayerCount = 0;
        public string[] PlayerNames = new string[0];
        
        // Future: Add custom metadata fields
        public string CustomData = "";
    }
}