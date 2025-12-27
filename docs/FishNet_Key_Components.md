# FishNet 主要コンポーネント詳細

## 核となる管理クラス

### NetworkManager
**ファイル**: `Managing/NetworkManager.cs`
**継承**: `MonoBehaviour`

#### 主要責任
- FishNet全体の統合管理
- Client/Server マネージャーの統括
- コンポーネント初期化とライフサイクル管理
- 設定とパーシステンス

#### 重要プロパティ
```csharp
public ClientManager ClientManager { get; private set; }
public ServerManager ServerManager { get; private set; }
public TimeManager TimeManager { get; private set; }
public TransportManager TransportManager { get; private set; }
public ObserverManager ObserverManager { get; private set; }
public SceneManager SceneManager { get; private set; }
```

#### パケットキャプチャでの重要性
- 全システムの起点
- 他マネージャーへのアクセスポイント
- パケット処理の調整役

---

### ClientManager
**ファイル**: `Managing/Client/ClientManager.cs`
**継承**: `MonoBehaviour`

#### 主要責任
- クライアント側ネットワーク処理
- サーバーからのパケット受信・解析
- 認証管理
- オブジェクトスポーン管理

#### 重要メソッド
```csharp
// パケット処理の中核
private void ParsePacket(ArraySegment<byte> segment, Channel channel)

// オブジェクト関連
public void Spawn(GameObject prefab, NetworkConnection owner = null)
public void Despawn(NetworkObject networkObject)

// 接続管理
public void StartConnection(string address, ushort port)
public void StopConnection()
```

#### パケットキャプチャでの重要性
- **最重要**: クライアント側でのパケット受信処理
- パケット解析とルーティング
- オブジェクトスポーン/デスポーンの実行

---

### ServerManager  
**ファイル**: `Managing/Server/ServerManager.cs`
**継承**: `MonoBehaviour`

#### 主要責任
- サーバー側ネットワーク処理
- クライアント接続管理
- 認証とアクセス制御
- ブロードキャスト管理

#### 重要メソッド
```csharp
// クライアント管理
public bool Kick(NetworkConnection conn, KickReason reason)
public void ShareIds(bool shareIds)

// 認証
public void SetAuthenticator(Authenticator authenticator)

// オブジェクト管理 (ServerObjects経由)
public ServerObjects Objects { get; private set; }
```

#### パケットキャプチャでの重要性
- サーバー視点でのパケット送信
- クライアント状態管理
- 権限ベースのパケット制御

---

## ネットワークオブジェクト

### NetworkObject
**ファイル**: `Object/NetworkObject/NetworkObject.cs`
**継承**: `MonoBehaviour`

#### 主要責任
- ネットワーク上でのオブジェクト識別
- 所有権管理
- オブザーバー(可視性)管理
- スポーン/デスポーンライフサイクル

#### 重要プロパティ
```csharp
public int ObjectId { get; private set; }
public NetworkConnection Owner { get; private set; }
public bool IsSpawned { get; private set; }
public bool IsServer { get; private set; }
public bool IsClient { get; private set; }
public bool IsHost { get; private set; }
```

#### パケットキャプチャでの重要性
- オブジェクトスポーン/デスポーンパケットの対象
- ObjectId によるパケット識別
- 所有権変更パケットの生成源

---

### NetworkBehaviour
**ファイル**: `Object/NetworkBehaviour/NetworkBehaviour.cs`  
**継承**: `MonoBehaviour`

#### 主要責任
- RPC (Remote Procedure Call) 実行
- SyncVar (同期変数) 管理
- 予測システム統合
- ネットワークコールバック

#### 重要メソッド
```csharp
// RPC実行
[ServerRpc]
[ClientRpc]
[ObserversRpc]
[TargetRpc]

// SyncVar
[SyncVar]
[SyncObject]

// 予測
[Replicate]
[Reconcile]
```

#### パケットキャプチャでの重要性
- **最重要**: RPCパケットとSyncVarパケットの生成源
- ネットワーク通信の大部分を占める
- パケット内容の理解に必要

---

## 通信・シリアライゼーション

### Writer / Reader
**ファイル**: `Serializing/Writer.cs`, `Serializing/Reader.cs`

#### Writer の責任
- オブジェクトのバイナリシリアライゼーション
- 型安全な書き込み
- 圧縮とパッキング
- バッファ管理

#### Reader の責任  
- バイナリデータのデシリアライゼーション
- 型安全な読み込み
- データ検証
- ストリーム管理

#### 重要メソッド
```csharp
// Writer
public void WritePacketId(PacketId packetId)
public void WriteNetworkObject(NetworkObject value)
public void WriteSyncType<T>(T value, SyncTypeWriteType writeType = SyncTypeWriteType.Partial)

// Reader  
public PacketId ReadPacketId()
public NetworkObject ReadNetworkObject()
public T ReadSyncType<T>()
```

