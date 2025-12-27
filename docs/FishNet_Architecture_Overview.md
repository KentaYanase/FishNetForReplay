# FishNet ライブラリ アーキテクチャ概要

## 概要

FishNetは Unity用のネットワーキングライブラリで、Client-Server及びPeer-to-Peer通信をサポートしています。このドキュメントは、FishNetライブラリの主要コンポーネントとその機能について説明します。

## ディレクトリ構造

```
Assets/FishNet/Runtime/
├── Authenticating/          # 認証システム
├── Broadcast/              # ブロードキャストメッセージング
├── CodeGenerating/         # コード生成・属性定義
├── Connection/             # ネットワーク接続管理
├── Editor/                 # エディタ拡張機能
├── Generated/              # 自動生成コンポーネント
├── Managing/               # 核となる管理クラス群
├── Object/                 # ネットワークオブジェクト
├── Observing/              # オブザーバーパターン
├── Plugins/                # 外部プラグイン
├── Serializing/            # データシリアライゼーション
├── Transporting/           # トランスポート層
└── Utility/                # ユーティリティ機能
```

## 主要コンポーネント

### 1. Managing (管理層)

核となる管理システム群。

#### NetworkManager.cs
- **役割**: FishNetの中央制御センター
- **機能**: 
  - Client/Server管理の統合
  - タイミング管理
  - オブジェクトプーリング
  - ログ管理
- **重要性**: すべてのネットワーク機能の起点

#### Client/ClientManager.cs
- **役割**: クライアント側の管理
- **機能**:
  - サーバーとの接続管理
  - クライアント認証
  - パケット受信・処理
  - 他クライアント情報管理

#### Server/ServerManager.cs
- **役割**: サーバー側の管理
- **機能**:
  - クライアント接続管理
  - 認証処理
  - ブロードキャスト送信
  - RPC リンク管理

#### Timing/TimeManager.cs
- **役割**: 時刻・ティック同期管理
- **機能**:
  - Tick管理とタイミング調整
  - Physics同期
  - 予測・補間システム

#### Transporting/TransportManager.cs
- **役割**: トランスポート層管理
- **機能**:
  - トランスポートプロトコル抽象化
  - 複数トランスポート対応
  - 接続状態管理

### 2. Object (オブジェクト層)

ネットワークオブジェクトの管理。

#### NetworkObject/NetworkObject.cs
- **役割**: ネットワーク化可能な Unity GameObject
- **機能**:
  - オブジェクト ID 管理
  - 所有権管理
  - スポーン・デスポーン
  - オブザーバー管理

#### NetworkBehaviour/NetworkBehaviour.cs
- **役割**: ネットワーク機能を持つ MonoBehaviour
- **機能**:
  - RPC (Remote Procedure Call)
  - SyncVar (同期変数)
  - 予測システム
  - ライフサイクル管理

#### Synchronizing/
- **SyncVar.cs**: 自動同期変数
- **SyncList.cs**: 同期リスト
- **SyncDictionary.cs**: 同期辞書
- **SyncBase.cs**: 同期システムの基底クラス

#### Prediction/
- **予測システム**: クライアント予測とサーバー調整
- **Rigidbody統合**: 物理演算の同期
- **ロールバック**: 状態復元機能

### 3. Connection (接続層)

ネットワーク接続の抽象化。

#### NetworkConnection.cs
- **役割**: 単一ネットワーク接続の表現
- **機能**:
  - 接続状態管理
  - Ping/Pong測定
  - 予測スポーン
  - オブザーバー管理
  - バッファリング

### 4. Serializing (シリアライゼーション層)

データの送受信変換。

#### Writer.cs / Reader.cs
- **役割**: バイナリデータの読み書き
- **機能**:
  - 型安全なシリアライゼーション
  - 圧縮オプション
  - カスタムシリアライザー対応
  - プール管理による最適化

#### SubStream/
- **役割**: ストリーム分割・結合
- **機能**: 大容量データの分割送信

### 5. Transporting (トランスポート層)

