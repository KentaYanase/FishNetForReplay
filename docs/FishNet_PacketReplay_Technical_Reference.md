# FishNet パケットリプレイシステム 技術リファレンス

## 概要

このドキュメントは、FishNetパケットリプレイシステムの実装者および高度なユーザー向けの技術詳細を提供します。

## アーキテクチャ詳細

### コンポーネント関係図

```
NetworkManager
    ├── TransportManager (パケット受信イベント)
    │   └── PacketCaptureManager (パケット捕捉)
    │       └── PacketStorageManager (ファイル保存)
    └── ClientManager / ServerManager
        └── PacketInjector (パケット注入)
            └── ReplayManager (再生制御)
                ├── ReplayReader (ファイル読み込み)
                ├── ReplayState (グローバル状態)
                └── ReplayUI (ユーザーインターフェース)
```

### データフロー

#### キャプチャフェーズ
1. **TransportManager.OnClientReceivedData** → PacketCaptureManager
2. **パケットフィルタリング** → 対象パケットの選択
3. **メモリバッファリング** → ヘッダー情報とデータの分離保存
4. **制限チェック** → メモリ・パケット数制限の監視
5. **PacketStorageManager** → バイナリファイル保存

#### リプレイフェーズ
1. **ReplayReader** → ファイル読み込みとインデックス構築
2. **ReplayManager** → タイミング制御
3. **PacketInjector** → FishNet内部API呼び出し
4. **ClientManager/ServerManager** → 通常のパケット処理フロー

## ファイル別詳細実装

### PacketCaptureManager.cs

**責務**: ネットワークパケットのリアルタイムキャプチャ

**キー実装ポイント**:
```csharp
// TransportManagerイベントフック
private void HookTransportEvents()
{
    _networkManager.TransportManager.OnClientReceivedData += OnClientDataReceived;
    
    // ホストモード対応
    if (_networkManager.IsServerStarted)
    {
        _networkManager.TransportManager.OnServerReceivedData += OnServerDataReceived;
    }
}

// パケットフィルタリング
private bool ShouldCapturePacket(ArraySegment<byte> data)
{
    if (data.Count < 5) return false; // 最小パケットサイズチェック
    
    // PacketIDの読み取りと判定
    using (var reader = new Reader(data, _networkManager))
    {
        PacketId packetId = reader.ReadPacketId();
        return _targetPacketTypes.Contains(packetId);
    }
}
```

**パフォーマンス最適化**:
- ゼロアロケーションArraySegmentの使用
- バイナリデータの直接コピー
- メモリプールの活用

### PacketStorageManager.cs

**責務**: バイナリファイル形式での効率的な保存・読み込み

**ファイル形式詳細**:
```csharp
// ヘッダー構造（64バイト固定）
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ReplayFileHeader
{
    public uint MagicNumber;      // 4バイト: "FNRP"
    public uint Version;          // 4バイト: ファイルフォーマットバージョン
    public Guid SessionId;        // 16バイト: セッション識別子
    public long StartTimeTicks;   // 8バイト: 記録開始時刻
    public uint PacketCount;      // 4バイト: 総パケット数
    public uint MetadataLength;   // 4バイト: メタデータ長
    public uint CompressedSize;   // 4バイト: 圧縮後データサイズ
    public uint UncompressedSize; // 4バイト: 圧縮前データサイズ
    // Reserved: 16バイト（将来拡張用）
}

// パケットインデックス構造（16バイト）
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct PacketIndex
{
    public float Timestamp;       // 4バイト: 記録開始からの経過時間
    public uint TickStamp;        // 4バイト: FishNet Tick
    public uint DataOffset;       // 4バイト: データ部分のオフセット
    public ushort DataLength;     // 2バイト: データ長
    public ushort ConnectionId;   // 2バイト: 接続ID
}
```

**圧縮戦略**:
- GZipCompression（.NETネイティブ）使用
- インデックス部分は非圧縮（ランダムアクセスのため）
- データ部分のみ圧縮（通常50-70%削減）

### PacketInjector.cs

**責務**: FishNet内部APIとの統合によるパケット注入

**FishNet内部API統合**:
```csharp
// ObjectSpawn処理
private bool HandleObjectSpawn(Reader reader, ClientManager clientManager, Channel channel)
{
    // FishNet内部メソッドを直接呼び出し
    clientManager.Objects.ReadSpawn(reader);
    return true;
}

// ホストモードでのServerRpc処理
private bool HandleServerRpc(Reader reader, ClientManager clientManager, Channel channel)
{
    if (_networkManager.IsServerStarted)
    {
        var serverManager = _networkManager.ServerManager;
        var conn = clientManager.Connection;
        
        // サーバー側パイプラインに注入
        serverManager.Objects.ParseServerRpc(reader, conn, channel);
        return true;
    }
    
    // 非ホストモードではスキップ
    reader.Clear();
    return true;
}
```

