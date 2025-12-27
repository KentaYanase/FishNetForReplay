# FishNet Packet Replay System

FishNetのネットワークパケットをキャプチャ・保存・再生するシステムです。

## 概要

このシステムは、FishNetベースのマルチプレイヤーゲームにおいて、ネットワーク通信をバイナリ形式で記録し、後からリプレイ機能として再生することができます。

## 主要コンポーネント

### 1. PacketCaptureManager
- **機能**: ネットワークパケットのリアルタイムキャプチャ
- **フック方式**: TransportManager レベルでの生パケット捕捉
- **メモリ管理**: 効率的なバッファリングとメモリ制限

### 2. PacketStorageManager
- **機能**: キャプチャしたパケットのファイル保存・読み込み
- **ファイル形式**: カスタムバイナリ形式 (.fnreplay)
- **圧縮**: GZip圧縮によるファイルサイズ削減

### 3. ReplayReader
- **機能**: 保存されたリプレイファイルの効率的な読み込み
- **特徴**: ランダムアクセス、時間ベース検索、メモリ効率化

### 4. ReplayManager
- **機能**: リプレイの再生制御
- **特徴**: 再生/停止/一時停止、シーク、速度変更、ループ再生

### 5. PacketInjector
- **機能**: FishNetのパケット処理パイプラインへの直接注入
- **特徴**: パケットタイプ別ルーティング、エラーハンドリング

### 6. ReplayUI
- **機能**: 統合UI制御
- **特徴**: キャプチャ制御、ファイル管理、再生制御

## ファイル形式

### .fnreplay ファイル構造
```
[ヘッダー: 64 bytes] [パケットインデックス] [圧縮パケットデータ]
```

#### ヘッダー構造
- Magic Number: "FNRP" (4 bytes)
- Version: 1 (4 bytes)
- SessionId: GUID (16 bytes)
- StartTime: DateTime ticks (8 bytes)
- PacketCount: パケット数 (4 bytes)
- その他メタデータ

#### パケットインデックス (パケット数 × 16 bytes)
- Timestamp: 記録開始からの時間 (4 bytes)
- TickStamp: FishNet tick (4 bytes)
- DataOffset: データ位置 (4 bytes)
- DataLength: データ長 (2 bytes)
- ConnectionId: 接続ID (2 bytes)

## 使用方法

### 1. セットアップ
```csharp
// シーンに以下のコンポーネントを追加
GameObject replaySystem = new GameObject("ReplaySystem");
replaySystem.AddComponent<PacketCaptureManager>();
replaySystem.AddComponent<PacketStorageManager>();
replaySystem.AddComponent<ReplayManager>();
replaySystem.AddComponent<ReplayState.ReplayStateManager>(); // グローバル状態管理
```

### 1.1. リプレイモード検出のセットアップ
```csharp
// NetworkBehaviourでリプレイモードを検出
public class MyGameObject : NetworkBehaviour
{
    private void Update()
    {
        // リプレイモードかどうかをチェック
        if (this.IsReplayActive())
        {
            // リプレイ中は入力を無効化
            return;
        }
        
        ProcessUserInput();
    }
    
    [ServerRpc]
    private void DoSomething()
    {
        // ネットワーク操作をブロックすべきかチェック
        if (this.ShouldBlockNetworkOperations())
        {
            Debug.LogWarning("Network operation blocked during replay");
            return;
        }
        
        // 通常の処理
        PerformNetworkOperation();
    }
}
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

// 再生開始
replayManager.StartReplay();

// 再生制御
replayManager.PauseReplay();
replayManager.SetPlaybackSpeed(ReplayManager.PlaybackSpeed.Double);
replayManager.SeekTo(30.0f); // 30秒位置にシーク
replayManager.StopReplay();
```

### 5. リプレイモード検出
```csharp
// 静的プロパティでグローバルチェック
if (ReplayState.IsInReplayMode)
{
    Debug.Log("Currently in replay mode");
}

if (ReplayState.IsReplayActive)
{
    Debug.Log("Replay is actively playing");
}

// NetworkBehaviourの拡張メソッド
public class PlayerController : NetworkBehaviour
{
    private void Update()
    {
        // リプレイ中は入力処理をスキップ
        this.ExecuteIfNotReplay(() =>
        {
            ProcessPlayerInput();
        });
        
        // モードに応じて異なる処理
        this.ExecuteByMode(
            replayAction: () => ShowReplayEffects(),
            normalAction: () => ShowNormalEffects()
        );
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

// グローバルイベント購読
ReplayState.OnGlobalReplayModeEntered += (sessionId) =>
{
    Debug.Log($"Entered replay mode: {sessionId}");
    // リプレイモード開始時の処理
};

ReplayState.OnGlobalReplayModeExited += () =>
{
    Debug.Log("Exited replay mode");
    // リプレイモード終了時の処理
};
```

## 技術仕様

### パフォーマンス
- **メモリ使用量**: デフォルト最大100MB
- **パケット制限**: デフォルト最大100,000パケット
- **圧縮率**: 通常50-70%のサイズ削減
- **フレーム制限**: 1フレーム最大100パケット処理

### 対応パケットタイプ
- ObjectSpawn / ObjectDespawn
- SyncType (SyncVar, SyncList, etc.)
- ServerRpc / ClientRpc / ObserversRpc / TargetRpc
- OwnershipChange
- Broadcast

### 制限事項
- **クライアント視点のみ**: 現在はクライアント側でのパケット受信のみ対応
- **FishNet依存**: FishNetの内部APIに依存するため、バージョン変更時に調整が必要
- **リアルタイム制限**: 非常に高頻度の通信では一部パケットがスキップされる可能性

## インテグレーション

### 既存プロジェクトへの追加
1. PacketReplayフォルダをプロジェクトにコピー
2. シーンにReplaySystemオブジェクトを追加
3. 必要に応じてUIを作成・接続

### カスタマイズ
- `PacketCaptureManager`: メモリ制限、パケット制限の調整
- `PacketStorageManager`: 圧縮レベル、ファイル形式の変更
- `ReplayManager`: 再生速度、ループ設定の調整
- `PacketInjector`: 対応パケットタイプの追加・修正

## トラブルシューティング

### よくある問題
1. **パケットが記録されない**
   - NetworkManagerが正しく設定されているか確認
   - TransportManagerのイベントが正しく接続されているか確認

2. **リプレイが正しく再生されない**
   - ファイルが破損していないか確認
   - FishNetのバージョンが記録時と一致するか確認

3. **メモリ使用量が多い**
   - キャプチャ制限を調整
   - 圧縮設定を確認

### ログ出力
各コンポーネントはDebug.Logを使用してログを出力します。
問題が発生した場合は、Consoleウィンドウでエラーメッセージを確認してください。

## 今後の拡張

### 予定機能
- サーバー側パケットキャプチャ対応
- より効率的な圧縮アルゴリズム
- メタデータの拡張（プレイヤー名、ゲームモードなど）
- エクスポート機能（JSON、CSVなど）
- リプレイ編集機能

### 改善予定
- PacketInjectorの内部API依存の削減
- より安定したパケット処理
- UIの改善とカスタマイズ性向上

## ライセンス

このシステムはFishNetライブラリと同じライセンス条件で提供されます。