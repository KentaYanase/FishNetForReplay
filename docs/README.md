# FishNet ドキュメント

## 概要

このディレクトリには、FishNetネットワークライブラリとその拡張機能に関するドキュメントが含まれています。

## ドキュメント一覧

### 基本ドキュメント

| ドキュメント | 説明 | 対象読者 |
|------------|------|---------|
| [FishNet アーキテクチャ概要](FishNet_Architecture_Overview.md) | FishNetの全体的なアーキテクチャと設計原則 | 開発者全般 |
| [FishNet 主要コンポーネント](FishNet_Key_Components.md) | FishNetの主要クラスと機能の詳細 | 開発者全般 |

### パケットリプレイシステム

| ドキュメント | 説明 | 対象読者 | 難易度 |
|------------|------|---------|--------|
| [クイックスタートガイド](FishNet_PacketReplay_QuickStart.md) | 最短時間でリプレイシステムを導入する方法 | 初級〜中級者 | ⭐⭐ |
| [システム説明書](FishNet_PacketReplay_System.md) | リプレイシステムの完全な機能説明と使用方法 | 全レベル | ⭐⭐⭐ |
| [技術リファレンス](FishNet_PacketReplay_Technical_Reference.md) | 実装詳細と拡張方法の技術解説 | 上級者・実装者 | ⭐⭐⭐⭐⭐ |

## 推奨学習順序

### 1. FishNet 初心者

1. [FishNet アーキテクチャ概要](FishNet_Architecture_Overview.md) - FishNet全体の理解
2. [FishNet 主要コンポーネント](FishNet_Key_Components.md) - 主要機能の学習
3. [リプレイシステム クイックスタート](FishNet_PacketReplay_QuickStart.md) - 実践的な導入

### 2. FishNet 経験者

1. [リプレイシステム説明書](FishNet_PacketReplay_System.md) - 全機能の理解
2. [技術リファレンス](FishNet_PacketReplay_Technical_Reference.md) - 詳細実装の学習

### 3. システム拡張・カスタマイズ

1. [技術リファレンス](FishNet_PacketReplay_Technical_Reference.md) - 拡張ポイントの理解
2. ソースコード解析 - `Assets/FishNet/Runtime/PacketReplay/` ディレクトリ

## パケットリプレイシステムについて

### 機能概要

FishNetパケットリプレイシステムは、マルチプレイヤーゲームのネットワーク通信を完全に記録・再生する機能を提供します。

**主な特徴**:
- 🎯 **完全性**: すべてのネットワークイベントを正確に記録・再生
- ⚡ **高性能**: 最適化されたバイナリ形式と効率的な処理
- 🔧 **統合性**: FishNet内部APIとの完全統合
- 🎮 **使いやすさ**: シンプルなAPIと豊富な拡張機能

### 主要コンポーネント

- **PacketCaptureManager**: ネットワークパケットのリアルタイムキャプチャ
- **PacketStorageManager**: 効率的なファイル保存・読み込み
- **ReplayManager**: 再生制御（再生/停止/シーク/速度変更）
- **PacketInjector**: FishNet内部への直接パケット注入
- **ReplayState**: グローバル状態管理とリプレイモード検出
- **ReplayUI**: 統合ユーザーインターフェース

### 対応パケットタイプ

- ✅ ObjectSpawn / ObjectDespawn
- ✅ SyncType (SyncVar, SyncList等)
- ✅ RPC (ServerRpc, ClientRpc, ObserversRpc, TargetRpc)
- ✅ OwnershipChange
- ✅ StateUpdate (予測ネットワーク)
- ✅ Broadcast
- ✅ BulkSpawnOrDespawn (パフォーマンス最適化)

### システム要件

- **Unity**: 2021.3 LTS以上
- **FishNet**: 4.6.x以上
- **メモリ**: デフォルト100MB（設定可能）
- **ストレージ**: 圧縮後50-70%のファイルサイズ

## サポートと貢献

### 問題報告

システムに関する問題や質問は、以下の手順で報告してください：

1. [既知の問題](FishNet_PacketReplay_Technical_Reference.md#既知の問題と対策)を確認
2. [トラブルシューティング](FishNet_PacketReplay_QuickStart.md#トラブルシューティング)を試行
3. 問題が解決しない場合は、詳細な再現手順とログを添えて報告

### 機能拡張

システムの拡張や改善に興味がある場合は、[技術リファレンス](FishNet_PacketReplay_Technical_Reference.md#拡張ポイント)の拡張ポイントを参照してください。

## ライセンス

このドキュメントとパケットリプレイシステムは、FishNetライブラリと同じライセンス条件で提供されます。

---

**最終更新**: 2025年12月27日  
**バージョン**: 1.0.0  
**メンテナー**: Claude Code