# FishNet パケットリプレイシステム ドキュメント

## 概要

FishNetパケットリプレイシステムは、FishNetベースのマルチプレイヤーゲームにおいて、ネットワーク通信をバイナリ形式で記録し、後からリプレイ機能として再生することができる完全統合型システムです。

## システム設計

### アーキテクチャ概要

```
[Server] → [NetworkPacket] → [Client] → [PacketCapture] → [Storage] → [ReplaySystem]
```

システムは以下の6つの主要コンポーネントから構成されています：

1. **PacketCaptureManager** - ネットワークパケットのリアルタイムキャプチャ
2. **PacketStorageManager** - パケットのファイル保存・読み込み管理
3. **ReplayManager** - リプレイの実行制御
4. **PacketInjector** - FishNetパケット処理パイプラインへの直接注入
5. **ReplayUI** - ユーザーインターフェース
6. **ReplayState** - グローバル状態管理

## 主要コンポーネント詳細

### 1. PacketCaptureManager

**役割**: ネットワークパケットのリアルタイムキャプチャ

**主要機能**:
- TransportManagerレベルでの生パケット捕捉
- 効率的なメモリバッファリング
- パケット制限・メモリ制限による自動管理
- ホストモードとクライアントモード両対応

**設定可能パラメータ**:
```csharp
[SerializeField] private int _maxPackets = 100000;        // 最大パケット数
[SerializeField] private long _maxMemoryUsage = 100MB;    // 最大メモリ使用量
```

### 2. PacketStorageManager

**役割**: キャプチャしたパケットのファイル保存・読み込み

**主要機能**:
- カスタムバイナリ形式（.fnreplay）
- GZip圧縮によるファイルサイズ削減
- ランダムアクセス対応インデックス構造
- メタデータ管理

**ファイル構造**:
```
.fnreplay ファイル構造:
[ヘッダー: 64 bytes] [パケットインデックス] [圧縮パケットデータ]

ヘッダー:
- Magic Number: "FNRP" (4 bytes)
- Version: 1 (4 bytes) 
- SessionId: GUID (16 bytes)
- StartTime: DateTime ticks (8 bytes)
- PacketCount: パケット数 (4 bytes)
- その他メタデータ (28 bytes)
```

### 3. ReplayManager

**役割**: リプレイの再生制御

**主要機能**:
- 再生/停止/一時停止制御
- シーク機能（任意の時間位置へジャンプ）
- 再生速度変更（0.5x, 1x, 2x, 4x）
- ループ再生
- 進捗管理

**再生制御API**:
```csharp
bool LoadReplay(string filePath);           // リプレイファイル読み込み
void StartReplay();                         // 再生開始
void PauseReplay();                         // 一時停止
void StopReplay();                          // 停止
void SeekTo(float timeSeconds);             // 指定時間へシーク
void SetPlaybackSpeed(PlaybackSpeed speed); // 再生速度変更
```

### 4. PacketInjector

**役割**: FishNetのパケット処理パイプラインへの直接注入

**主要機能**:
- FishNet内部API統合
- パケットタイプ別ルーティング
- ホストモード対応（ServerRpc処理）
- エラーハンドリング

**対応パケットタイプ**:
- ObjectSpawn / ObjectDespawn
- SyncType (SyncVar, SyncList等)
- ServerRpc / ClientRpc / ObserversRpc / TargetRpc
- OwnershipChange
- StateUpdate
- Broadcast
- BulkSpawnOrDespawn (パフォーマンス最適化用)

### 5. ReplayUI

**役割**: 統合ユーザーインターフェース

**主要機能**:
- キャプチャ制御UI
- ファイル管理UI
- 再生制御UI
- 進捗表示
- 設定管理

### 6. ReplayState

**役割**: グローバル状態管理とリプレイモード検出

**主要機能**:
- 静的プロパティによるグローバルアクセス
- イベントベース状態変更通知
- NetworkBehaviour拡張メソッド
- 条件付き実行サポート

