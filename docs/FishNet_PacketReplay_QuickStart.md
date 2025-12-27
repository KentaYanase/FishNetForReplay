# FishNet パケットリプレイシステム クイックスタートガイド

## はじめに

このガイドでは、FishNetパケットリプレイシステムを最短時間で導入し、基本的な機能を使用する方法を説明します。

## 前提条件

- Unity 2021.3 LTS以上
- FishNet 4.6.x以上
- 基本的なFishNetの知識

## 5分で始めるリプレイシステム

### ステップ 1: システムセットアップ

#### 自動セットアップ（推奨）

```csharp
using FishNet.PacketReplay;

public class QuickSetup : MonoBehaviour
{
    void Start()
    {
        // ワンライナーでセットアップ
        ReplaySystemSetup.CreateCompleteSystem(this.gameObject);
    }
}
```

#### 手動セットアップ

```csharp
// 空のGameObjectを作成
GameObject replaySystem = new GameObject("ReplaySystem");

// 必須コンポーネントを追加
var captureManager = replaySystem.AddComponent<PacketCaptureManager>();
var storageManager = replaySystem.AddComponent<PacketStorageManager>();
var replayManager = replaySystem.AddComponent<ReplayManager>();
var replayUI = replaySystem.AddComponent<ReplayUI>();

// 相互参照設定（Inspector経由または以下のコード）
replayManager.CaptureManager = captureManager;
replayManager.StorageManager = storageManager;
```

### ステップ 2: 基本的な録画と再生

#### シンプルな録画

```csharp
public class SimpleRecorder : MonoBehaviour
{
    private PacketCaptureManager _captureManager;
    private PacketStorageManager _storageManager;
    
    void Start()
    {
        _captureManager = FindObjectOfType<PacketCaptureManager>();
        _storageManager = FindObjectOfType<PacketStorageManager>();
    }
    
    void Update()
    {
        // Rキーで録画開始/停止
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (!_captureManager.IsCapturing)
            {
                var sessionId = _captureManager.StartCapture();
                Debug.Log($"録画開始: {sessionId}");
            }
            else
            {
                int packetCount = _captureManager.StopCapture();
                string filePath = _storageManager.SaveReplay(_captureManager);
                Debug.Log($"録画保存: {filePath} ({packetCount} packets)");
            }
        }
    }
}
```

#### シンプルな再生

```csharp
public class SimplePlayer : MonoBehaviour
{
    private ReplayManager _replayManager;
    private PacketStorageManager _storageManager;
    
    void Start()
    {
        _replayManager = FindObjectOfType<ReplayManager>();
        _storageManager = FindObjectOfType<PacketStorageManager>();
    }
    
    void Update()
    {
        // Pキーで最新のリプレイを再生
        if (Input.GetKeyDown(KeyCode.P))
        {
            string[] replays = _storageManager.GetAvailableReplays();
            if (replays.Length > 0)
            {
                if (_replayManager.LoadReplay(replays[0]))
                {
                    _replayManager.StartReplay();
                    Debug.Log("リプレイ再生開始");
                }
            }
        }
    }
}
```

### ステップ 3: NetworkBehaviourでのリプレイ対応

```csharp
using FishNet.Object;
using FishNet.PacketReplay;

public class ReplayAwarePlayer : NetworkBehaviour
{
    private void Update()
    {
        // リプレイ中は入力を無視
        if (!IsOwner) return;
        
        this.ExecuteIfNotReplay(() =>
        {
            // 通常の入力処理
            HandleInput();
        });
    }
    
    [ServerRpc]
    private void DoSomething()
    {
        // リプレイ中はネットワーク操作をブロック
        if (this.ShouldBlockNetworkOperations())
        {
            return;
        }
        
        // 通常のRPC処理
        Debug.Log("アクション実行");
    }
    
    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            DoSomething();
        }
    }
}
```

## よく使用される機能

### 1. リプレイファイル管理

```csharp
public class ReplayFileManager : MonoBehaviour
{
    private PacketStorageManager _storage;
    
    void Start()
    {
        _storage = FindObjectOfType<PacketStorageManager>();
        ListAllReplays();
    }
    
    void ListAllReplays()
    {
        string[] files = _storage.GetAvailableReplays();
        Debug.Log($"利用可能なリプレイ: {files.Length}個");
        
        foreach (string filePath in files)
        {
            var info = _storage.GetReplayInfo(filePath);
            if (info.HasValue)
            {
                var data = info.Value;
                var fileName = System.IO.Path.GetFileName(filePath);
                var recordTime = new System.DateTime(data.StartTimeTicks);
                
                Debug.Log($"- {fileName}: {data.PacketCount}パケット, " +
                         $"記録日時: {recordTime:yyyy/MM/dd HH:mm:ss}");
            }
        }
    }
    
    // 古いリプレイファイルを削除（7日以上前）
    void CleanupOldReplays()
    {
        _storage.DeleteReplaysOlderThan(TimeSpan.FromDays(7));
    }
}
```