**エラーハンドリング**:
- パケット単位での例外キャッチ
- 統計情報収集（成功/失敗カウント）
- 詳細エラーログ

### ReplayManager.cs

**責務**: 時間制御とリプレイ状態管理

**タイミング制御アルゴリズム**:
```csharp
private void UpdateReplay()
{
    if (_playbackState != PlaybackState.Playing) return;
    
    float currentTime = Time.unscaledTime - _playbackStartTime;
    float targetTime = currentTime * _playbackSpeed;
    
    // フレームレート制限
    int packetsProcessedThisFrame = 0;
    const int MAX_PACKETS_PER_FRAME = 100;
    
    while (_currentPacketIndex < _replayReader.PacketCount && 
           packetsProcessedThisFrame < MAX_PACKETS_PER_FRAME)
    {
        var packet = _replayReader.GetPacketAt(_currentPacketIndex);
        
        if (packet.Timestamp > targetTime) break;
        
        // パケット注入
        var packetData = _replayReader.GetPacketData(_currentPacketIndex);
        _packetInjector.InjectPacket(packetData, packet.ConnectionId);
        
        _currentPacketIndex++;
        packetsProcessedThisFrame++;
    }
}
```

**シーク機能実装**:
```csharp
public void SeekTo(float targetTime)
{
    // バイナリサーチによる効率的な位置特定
    int left = 0, right = _replayReader.PacketCount - 1;
    
    while (left <= right)
    {
        int mid = (left + right) / 2;
        var packet = _replayReader.GetPacketAt(mid);
        
        if (packet.Timestamp < targetTime)
            left = mid + 1;
        else
            right = mid - 1;
    }
    
    _currentPacketIndex = left;
    ResetGameStateToIndex(_currentPacketIndex);
}
```

### ReplayState.cs

**責務**: グローバル状態管理と拡張API提供

**静的アクセス実装**:
```csharp
public static class ReplayState
{
    private static ReplayStateManager _instance;
    
    // 静的プロパティ
    public static bool IsInReplayMode => _instance?.IsInReplayMode ?? false;
    public static bool IsReplayActive => _instance?.IsReplayActive ?? false;
    
    // イベント転送
    public static event Action<Guid> OnGlobalReplayModeEntered
    {
        add => _instance.OnReplayModeEntered += value;
        remove => _instance.OnReplayModeEntered -= value;
    }
}
```

### ReplayExtensions.cs

**責務**: NetworkBehaviour拡張メソッド

**条件付き実行実装**:
```csharp
public static void ExecuteIfNotReplay(this NetworkBehaviour behaviour, Action action)
{
    if (!ReplayState.IsInReplayMode)
    {
        action?.Invoke();
    }
}

public static void ExecuteByMode(this NetworkBehaviour behaviour, 
                                Action replayAction, Action normalAction)
{
    if (ReplayState.IsInReplayMode)
        replayAction?.Invoke();
    else
        normalAction?.Invoke();
}
```

### ReplayReader.cs

**責務**: 効率的なファイル読み込みとランダムアクセス

**メモリ効率最適化**:
```csharp
public class ReplayReader : IDisposable
{
    private FileStream _fileStream;
    private MemoryMappedFile _memoryMappedFile;
    private MemoryMappedViewAccessor _accessor;
    
    // 大きなファイルでもメモリ効率的にアクセス
    public ArraySegment<byte> GetPacketData(int index)
    {
        var packetIndex = _packetIndices[index];
        byte[] buffer = new byte[packetIndex.DataLength];
        
        _accessor.ReadArray(
            _dataStartOffset + packetIndex.DataOffset,
            buffer, 0, packetIndex.DataLength);
            
        return new ArraySegment<byte>(buffer);
    }
}
```

## 拡張ポイント

### カスタムパケットハンドラー追加

```csharp
// PacketInjectorの拡張
public partial class PacketInjector
{
    // 新しいパケットタイプのハンドラー追加
    private bool HandleCustomPacket(Reader reader, ClientManager clientManager, Channel channel)
    {
        // カスタム処理実装
        return true;
    }
    
    // RoutePacketメソッドにcase追加
    case PacketId.Custom:
        return HandleCustomPacket(reader, clientManager, channel);
}
```