低レベル通信プロトコル。

#### Transport.cs
- **役割**: トランスポートプロトコルの抽象化
- **機能**:
  - UDP/TCP対応
  - 信頼性オプション
  - 帯域制限
  - 接続管理

#### PacketId.cs
```csharp
public enum PacketId : ushort
{
    ObjectSpawn = 3,        // オブジェクトスポーン
    ObjectDespawn = 4,      // オブジェクトデスポーン  
    SyncType = 7,          // 同期データ
    ServerRpc = 8,         // サーバーRPC
    ObserversRpc = 9,      // オブザーバーRPC
    TargetRpc = 10,        // ターゲットRPC
    OwnershipChange = 11,   // 所有権変更
    Broadcast = 12,        // ブロードキャスト
    // ...
}
```

### 6. Observing (観測層)

可視性とスコープ管理。

#### NetworkObserver.cs
- **役割**: オブジェクトの可視性制御
- **機能**:
  - 距離ベース可視性
  - カスタム条件
  - 動的観測者管理

#### Conditions/
- **DistanceCondition**: 距離ベース
- **OwnerOnlyCondition**: オーナー専用
- **SceneCondition**: シーン制限

### 7. Generated (自動生成コンポーネント)

よく使用されるコンポーネント群。

#### Component/NetworkTransform/
- **役割**: Transform の自動同期
- **機能**:
  - 位置・回転・スケール同期
  - 補間・予測
  - 圧縮オプション

#### Component/NetworkAnimator/
- **役割**: Animator の同期
- **機能**: アニメーション状態の同期

#### Component/Prediction/
- **NetworkCollider**: 予測用コライダー
- **RigidbodyPauser**: 物理演算制御

### 8. 補助システム

#### Broadcast/
- **役割**: 型安全なメッセージング
- **機能**: カスタムブロードキャストメッセージ

#### Authenticating/
- **役割**: 接続認証
- **機能**: カスタム認証システム

#### Utility/
- **性能最適化**: オブジェクトプール、バッファ管理
- **Transform補間**: スムージング機能
- **拡張メソッド**: 便利機能

## データフロー

### 1. パケット送信フロー
```
NetworkBehaviour.RPC() 
→ Writer (シリアライゼーション)
→ TransportManager
→ Transport (UDP/TCP)
→ ネットワーク
```

### 2. パケット受信フロー
```
ネットワーク
→ Transport (UDP/TCP)
→ TransportManager  
→ ClientManager/ServerManager
→ Reader (デシリアライゼーション)
→ NetworkBehaviour.OnRPC()
```

### 3. オブジェクト同期フロー
```
NetworkObject.Spawn()
→ ServerObjects.Spawn() 
→ ObserverManager (可視性チェック)
→ パケット生成・送信
→ ClientManager.Objects.Spawn()
→ NetworkObject インスタンス生成
```

## パケットキャプチャのための重要ポイント

### 1. パケット処理の中央集権化
- `ClientManager`/`ServerManager` でパケット処理を統括
- Transport層からの生データを受信

### 2. パケット識別
- `PacketId` によるパケット種別識別
- `Reader`/`Writer` による構造化データ

### 3. フック可能ポイント
```csharp
// Transport層でのフック (推奨)
Transport.OnClientReceivedData += OnPacketReceived;

// Manager層でのフック  
ClientManager.OnPacketReceived += OnPacketProcessed;
```

### 4. パケット構造
```
[PacketId][データ長][ペイロード]
```

## まとめ

FishNetは階層化されたアーキテクチャを採用しており、各層が明確に分離されています：

1. **Application Layer**: NetworkBehaviour, NetworkObject
2. **Session Layer**: NetworkManager, ClientManager, ServerManager  
3. **Presentation Layer**: Serializing (Writer/Reader)
4. **Transport Layer**: Transport, TransportManager
5. **Network Layer**: 実際のUDP/TCP通信

パケットキャプチャシステムは、Transport層またはManager層でパケットを捕捉することで、効率的にネットワーク通信を記録できます。