using FishNet.Object;
using UnityEngine;

namespace FishNet.PacketReplay.Examples
{
    /// <summary>
    /// リプレイモード認識機能を示すプレイヤーコントローラーの例。
    /// </summary>
    public class ReplayAwarePlayerController : NetworkBehaviour
    {
        [Header("移動")]
        [SerializeField] private float _moveSpeed = 5f;
        [SerializeField] private float _jumpForce = 10f;
        
        [Header("デバッグ")]
        [SerializeField] private bool _enableDebugLogs = true;

        private Rigidbody _rigidbody;
        private bool _isGrounded;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            // オーナーでリプレイモードでない場合のみ入力を処理
            if (!IsOwner) return;
            
            // 拡張メソッドを使用してリプレイモードをチェック
            if (this.IsReplayActive())
            {
                if (_enableDebugLogs)
                    ReplayConditional.LogIfReplay("入力処理をスキップ - リプレイモード中");
                return;
            }

            ProcessInput();
        }

        /// <summary>
        /// プレイヤー入力を処理 - リプレイモードでない場合のみ実行。
        /// </summary>
        private void ProcessInput()
        {
            Vector3 movement = Vector3.zero;
            
            // 移動入力を取得
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
                movement += transform.forward;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
                movement -= transform.forward;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                movement -= transform.right;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                movement += transform.right;

            // 移動を適用
            if (movement != Vector3.zero)
            {
                MovePlayer(movement.normalized);
            }

            // ジャンプ入力
            if (Input.GetKeyDown(KeyCode.Space) && _isGrounded)
            {
                Jump();
            }
        }

        /// <summary>
        /// プレイヤーを移動 - リプレイモードに基づく条件付き実行を使用。
        /// </summary>
        /// <param name="direction">移動方向。</param>
        [ServerRpc]
        private void MovePlayer(Vector3 direction)
        {
            // 条件付き実行のための拡張メソッドを使用
            this.ExecuteIfNotReplay(() =>
            {
                Vector3 movement = direction * _moveSpeed * Time.fixedDeltaTime;
                _rigidbody.MovePosition(transform.position + movement);
                
                if (_enableDebugLogs)
                    ReplayConditional.LogIfNotReplay($"プレイヤーが移動: {direction}");
            });
        }

        /// <summary>
        /// プレイヤーをジャンプさせる - リプレイ中はブロック。
        /// </summary>
        [ServerRpc]
        [BlockInReplay("リプレイ中はジャンプがブロックされます")]
        private void Jump()
        {
            // ネットワーク操作をブロックすべきかチェック
            if (this.ShouldBlockNetworkOperations())
            {
                Debug.LogWarning("ジャンプがブロックされました - リプレイ中はネットワーク操作が無効");
                return;
            }

            _rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
            _isGrounded = false;

            if (_enableDebugLogs)
                Debug.Log("プレイヤーがジャンプしました！");
        }

        /// <summary>
        /// 特殊エフェクトを処理 - リプレイとライブモードで異なる動作。
        /// </summary>
        [ObserversRpc]
        private void PlayEffect(Vector3 position)
        {
            // モードに基づいて異なるコードを実行
            this.ExecuteByMode(
                replayAction: () =>
                {
                    // リプレイモード - 異なるエフェクトを表示する場合がある
                    Debug.Log($"[リプレイ] エフェクトを再生中: {position}");
                    // ここで「リプレイ」オーバーレイエフェクトを表示できる
                },
                normalAction: () =>
                {
                    // ライブモード - 通常のエフェクト
                    Debug.Log($"[ライブ] エフェクトを再生中: {position}");
                    // 通常のパーティクルエフェクト、サウンドなど
                }
            );
        }

        /// <summary>
        /// 安全な操作のためのリプレイガードの使用例。
        /// </summary>
        private void PerformComplexOperation()
        {
            using (var guard = ReplayConditional.CreateReplayGuard())
            {
                if (!guard.IsSafeForOperations)
                {
                    Debug.Log("複雑な操作をスキップ - リプレイモード中");
                    return;
                }

                // ライブモードでのみ実行すべき操作を実行
                // ... 複雑なロジックをここに ...

                // 操作中にリプレイモードが変更されたかチェック
                if (guard.ReplayModeChanged)
                {
                    Debug.LogWarning("操作中にリプレイモードが変更されました！");
                }
            }
        }

        /// <summary>
        /// リプレイ中のみ実行すべきメソッドの例。
        /// </summary>
        [ReplayOnly("このメソッドはリプレイ中のみ動作します")]
        private void ReplayOnlyMethod()
        {
            if (!this.IsReplayActive())
            {
                Debug.LogWarning("ReplayOnlyMethodがリプレイモード外で呼び出されました！");
                return;
            }

            Debug.Log("リプレイ専用ロジックを実行中");
            // 特別なリプレイ専用の動作をここに
        }

        #region 地面検出
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Ground"))
            {
                _isGrounded = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Ground"))
            {
                _isGrounded = false;
            }
        }
        #endregion

        #region リプレイイベントハンドラー
        public override void OnStartClient()
        {
            base.OnStartClient();

            // グローバルリプレイイベントを購読
            ReplayState.OnGlobalReplayModeEntered += OnReplayModeEntered;
            ReplayState.OnGlobalReplayModeExited += OnReplayModeExited;
            ReplayState.OnGlobalPlaybackStateChanged += OnPlaybackStateChanged;
        }

        public override void OnStopClient()
        {
            // グローバルリプレイイベントの購読を解除
            ReplayState.OnGlobalReplayModeEntered -= OnReplayModeEntered;
            ReplayState.OnGlobalReplayModeExited -= OnReplayModeExited;
            ReplayState.OnGlobalPlaybackStateChanged -= OnPlaybackStateChanged;

            base.OnStopClient();
        }

        private void OnReplayModeEntered(System.Guid sessionId)
        {
            Debug.Log($"プレイヤー {ObjectId}: リプレイモードに入りました (セッション: {sessionId})");
            
            // 入力処理を無効化
            enabled = false;
            
            // リプレイ用の視覚的外観を変更
            var renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = Color.cyan; // リプレイモード用のシアン色
            }
        }

        private void OnReplayModeExited()
        {
            Debug.Log($"プレイヤー {ObjectId}: リプレイモードを終了しました");
            
            // 入力処理を再有効化
            if (IsOwner)
                enabled = true;
                
            // 通常の外観を復元
            var renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = Color.white; // 通常の色
            }
        }

        private void OnPlaybackStateChanged(ReplayManager.PlaybackState state)
        {
            Debug.Log($"プレイヤー {ObjectId}: リプレイ状態が {state} に変更されました");
            
            switch (state)
            {
                case ReplayManager.PlaybackState.Playing:
                    // リプレイがアクティブに再生中
                    break;
                case ReplayManager.PlaybackState.Paused:
                    // リプレイが一時停止中
                    break;
                case ReplayManager.PlaybackState.Stopped:
                    // リプレイが停止
                    break;
            }
        }
        #endregion
    }
}