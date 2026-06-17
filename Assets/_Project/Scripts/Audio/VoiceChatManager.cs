// ============================================================================
// VoiceChatManager.cs — Last Metro Audio
// ============================================================================
// 语音聊天管理器 — 近距离语音聊天系统。
// 基于距离的 3D 语音，玩家越近声音越清晰。
//
// 设计：
//   - 使用 IVoiceChatAdapter 抽象 Photon Voice 2
//   - ProximityVoice 根据距离调节音量/空间效果
//   - 支持静音、按键说话、语音检测
//   - 无 SDK 时使用 stub 实现
//
// GDD: 社交紧张 — 语音接近聊天
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Audio
{
    // ====================================================================
    // Events
    // ====================================================================

    /// <summary>玩家语音状态变化事件</summary>
    public readonly struct VoicePlayerStateChangedEvent
    {
        public readonly int ActorId;
        public readonly bool IsSpeaking;
        public readonly bool IsMuted;

        public VoicePlayerStateChangedEvent(int actorId, bool isSpeaking, bool isMuted)
        {
            ActorId = actorId;
            IsSpeaking = isSpeaking;
            IsMuted = isMuted;
        }
    }

    /// <summary>语音聊天连接状态变化事件</summary>
    public readonly struct VoiceChatConnectedEvent
    {
        public readonly bool IsConnected;

        public VoiceChatConnectedEvent(bool isConnected)
        {
            IsConnected = isConnected;
        }
    }

    // ====================================================================
    // Voice player state
    // ====================================================================

    /// <summary>
    /// 单个玩家的语音状态。
    /// </summary>
    public class VoicePlayerState
    {
        public int ActorId;
        public string PlayerName;
        public bool IsSpeaking;
        public bool IsMuted;        // 被本地玩家静音
        public bool IsSelfMuted;    // 自己静音了麦克风
        public float Volume;        // 0-1, 基于距离计算
        public float Distance;      // 到本地玩家的距离
        public Vector3 Position;    // 世界坐标

        public VoicePlayerState(int actorId, string playerName)
        {
            ActorId = actorId;
            PlayerName = playerName;
            Volume = 1f;
        }
    }

    // ====================================================================
    // IVoiceChatAdapter — 语音聊天抽象接口
    // ====================================================================

    /// <summary>
    /// 语音聊天适配器接口。
    /// 生产环境使用 PhotonVoiceAdapter，测试使用 MockVoiceAdapter。
    /// </summary>
    public interface IVoiceChatAdapter
    {
        /// <summary>是否已连接到语音服务器。</summary>
        bool IsConnected { get; }

        /// <summary>本地麦克风是否静音。</summary>
        bool IsMicrophoneMuted { get; }

        /// <summary>连接到语音服务器。</summary>
        void Connect();

        /// <summary>断开连接。</summary>
        void Disconnect();

        /// <summary>静音/取消静音本地麦克风。</summary>
        void SetMicrophoneMute(bool muted);

        /// <summary>设置本地玩家的语音传输模式。</summary>
        void SetTransmitMode(VoiceTransmitMode mode);

        /// <summary>设置远程玩家的音量 (0-1)。</summary>
        void SetPlayerVolume(int actorId, float volume);

        /// <summary>静音/取消静音远程玩家。</summary>
        void SetPlayerMuted(int actorId, bool muted);

        /// <summary>获取本地语音级别 (0-1)。</summary>
        float GetLocalVoiceLevel();

        /// <summary>检查远程玩家是否在说话。</summary>
        bool IsPlayerSpeaking(int actorId);
    }

    /// <summary>
    /// 语音传输模式。
    /// </summary>
    public enum VoiceTransmitMode
    {
        /// <summary>语音活动检测 (VAD) — 自动检测说话。</summary>
        VoiceActivity,

        /// <summary>按键说话 — 按住按键时传输。</summary>
        PushToTalk,

        /// <summary>始终开启 — 持续传输。</summary>
        AlwaysOn
    }

    // ====================================================================
    // VoiceChatManager
    // ====================================================================

    /// <summary>
    /// 语音聊天管理器。
    /// 管理所有玩家的语音状态，处理近距离音量计算。
    /// </summary>
    public class VoiceChatManager
    {
        private readonly IVoiceChatAdapter _adapter;
        private readonly Dictionary<int, VoicePlayerState> _players = new();
        private int _localActorId;
        private VoiceTransmitMode _transmitMode = VoiceTransmitMode.VoiceActivity;
        private bool _isPushToTalkActive;

        // 近距离语音参数
        private float _maxHearDistance = 30f;
        private float _minVolume = 0.05f;
        private float _rolloffFactor = 1f;

        // 语音检测阈值
        private float _voiceDetectionThreshold = 0.1f;

        /// <summary>本地玩家的 ActorId。</summary>
        public int LocalActorId => _localActorId;

        /// <summary>是否已连接。</summary>
        public bool IsConnected => _adapter.IsConnected;

        /// <summary>当前传输模式。</summary>
        public VoiceTransmitMode TransmitMode => _transmitMode;

        /// <summary>最大听距。</summary>
        public float MaxHearDistance
        {
            get => _maxHearDistance;
            set => _maxHearDistance = Mathf.Max(1f, value);
        }

        /// <summary>最小音量。</summary>
        public float MinVolume
        {
            get => _minVolume;
            set => _minVolume = Mathf.Clamp01(value);
        }

        /// <summary>衰减因子。</summary>
        public float RolloffFactor
        {
            get => _rolloffFactor;
            set => _rolloffFactor = Mathf.Max(0.1f, value);
        }

        /// <summary>语音检测阈值。</summary>
        public float VoiceDetectionThreshold
        {
            get => _voiceDetectionThreshold;
            set => _voiceDetectionThreshold = Mathf.Clamp01(value);
        }

        /// <summary>所有玩家状态。</summary>
        public IReadOnlyDictionary<int, VoicePlayerState> Players => _players;

        /// <summary>玩家数量。</summary>
        public int PlayerCount => _players.Count;

        public VoiceChatManager(IVoiceChatAdapter adapter)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
        }

        // ----------------------------------------------------------------
        // 连接
        // ----------------------------------------------------------------

        /// <summary>
        /// 初始化本地玩家并连接语音。
        /// </summary>
        public void Initialize(int localActorId, string playerName)
        {
            _localActorId = localActorId;
            _players[localActorId] = new VoicePlayerState(localActorId, playerName);
            _adapter.Connect();
            EventBus.Publish(new VoiceChatConnectedEvent(true));
        }

        /// <summary>
        /// 断开语音连接。
        /// </summary>
        public void Shutdown()
        {
            _adapter.Disconnect();
            _players.Clear();
            EventBus.Publish(new VoiceChatConnectedEvent(false));
        }

        // ----------------------------------------------------------------
        // 玩家管理
        // ----------------------------------------------------------------

        /// <summary>
        /// 添加远程玩家。
        /// </summary>
        public void AddPlayer(int actorId, string playerName)
        {
            if (_players.ContainsKey(actorId)) return;
            _players[actorId] = new VoicePlayerState(actorId, playerName);
        }

        /// <summary>
        /// 移除玩家。
        /// </summary>
        public bool RemovePlayer(int actorId)
        {
            return _players.Remove(actorId);
        }

        /// <summary>
        /// 获取玩家状态。
        /// </summary>
        public VoicePlayerState GetPlayer(int actorId)
        {
            _players.TryGetValue(actorId, out var state);
            return state;
        }

        // ----------------------------------------------------------------
        // 传输模式
        // ----------------------------------------------------------------

        /// <summary>
        /// 设置传输模式。
        /// </summary>
        public void SetTransmitMode(VoiceTransmitMode mode)
        {
            _transmitMode = mode;
            _adapter.SetTransmitMode(mode);
        }

        /// <summary>
        /// 按键说话 — 按下。
        /// </summary>
        public void PushToTalkPressed()
        {
            _isPushToTalkActive = true;
        }

        /// <summary>
        /// 按键说话 — 释放。
        /// </summary>
        public void PushToTalkReleased()
        {
            _isPushToTalkActive = false;
        }

        // ----------------------------------------------------------------
        // 静音
        // ----------------------------------------------------------------

        /// <summary>
        /// 静音/取消静音本地麦克风。
        /// </summary>
        public void SetMicrophoneMute(bool muted)
        {
            _adapter.SetMicrophoneMute(muted);
            if (_players.TryGetValue(_localActorId, out var local))
            {
                local.IsSelfMuted = muted;
                EventBus.Publish(new VoicePlayerStateChangedEvent(_localActorId, false, muted));
            }
        }

        /// <summary>
        /// 静音/取消静音远程玩家。
        /// </summary>
        public void SetPlayerMuted(int actorId, bool muted)
        {
            if (!_players.ContainsKey(actorId)) return;
            _players[actorId].IsMuted = muted;
            _adapter.SetPlayerMuted(actorId, muted);
            EventBus.Publish(new VoicePlayerStateChangedEvent(actorId, false, muted));
        }

        /// <summary>
        /// 切换玩家静音状态。
        /// </summary>
        public bool TogglePlayerMute(int actorId)
        {
            if (!_players.ContainsKey(actorId)) return false;
            bool newMuted = !_players[actorId].IsMuted;
            SetPlayerMuted(actorId, newMuted);
            return newMuted;
        }

        // ----------------------------------------------------------------
        // 位置更新
        // ----------------------------------------------------------------

        /// <summary>
        /// 更新本地玩家位置。
        /// </summary>
        public void UpdateLocalPosition(Vector3 position)
        {
            if (_players.TryGetValue(_localActorId, out var local))
            {
                local.Position = position;
            }
        }

        /// <summary>
        /// 更新远程玩家位置。
        /// </summary>
        public void UpdatePlayerPosition(int actorId, Vector3 position)
        {
            if (_players.TryGetValue(actorId, out var player))
            {
                player.Position = position;
            }
        }

        // ----------------------------------------------------------------
        // Tick — 每帧更新
        // ----------------------------------------------------------------

        /// <summary>
        /// 每帧更新：计算距离、音量、说话状态。
        /// </summary>
        public void Tick()
        {
            if (!_players.TryGetValue(_localActorId, out var local)) return;

            // 检查本地玩家是否在说话
            bool localSpeaking = false;
            if (!_adapter.IsMicrophoneMuted)
            {
                float level = _adapter.GetLocalVoiceLevel();
                localSpeaking = _transmitMode switch
                {
                    VoiceTransmitMode.AlwaysOn => level > 0.01f,
                    VoiceTransmitMode.PushToTalk => _isPushToTalkActive && level > 0.01f,
                    VoiceTransmitMode.VoiceActivity => level > _voiceDetectionThreshold,
                    _ => false
                };
            }
            local.IsSpeaking = localSpeaking;

            // 更新远程玩家
            foreach (var kv in _players)
            {
                if (kv.Key == _localActorId) continue;

                var player = kv.Value;
                float distance = Vector3.Distance(local.Position, player.Position);
                player.Distance = distance;

                // 计算基于距离的音量
                float volume = CalculateProximityVolume(distance);
                player.Volume = volume;
                _adapter.SetPlayerVolume(kv.Key, volume);

                // 检查是否在说话
                player.IsSpeaking = _adapter.IsPlayerSpeaking(kv.Key);
            }
        }

        // ----------------------------------------------------------------
        // 近距离音量计算
        // ----------------------------------------------------------------

        /// <summary>
        /// 根据距离计算音量。使用反距离衰减模型。
        /// </summary>
        /// <param name="distance">两个玩家之间的距离。</param>
        /// <returns>0-1 的音量值。</returns>
        public float CalculateProximityVolume(float distance)
        {
            if (distance <= 0f) return 1f;
            if (distance >= _maxHearDistance) return 0f;

            // 反距离衰减: volume = 1 / (1 + distance * rolloff)
            float rawVolume = 1f / (1f + distance * _rolloffFactor);
            return Mathf.Max(_minVolume, rawVolume);
        }

        /// <summary>
        /// 检查玩家是否在听距内。
        /// </summary>
        public bool IsWithinHearingDistance(int actorId)
        {
            if (!_players.TryGetValue(actorId, out var player)) return false;
            return player.Distance <= _maxHearDistance;
        }

        /// <summary>
        /// 获取所有在听距内的玩家。
        /// </summary>
        public IEnumerable<VoicePlayerState> GetPlayersInHearingRange()
        {
            foreach (var kv in _players)
            {
                if (kv.Key == _localActorId) continue;
                if (kv.Value.Distance <= _maxHearDistance)
                    yield return kv.Value;
            }
        }

        // ----------------------------------------------------------------
        // 查询
        // ----------------------------------------------------------------

        /// <summary>
        /// 获取当前说话的玩家列表。
        /// </summary>
        public IEnumerable<VoicePlayerState> GetSpeakingPlayers()
        {
            foreach (var kv in _players)
            {
                if (kv.Value.IsSpeaking)
                    yield return kv.Value;
            }
        }

        /// <summary>
        /// 获取被静音的玩家列表。
        /// </summary>
        public IEnumerable<VoicePlayerState> GetMutedPlayers()
        {
            foreach (var kv in _players)
            {
                if (kv.Value.IsMuted)
                    yield return kv.Value;
            }
        }
    }

    // ====================================================================
    // NullVoiceAdapter — 无 SDK 时的 stub
    // ====================================================================

    /// <summary>
    /// 空语音适配器。当 Photon Voice 2 未安装时使用。
    /// 所有操作都是 no-op，不产生实际语音。
    /// </summary>
    public class NullVoiceAdapter : IVoiceChatAdapter
    {
        public bool IsConnected => false;
        public bool IsMicrophoneMuted => true;

        public void Connect()
        {
            Debug.LogWarning("[VoiceChat] Photon Voice 2 not installed — Connect() is stub");
        }

        public void Disconnect() { }
        public void SetMicrophoneMute(bool muted) { }
        public void SetTransmitMode(VoiceTransmitMode mode) { }
        public void SetPlayerVolume(int actorId, float volume) { }
        public void SetPlayerMuted(int actorId, bool muted) { }
        public float GetLocalVoiceLevel() => 0f;
        public bool IsPlayerSpeaking(int actorId) => false;
    }
}