## リプレイモード検出機能

### 基本的な検出方法

```csharp
// 静的プロパティでチェック
if (ReplayState.IsInReplayMode)
{
    // リプレイモード中の処理
}

if (ReplayState.IsReplayActive)
{
    // アクティブに再生中の処理
}
```

### NetworkBehaviour拡張メソッド

```csharp
public class PlayerController : NetworkBehaviour
{
    private void Update()
    {
        // リプレイ中は入力処理をスキップ
        this.ExecuteIfNotReplay(() =>
        {
            ProcessPlayerInput();
        });
    }
    
    [ServerRpc]
    private void PlayerAction()
    {
        if (this.ShouldBlockNetworkOperations())
        {
            return; // リプレイ中はネットワーク操作をブロック
        }
        
        // 通常の処理
    }
}
```

### 条件付き実行

```csharp
// モードに応じて異なる処理を実行
this.ExecuteByMode(
    replayAction: () => ShowReplayEffects(),
    normalAction: () => ShowNormalEffects()
);

// セーフガード使用
using (var guard = ReplayConditional.CreateReplayGuard())
{
    if (guard.IsSafeForOperations)
    {
        // 安全な操作のみ実行
    }
}
```

## セットアップと基本的な使用方法

### 1. システムセットアップ

```csharp
// シーンに以下のコンポーネントを追加
GameObject replaySystem = new GameObject("ReplaySystem");
replaySystem.AddComponent<PacketCaptureManager>();
replaySystem.AddComponent<PacketStorageManager>();
replaySystem.AddComponent<ReplayManager>();
```

### 2. パケットキャプチャ

```csharp
PacketCaptureManager captureManager = FindObjectOfType<PacketCaptureManager>();

// キャプチャ開始
Guid sessionId = captureManager.StartCapture();

// ゲームプレイ...

// キャプチャ停止
int packetCount = captureManager.StopCapture();
```

### 3. リプレイ保存

```csharp
PacketStorageManager storageManager = FindObjectOfType<PacketStorageManager>();

// リプレイファイル保存
string filePath = storageManager.SaveReplay(captureManager);
```

### 4. リプレイ再生

```csharp
ReplayManager replayManager = FindObjectOfType<ReplayManager>();

// リプレイファイル読み込み
bool success = replayManager.LoadReplay(filePath);

if (success)
{
    // 再生開始
    replayManager.StartReplay();
    
    // 再生制御
    replayManager.PauseReplay();
    replayManager.SetPlaybackSpeed(ReplayManager.PlaybackSpeed.Double);
    replayManager.SeekTo(30.0f); // 30秒位置にシーク
    replayManager.StopReplay();
}
```

## 高度な使用例

### ファイル管理

```csharp
// 利用可能なリプレイファイル一覧取得
string[] replayFiles = storageManager.GetAvailableReplays();

foreach (string filePath in replayFiles)
{
    // ファイル情報を取得（ファイル全体を読み込まずに）
    var replayInfo = storageManager.GetReplayInfo(filePath);
    if (replayInfo.HasValue)
    {
        var info = replayInfo.Value;
        Debug.Log($"パケット数: {info.PacketCount}, 記録時刻: {new DateTime(info.StartTimeTicks)}");
    }
}
```

### パフォーマンス監視

```csharp
// キャプチャ中のパフォーマンス監視
if (captureManager.IsCapturing)
{
    int packetCount = captureManager.PacketCount;
    long memoryUsage = captureManager.MemoryUsage;
    float memoryMB = memoryUsage / (1024f * 1024f);
    
    Debug.Log($"キャプチャ状況 - パケット: {packetCount}, メモリ: {memoryMB:F2} MB");
}
```

### イベント処理

