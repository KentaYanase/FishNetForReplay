using FishNet.Object;
using UnityEngine;

namespace FishNet.PacketReplay
{
    /// <summary>
    /// Extension methods for FishNet components to easily check replay mode.
    /// </summary>
    public static class ReplayExtensions
    {
        /// <summary>
        /// Checks if this NetworkBehaviour is currently in replay mode.
        /// </summary>
        /// <param name="networkBehaviour">NetworkBehaviour instance.</param>
        /// <returns>True if in replay mode.</returns>
        public static bool IsInReplayMode(this NetworkBehaviour networkBehaviour)
        {
            return ReplayState.IsInReplayMode;
        }

        /// <summary>
        /// Checks if replay is actively playing.
        /// </summary>
        /// <param name="networkBehaviour">NetworkBehaviour instance.</param>
        /// <returns>True if replay is actively playing.</returns>
        public static bool IsReplayActive(this NetworkBehaviour networkBehaviour)
        {
            return ReplayState.IsReplayActive;
        }

        /// <summary>
        /// Checks if this NetworkObject is currently in replay mode.
        /// </summary>
        /// <param name="networkObject">NetworkObject instance.</param>
        /// <returns>True if in replay mode.</returns>
        public static bool IsInReplayMode(this NetworkObject networkObject)
        {
            return ReplayState.IsInReplayMode;
        }

        /// <summary>
        /// Checks if replay is actively playing.
        /// </summary>
        /// <param name="networkObject">NetworkObject instance.</param>
        /// <returns>True if replay is actively playing.</returns>
        public static bool IsReplayActive(this NetworkObject networkObject)
        {
            return ReplayState.IsReplayActive;
        }

        /// <summary>
        /// Executes code only if NOT in replay mode.
        /// </summary>
        /// <param name="networkBehaviour">NetworkBehaviour instance.</param>
        /// <param name="action">Action to execute.</param>
        public static void ExecuteIfNotReplay(this NetworkBehaviour networkBehaviour, System.Action action)
        {
            if (!ReplayState.IsReplayActive)
            {
                action?.Invoke();
            }
        }

        /// <summary>
        /// Executes code only if in replay mode.
        /// </summary>
        /// <param name="networkBehaviour">NetworkBehaviour instance.</param>
        /// <param name="action">Action to execute.</param>
        public static void ExecuteIfReplay(this NetworkBehaviour networkBehaviour, System.Action action)
        {
            if (ReplayState.IsReplayActive)
            {
                action?.Invoke();
            }
        }

        /// <summary>
        /// Executes different code based on replay mode.
        /// </summary>
        /// <param name="networkBehaviour">NetworkBehaviour instance.</param>
        /// <param name="replayAction">Action to execute if in replay mode.</param>
        /// <param name="normalAction">Action to execute if not in replay mode.</param>
        public static void ExecuteByMode(this NetworkBehaviour networkBehaviour, System.Action replayAction, System.Action normalAction)
        {
            if (ReplayState.IsReplayActive)
            {
                replayAction?.Invoke();
            }
            else
            {
                normalAction?.Invoke();
            }
        }

        /// <summary>
        /// Checks if network operations should be blocked for this behaviour.
        /// </summary>
        /// <param name="networkBehaviour">NetworkBehaviour instance.</param>
        /// <returns>True if network operations should be blocked.</returns>
        public static bool ShouldBlockNetworkOperations(this NetworkBehaviour networkBehaviour)
        {
            return ReplayState.ShouldBlockNetworkOperations();
        }

        /// <summary>
        /// Checks if this context is safe for gameplay operations.
        /// </summary>
        /// <param name="networkBehaviour">NetworkBehaviour instance.</param>
        /// <returns>True if safe for gameplay operations.</returns>
        public static bool IsSafeForGameplay(this NetworkBehaviour networkBehaviour)
        {
            return ReplayState.IsSafeForGameplay();
        }
    }

    /// <summary>
    /// Attribute to mark methods that should not execute during replay.
    /// </summary>
    [System.AttributeUsage(System.AttributeTargets.Method)]
    public class BlockInReplayAttribute : System.Attribute
    {
        /// <summary>
        /// Custom message to log when method is blocked.
        /// </summary>
        public string Message { get; set; }

        public BlockInReplayAttribute(string message = null)
        {
            Message = message;
        }
    }

    /// <summary>
    /// Attribute to mark methods that should only execute during replay.
    /// </summary>
    [System.AttributeUsage(System.AttributeTargets.Method)]
    public class ReplayOnlyAttribute : System.Attribute
    {
        /// <summary>
        /// Custom message to log when method is blocked.
        /// </summary>
        public string Message { get; set; }

        public ReplayOnlyAttribute(string message = null)
        {
            Message = message;
        }
    }

    /// <summary>
    /// Helper class for conditional compilation based on replay mode.
    /// </summary>
    public static class ReplayConditional
    {
        /// <summary>
        /// Logs a message only if in replay mode.
        /// </summary>
        /// <param name="message">Message to log.</param>
        public static void LogIfReplay(string message)
        {
            if (ReplayState.IsReplayActive)
            {
                Debug.Log($"[REPLAY] {message}");
            }
        }

        /// <summary>
        /// Logs a message only if NOT in replay mode.
        /// </summary>
        /// <param name="message">Message to log.</param>
        public static void LogIfNotReplay(string message)
        {
            if (!ReplayState.IsReplayActive)
            {
                Debug.Log($"[LIVE] {message}");
            }
        }

        /// <summary>
        /// Creates a conditional guard for replay mode operations.
        /// </summary>
        /// <returns>Guard object that can be used in using statements.</returns>
        public static ReplayGuard CreateReplayGuard()
        {
            return new ReplayGuard();
        }
    }

    /// <summary>
    /// Guard object for safely executing code based on replay mode.
    /// </summary>
    public struct ReplayGuard : System.IDisposable
    {
        private bool _wasInReplay;

        internal ReplayGuard(bool dummy = false)
        {
            _wasInReplay = ReplayState.IsReplayActive;
        }

        /// <summary>
        /// Whether replay mode changed during the guard's lifetime.
        /// </summary>
        public bool ReplayModeChanged => _wasInReplay != ReplayState.IsReplayActive;

        /// <summary>
        /// Whether currently in replay mode.
        /// </summary>
        public bool IsInReplay => ReplayState.IsReplayActive;

        /// <summary>
        /// Whether safe for normal operations.
        /// </summary>
        public bool IsSafeForOperations => !ReplayState.IsReplayActive;

        public void Dispose()
        {
            // Guard cleanup if needed
        }
    }
}