### 2. 再生コントロール

```csharp
public class ReplayControls : MonoBehaviour
{
    private ReplayManager _replay;
    
    void Start()
    {
        _replay = FindObjectOfType<ReplayManager>();
    }
    
    void Update()
    {
        if (!_replay.HasReplayLoaded) return;
        
        // スペースキー: 再生/一時停止
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (_replay.CurrentState == ReplayManager.PlaybackState.Playing)
                _replay.PauseReplay();
            else
                _replay.StartReplay();
        }
        
        // 左右矢印: 10秒シーク
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            float newTime = Mathf.Max(0, _replay.CurrentTime - 10f);
            _replay.SeekTo(newTime);
        }
        
        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            float newTime = Mathf.Min(_replay.TotalDuration, _replay.CurrentTime + 10f);
            _replay.SeekTo(newTime);
        }
        
        // 数字キー: 再生速度変更
        if (Input.GetKeyDown(KeyCode.Alpha1))
            _replay.SetPlaybackSpeed(ReplayManager.PlaybackSpeed.Half);
        if (Input.GetKeyDown(KeyCode.Alpha2))
            _replay.SetPlaybackSpeed(ReplayManager.PlaybackSpeed.Normal);
        if (Input.GetKeyDown(KeyCode.Alpha3))
            _replay.SetPlaybackSpeed(ReplayManager.PlaybackSpeed.Double);
    }
}
```

### 3. UI統合

```csharp
using UnityEngine;
using UnityEngine.UI;

public class ReplayUIController : MonoBehaviour
{
    [Header("UI References")]
    public Button recordButton;
    public Button playButton;
    public Button stopButton;
    public Slider timeSlider;
    public Text statusText;
    public Dropdown replayFileDropdown;
    
    private ReplayManager _replay;
    private PacketCaptureManager _capture;
    private PacketStorageManager _storage;
    
    void Start()
    {
        _replay = FindObjectOfType<ReplayManager>();
        _capture = FindObjectOfType<PacketCaptureManager>();
        _storage = FindObjectOfType<PacketStorageManager>();
        
        SetupUI();
        UpdateUI();
    }
    
    void SetupUI()
    {
        recordButton.onClick.AddListener(ToggleRecording);
        playButton.onClick.AddListener(TogglePlayback);
        stopButton.onClick.AddListener(StopReplay);
        
        timeSlider.onValueChanged.AddListener(OnTimeSliderChanged);
        replayFileDropdown.onValueChanged.AddListener(OnReplayFileSelected);
        
        RefreshReplayFileList();
    }
    
    void Update()
    {
        UpdateUI();
    }
    
    void UpdateUI()
    {
        // 録画状態
        recordButton.GetComponentInChildren<Text>().text = 
            _capture.IsCapturing ? "停止" : "録画";
        recordButton.interactable = !_replay.IsInReplayMode;
        
        // 再生状態
        playButton.GetComponentInChildren<Text>().text = 
            _replay.CurrentState == ReplayManager.PlaybackState.Playing ? "一時停止" : "再生";
        playButton.interactable = _replay.HasReplayLoaded;
        
        stopButton.interactable = _replay.IsInReplayMode;
        
        // 時間スライダー
        if (_replay.HasReplayLoaded && !_timeSliderBeingDragged)
        {
            timeSlider.value = _replay.CurrentTime / _replay.TotalDuration;
        }
        
        // ステータステキスト
        if (_capture.IsCapturing)
        {
            statusText.text = $"録画中: {_capture.PacketCount} パケット";
        }
        else if (_replay.IsInReplayMode)
        {
            statusText.text = $"リプレイ: {_replay.CurrentTime:F1}s / {_replay.TotalDuration:F1}s";
        }
        else
        {
            statusText.text = "待機中";
        }
    }
    
    // 以下、イベントハンドラーメソッド...
    void ToggleRecording() { /* 実装 */ }
    void TogglePlayback() { /* 実装 */ }
    void StopReplay() { /* 実装 */ }
    void OnTimeSliderChanged(float value) { /* 実装 */ }
    void OnReplayFileSelected(int index) { /* 実装 */ }
    void RefreshReplayFileList() { /* 実装 */ }
}
```

## ベストプラクティス

### 1. パフォーマンス最適化

```csharp
public class OptimizedReplaySetup : MonoBehaviour
{
    void ConfigureForPerformance()
    {
        var capture = GetComponent<PacketCaptureManager>();
        
        // メモリ制限を適切に設定（プロジェクトに応じて調整）
        capture.MaxMemoryUsage = 50 * 1024 * 1024; // 50MB
        capture.MaxPackets = 50000; // 最大5万パケット
        
        // 不要なパケットタイプをフィルタリング
        capture.ExcludePacketTypes(new[] 
        {
            PacketId.PingPong,
            PacketId.TimingUpdate
        });
    }
}
```

### 2. エラーハンドリング