```csharp
// リプレイイベント購読
ReplayState.OnGlobalReplayModeEntered += (sessionId) =>
{
    Debug.Log($"リプレイモード開始: {sessionId}");
    // リプレイモード開始時の処理
};

ReplayState.OnGlobalReplayModeExited += () =>
{
    Debug.Log("リプレイモード終了");
    // リプレイモード終了時の処理
};
```

## 技術仕様

### パフォーマンス仕様

| 項目 | デフォルト値 | 説明 |
|------|--------------|------|
| 最大メモリ使用量 | 100MB | パケットデータの最大メモリ使用量 |
| 最大パケット数 | 100,000 | 自動停止前の最大キャプチャパケット数 |
| フレーム制限 | 100パケット/フレーム | 1フレームで処理する最大パケット数 |
| 圧縮率 | 50-70% | 通常のファイルサイズ削減率 |

### 対応ネットワーク構成

- **クライアントモード**: 純粋クライアントでのパケット受信記録
- **ホストモード**: ホスト（クライアント+サーバー）での双方向記録
- **専用サーバー**: 将来対応予定

### ファイル形式仕様

**拡張子**: `.fnreplay`

**圧縮**: GZip圧縮（パケットデータ部分のみ）

**互換性**: FishNetバージョン間での部分的互換性

## トラブルシューティング

### よくある問題

#### 1. パケットが記録されない

**原因**:
- NetworkManagerが正しく設定されていない
- TransportManagerのイベントが接続されていない

**解決策**:
```csharp
// NetworkManagerの存在確認
if (NetworkManager.InstanceCurrent == null)
{
    Debug.LogError("NetworkManagerが見つかりません");
}

// キャプチャマネージャーの初期化確認
if (!captureManager.IsInitialized)
{
    captureManager.Initialize();
}
```

#### 2. リプレイが正しく再生されない

**原因**:
- ファイルが破損している
- FishNetバージョンが記録時と異なる
- 必要なオブジェクトがシーンに存在しない

**解決策**:
```csharp
// ファイル整合性チェック
var replayInfo = storageManager.GetReplayInfo(filePath);
if (!replayInfo.HasValue)
{
    Debug.LogError("リプレイファイルが破損しています");
}

// バージョン確認
Debug.Log($"FishNetバージョン: {FishNet.Runtime.InstanceFinder.NetworkManager.GetVersion()}");
```

#### 3. メモリ使用量が多い

**原因**:
- 長時間のキャプチャ
- 高頻度の通信

**解決策**:
```csharp
// メモリ制限調整
captureManager.MaxMemoryUsage = 50 * 1024 * 1024; // 50MBに制限
captureManager.MaxPackets = 50000; // パケット数制限
```

### デバッグ機能

```csharp
// デバッグログ有効化
captureManager.EnableDebugLogs = true;
replayManager.EnableDebugLogs = true;

// 統計情報表示
Debug.Log($"キャプチャ統計: {captureManager.GetStatistics()}");
Debug.Log($"リプレイ統計: {replayManager.GetStatistics()}");
```

## 制限事項

### 現在の制限

1. **FishNet依存**: FishNet内部APIに依存するため、バージョン変更時に調整が必要
2. **クライアント視点のみ**: 現在はクライアント側パケット受信のみ対応
3. **予測ネットワーク制限**: ReplicateやReconcileパケットは部分対応
4. **リアルタイム制限**: 非常に高頻度の通信では一部パケットがスキップされる可能性

### 将来の拡張予定

1. **サーバー側キャプチャ**: 専用サーバーでのパケット記録
2. **より効率的な圧縮**: カスタム圧縮アルゴリズムの実装
3. **メタデータ拡張**: プレイヤー名、ゲームモードなどの追加情報
4. **エクスポート機能**: JSON、CSV形式での出力
5. **リプレイ編集**: 部分カットや結合機能

## ライセンス

このシステムはFishNetライブラリと同じライセンス条件で提供されます。

---

**最終更新**: 2025年12月27日  
**バージョン**: 1.0.0  
**対応FishNetバージョン**: 4.6.x