#### パケットキャプチャでの重要性
- パケットのバイナリ構造理解
- パケット解析とデバッグ
- カスタムシリアライゼーション

---

### NetworkConnection
**ファイル**: `Connection/NetworkConnection.cs`

#### 主要責任
- 単一接続の状態管理
- Ping/Pong 測定
- 予測スポーン管理
- パケットバッファリング

#### 重要プロパティ
```csharp
public int ClientId { get; private set; }
public bool IsValid { get; private set; }
public bool IsActive { get; private set; }
public bool IsAuthenticated { get; private set; }
public uint Ping { get; private set; }
```

#### パケットキャプチャでの重要性
- パケットの送信元/送信先識別
- 接続品質データ
- クライアント固有の状態

---

## トランスポート層

### TransportManager
**ファイル**: `Managing/Transporting/TransportManager.cs`
**継承**: `MonoBehaviour`

#### 主要責任
- トランスポートプロトコルの抽象化
- 複数トランスポート管理
- 接続イベントハンドリング
- パケット配信

#### 重要イベント
```csharp
// クライアント側
public event Action<ClientReceivedDataArgs> OnClientReceivedData;
public event Action<ClientConnectionStateArgs> OnClientConnectionState;

// サーバー側  
public event Action<ServerReceivedDataArgs> OnServerReceivedData;
public event Action<RemoteConnectionStateArgs> OnRemoteConnectionState;
```

#### パケットキャプチャでの重要性
- **最重要**: 生パケットデータの受信点
- トランスポート層でのパケット捕捉
- 全てのネットワーク通信の通過点

---

### Transport (基底クラス)
**ファイル**: `Transporting/Transport.cs`
**継承**: `MonoBehaviour`

#### 主要責任
- 実際のネットワーク通信
- プロトコル実装 (UDP/TCP)
- 信頼性保証
- 帯域制限

#### 重要メソッド
```csharp
public abstract void SendToServer(byte channel, ArraySegment<byte> segment)
public abstract void SendToClient(byte channel, ArraySegment<byte> segment, int connectionId)

// イベント (実装で呼び出し)
protected void OnClientReceivedData(ArraySegment<byte> data, byte channel)
protected void OnServerReceivedData(int connectionId, ArraySegment<byte> data, byte channel)
```

#### パケットキャプチャでの重要性
- 最低レベルでのパケット捕捉
- 生バイナリデータアクセス
- プロトコル独立な実装

---

## 同期システム

### SyncVar
**ファイル**: `Object/Synchronizing/SyncVar.cs`

#### 責任
- 変数の自動同期
- 変更通知
- 権限チェック
- ネットワーク最適化

#### パケットキャプチャでの重要性
- SyncType パケットの生成
- 変更差分の追跡
- 同期頻度の制御

---

### SyncList / SyncDictionary
**ファイル**: `Object/Synchronizing/SyncList.cs`, `SyncDictionary.cs`

#### 責任
- コレクションの増分同期
- 操作ベース同期
- 効率的なデルタ更新

#### パケットキャプチャでの重要性
- 大容量データ同期
- 操作ログの記録
- 効率的なリプレイ

---

## 予測システム

### PredictionManager
**ファイル**: `Managing/Predicting/PredictionManager.cs`

#### 主要責任
- クライアント予測管理
- サーバー調整(Reconciliation)
- ロールバック処理
- 予測品質監視

#### パケットキャプチャでの重要性
- Replicate/Reconcile パケット
- 予測精度データ
- ロールバック情報

---

## パケット処理フロー

### 1. 受信パケット処理 (クライアント)
```
Transport.OnClientReceivedData
↓
TransportManager.OnClientReceivedData  
↓
ClientManager.ParsePacket
↓ 
PacketIdによる分岐
├─ ObjectSpawn → ClientObjects.ReadSpawn
├─ SyncType → NetworkBehaviour.OnSyncType  
├─ ServerRpc → NetworkBehaviour.OnServerRpc
└─ その他パケット処理
```

### 2. 送信パケット処理 (クライアント)
```
NetworkBehaviour.[RPC呼び出し]
↓
Writer.WriteRpc  
↓
ClientManager.SendToServer
↓
TransportManager.SendToServer
↓
Transport.SendToServer
```

## パケットキャプチャのフックポイント

### 推奨レベル: TransportManager
```csharp
// 最も汎用的で安定
TransportManager.OnClientReceivedData += CapturePacket;
TransportManager.OnServerReceivedData += CapturePacket;
```

### 代替案: Transport
```csharp  
// より低レベル、プロトコル依存リスク
Transport.OnClientReceivedData += CaptureRawPacket;
```

### 高レベル: ClientManager/ServerManager
```csharp
// より構造化されたデータ、内部API依存リスク
ClientManager.ParsePacket をオーバーライド
```