### カスタム圧縮アルゴリズム

```csharp
public interface IPacketCompressor
{
    byte[] Compress(byte[] data);
    byte[] Decompress(byte[] compressedData);
}

// LZ4Compressor実装例
public class LZ4Compressor : IPacketCompressor
{
    public byte[] Compress(byte[] data)
    {
        return LZ4.LZ4Codec.Encode(data, 0, data.Length);
    }
    
    public byte[] Decompress(byte[] compressedData)
    {
        return LZ4.LZ4Codec.Decode(compressedData, 0, compressedData.Length, 
                                  GetOriginalSize(compressedData));
    }
}
```

### メタデータ拡張

```csharp
[Serializable]
public class ReplayMetadata
{
    public string GameMode;
    public string[] PlayerNames;
    public string MapName;
    public Dictionary<string, object> CustomData;
    
    // JSON形式でヘッダー後に保存
    public byte[] Serialize()
    {
        return Encoding.UTF8.GetBytes(JsonUtility.ToJson(this));
    }
}
```

## デバッグ・プロファイリング

### パフォーマンス計測

```csharp
// UnityProfiler統合
using Unity.Profiling;

public class PacketCaptureManager
{
    private static readonly ProfilerMarker s_CapturePacketMarker = 
        new ProfilerMarker("PacketCapture.CapturePacket");
    
    private void CapturePacket(ArraySegment<byte> data, int connectionId)
    {
        using (s_CapturePacketMarker.Auto())
        {
            // パケットキャプチャ処理
        }
    }
}
```

### メモリ使用量監視

```csharp
public class MemoryMonitor
{
    public static void LogMemoryUsage(string context)
    {
        long totalMemory = GC.GetTotalMemory(false);
        long managedMemory = Profiler.GetTotalAllocatedMemory();
        
        Debug.Log($"[{context}] Total: {totalMemory / 1024 / 1024}MB, " +
                 $"Managed: {managedMemory / 1024 / 1024}MB");
    }
}
```

### 詳細ログ

```csharp
public static class ReplayLogger
{
    private static bool _debugEnabled = false;
    
    [Conditional("DEVELOPMENT_BUILD")]
    public static void LogDebug(string message)
    {
        if (_debugEnabled)
            Debug.Log($"[Replay] {message}");
    }
    
    public static void LogPacketFlow(PacketId packetId, int size, string direction)
    {
        LogDebug($"Packet {direction}: {packetId} ({size} bytes)");
    }
}
```

## 既知の問題と対策

### 1. 大容量ファイルのメモリ問題

**問題**: 長時間キャプチャで巨大なファイルが生成される

**対策**:
```csharp
// ストリーミング読み込み実装
public class StreamingReplayReader
{
    private const int BUFFER_SIZE = 1024 * 1024; // 1MB バッファ
    
    public IEnumerable<PacketData> StreamPackets()
    {
        using (var stream = File.OpenRead(_filePath))
        {
            byte[] buffer = new byte[BUFFER_SIZE];
            // バッファリングしながら順次読み込み
        }
    }
}
```

### 2. パケット順序の問題

**問題**: UDPパケットの順序が保証されない

**対策**:
```csharp
// TickStamp基準のソート
private void SortPacketsByTick()
{
    Array.Sort(_packetIndices, (a, b) => a.TickStamp.CompareTo(b.TickStamp));
}
```

### 3. FishNetバージョン互換性

**問題**: FishNet内部APIの変更による非互換性

**対策**:
```csharp
// バージョン検出とアダプター
public static class FishNetVersionAdapter
{
    public static bool IsCompatible(Version version)
    {
        return version.Major == 4 && version.Minor >= 6;
    }
    
    public static IPacketProcessor CreateProcessor(Version version)
    {
        if (version.Major == 4 && version.Minor == 6)
            return new FishNet46PacketProcessor();
            
        throw new NotSupportedException($"FishNet {version} is not supported");
    }
}
```

## まとめ

このリプレイシステムは、FishNetの内部アーキテクチャを活用することで、高いパフォーマンスと完全性を実現しています。拡張ポイントを適切に使用することで、プロジェクト固有の要件にも対応可能です。

**重要な実装原則**:
1. **ゼロアロケーション**: パフォーマンス重視の実装
2. **FishNet統合**: 内部APIの適切な使用
3. **拡張性**: プラグイン形式での機能追加
4. **エラー耐性**: 堅牢なエラーハンドリング

---

**対象読者**: 実装者、アーキテクト、高度なユーザー  
**最終更新**: 2025年12月27日  
**技術レベル**: 上級