```csharp
public class SafeReplayOperations : MonoBehaviour
{
    async Task<bool> SafeLoadReplayAsync(string filePath)
    {
        try
        {
            var replayManager = FindObjectOfType<ReplayManager>();
            
            // ファイル存在チェック
            if (!File.Exists(filePath))
            {
                Debug.LogError($"リプレイファイルが見つかりません: {filePath}");
                return false;
            }
            
            // ファイル整合性チェック
            var storage = FindObjectOfType<PacketStorageManager>();
            var info = storage.GetReplayInfo(filePath);
            if (!info.HasValue)
            {
                Debug.LogError($"リプレイファイルが破損しています: {filePath}");
                return false;
            }
            
            // 非同期読み込み
            bool success = await Task.Run(() => replayManager.LoadReplay(filePath));
            
            if (success)
            {
                Debug.Log($"リプレイ読み込み成功: {info.Value.PacketCount} パケット");
                return true;
            }
            else
            {
                Debug.LogError("リプレイ読み込みに失敗しました");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"リプレイ読み込み中にエラーが発生: {ex.Message}");
            return false;
        }
    }
}
```

### 3. ゲーム統合パターン

```csharp
public class GameStateManager : MonoBehaviour
{
    public enum GameMode
    {
        Normal,
        Recording,
        Replaying
    }
    
    private GameMode _currentMode = GameMode.Normal;
    
    void Start()
    {
        // リプレイモード変更イベントを購読
        ReplayState.OnGlobalReplayModeEntered += OnReplayModeEntered;
        ReplayState.OnGlobalReplayModeExited += OnReplayModeExited;
    }
    
    void OnReplayModeEntered(System.Guid sessionId)
    {
        _currentMode = GameMode.Replaying;
        
        // ゲーム固有の設定
        DisablePlayerInput();
        ShowReplayUI();
        PauseAI();
        SetCameraToReplayMode();
        
        Debug.Log("リプレイモードに切り替わりました");
    }
    
    void OnReplayModeExited()
    {
        _currentMode = GameMode.Normal;
        
        // 通常モードに復帰
        EnablePlayerInput();
        HideReplayUI();
        ResumeAI();
        RestoreCameraToNormalMode();
        
        Debug.Log("通常モードに復帰しました");
    }
    
    // モード別の処理制御
    void DisablePlayerInput()
    {
        var players = FindObjectsOfType<PlayerController>();
        foreach (var player in players)
        {
            player.InputEnabled = false;
        }
    }
    
    void EnablePlayerInput()
    {
        var players = FindObjectsOfType<PlayerController>();
        foreach (var player in players)
        {
            player.InputEnabled = true;
        }
    }
    
    void ShowReplayUI()
    {
        // リプレイ専用UI表示
        GameObject.FindGameObjectWithTag("ReplayUI")?.SetActive(true);
        GameObject.FindGameObjectWithTag("GameUI")?.SetActive(false);
    }
}
```

## トラブルシューティング

### よくある問題と解決策

#### Q: パケットが記録されない
```csharp
// デバッグ用チェック
public void DiagnoseCaptureProblem()
{
    var capture = FindObjectOfType<PacketCaptureManager>();
    var networkManager = InstanceFinder.NetworkManager;
    
    if (networkManager == null)
    {
        Debug.LogError("NetworkManagerが見つかりません");
        return;
    }
    
    if (!networkManager.IsClientStarted)
    {
        Debug.LogError("クライアントが開始されていません");
        return;
    }
    
    if (!capture.IsInitialized)
    {
        Debug.LogError("PacketCaptureManagerが初期化されていません");
        capture.Initialize();
    }
    
    Debug.Log("キャプチャ診断完了 - 問題なし");
}
```

#### Q: リプレイが再生されない
```csharp
public void DiagnoseReplayProblem()
{
    var replay = FindObjectOfType<ReplayManager>();
    
    if (!replay.HasReplayLoaded)
    {
        Debug.LogError("リプレイが読み込まれていません");
        return;
    }
    
    if (replay.TotalPackets == 0)
    {
        Debug.LogError("リプレイファイルにパケットが含まれていません");
        return;
    }
    
    Debug.Log($"リプレイ診断: {replay.TotalPackets}パケット, {replay.TotalDuration:F1}秒");
}
```

## まとめ

このクイックスタートガイドで、FishNetパケットリプレイシステムの基本的な使用方法を理解できました。

**次のステップ**:
1. [技術リファレンス](FishNet_PacketReplay_Technical_Reference.md)で詳細な実装を学ぶ
2. [システムドキュメント](FishNet_PacketReplay_System.md)で全体的なアーキテクチャを理解する
3. プロジェクト固有の要件に合わせてカスタマイズする

**重要なポイント**:
- リプレイ中は入力処理を無効化する
- ネットワーク操作をリプレイモードでブロックする
- 適切なメモリ制限を設定する
- エラーハンドリングを忘れずに実装する

---

**対象読者**: FishNet初級〜中級者  
**所要時間**: 30分〜1時間  
**最終更新**: 2025年12月27日