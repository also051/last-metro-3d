// ============================================================================
// HUDController.cs — Last Metro UI System
// ============================================================================
// HUD data binding — holds the data model for in-game HUD (sanity, score,
// floor, anomaly hint, entity warning). Uses dirty flag pattern to batch
// updates — the view layer queries HasChanges and clears the flag.
// ============================================================================

using System.Collections.Generic;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.UI
{
    /// <summary>
    /// Data model for the in-game HUD. Pure data — no rendering.
    /// View layer reads these values and renders.
    /// </summary>
    [System.Serializable]
    public class HUDData
    {
        // Sanity
        public float SanityCurrent = 100f;
        public float SanityMax = 100f;
        public string SanityTier = "正常";

        // Score / Floor
        public int Score;
        public int FloorIndex;
        public string FloorName = "B1";

        // Anomaly hint
        public bool AnomalyHintVisible;
        public string AnomalyHintText = "";

        // Entity warning
        public bool EntityWarningVisible;
        public string EntityWarningText = "";

        // Timer
        public float ElapsedTime;

        // Puzzle progress
        public bool PuzzleProgressVisible;
        public float PuzzleProgress;

        // Player count (multiplayer)
        public int PlayerCount;
        public int AlivePlayerCount;

        public void Reset()
        {
            SanityCurrent = 100f;
            SanityMax = 100f;
            SanityTier = "正常";
            Score = 0;
            FloorIndex = 0;
            FloorName = "B1";
            AnomalyHintVisible = false;
            AnomalyHintText = "";
            EntityWarningVisible = false;
            EntityWarningText = "";
            ElapsedTime = 0f;
            PuzzleProgressVisible = false;
            PuzzleProgress = 0f;
            PlayerCount = 0;
            AlivePlayerCount = 0;
        }
    }

    /// <summary>
    /// Event published when HUD data changes. View layer subscribes.
    /// </summary>
    public readonly struct HUDUpdatedEvent
    {
        public readonly HUDData Data;
        public readonly string ChangedField;

        public HUDUpdatedEvent(HUDData data, string changedField)
        {
            Data = data;
            ChangedField = changedField;
        }
    }

    /// <summary>
    /// Manages HUD data model. Game systems call setters; view layer reads data.
    /// Dirty flag prevents redundant updates.
    /// </summary>
    public class HUDController
    {
        private readonly HUDData _data = new();
        private bool _isDirty;
        private readonly HashSet<string> _dirtyFields = new();

        public HUDController() { }

        // ----------------------------------------------------------------
        // State
        // ----------------------------------------------------------------

        /// <summary>Current HUD data (read-only snapshot for view layer).</summary>
        public HUDData Data => _data;

        /// <summary>True if any field changed since last ClearDirty().</summary>
        public bool IsDirty => _isDirty;

        /// <summary>Fields that changed since last ClearDirty().</summary>
        public IReadOnlyCollection<string> DirtyFields => _dirtyFields;

        /// <summary>Clears dirty flag. Call after view layer renders.</summary>
        public void ClearDirty()
        {
            _isDirty = false;
            _dirtyFields.Clear();
        }

        // ----------------------------------------------------------------
        // Sanity
        // ----------------------------------------------------------------

        public void SetSanity(float current, float max, string tier)
        {
            if (Mathf.Approximately(_data.SanityCurrent, current) &&
                Mathf.Approximately(_data.SanityMax, max) &&
                _data.SanityTier == tier)
                return;

            _data.SanityCurrent = current;
            _data.SanityMax = max;
            _data.SanityTier = tier;
            MarkDirty("sanity");
        }

        public float SanityNormalized => _data.SanityMax > 0
            ? _data.SanityCurrent / _data.SanityMax
            : 0f;

        // ----------------------------------------------------------------
        // Score / Floor
        // ----------------------------------------------------------------

        public void SetScore(int score)
        {
            if (_data.Score == score) return;
            _data.Score = score;
            MarkDirty("score");
        }

        public void SetFloor(int floorIndex, string floorName)
        {
            if (_data.FloorIndex == floorIndex && _data.FloorName == floorName) return;
            _data.FloorIndex = floorIndex;
            _data.FloorName = floorName;
            MarkDirty("floor");
        }

        // ----------------------------------------------------------------
        // Anomaly hint
        // ----------------------------------------------------------------

        public void ShowAnomalyHint(string text)
        {
            _data.AnomalyHintVisible = true;
            _data.AnomalyHintText = text;
            MarkDirty("anomaly_hint");
        }

        public void HideAnomalyHint()
        {
            if (!_data.AnomalyHintVisible) return;
            _data.AnomalyHintVisible = false;
            _data.AnomalyHintText = "";
            MarkDirty("anomaly_hint");
        }

        // ----------------------------------------------------------------
        // Entity warning
        // ----------------------------------------------------------------

        public void ShowEntityWarning(string text)
        {
            _data.EntityWarningVisible = true;
            _data.EntityWarningText = text;
            MarkDirty("entity_warning");
        }

        public void HideEntityWarning()
        {
            if (!_data.EntityWarningVisible) return;
            _data.EntityWarningVisible = false;
            _data.EntityWarningText = "";
            MarkDirty("entity_warning");
        }

        // ----------------------------------------------------------------
        // Timer
        // ----------------------------------------------------------------

        public void SetElapsedTime(float time)
        {
            if (Mathf.Approximately(_data.ElapsedTime, time)) return;
            _data.ElapsedTime = time;
            MarkDirty("timer");
        }

        // ----------------------------------------------------------------
        // Puzzle progress
        // ----------------------------------------------------------------

        public void ShowPuzzleProgress(float progress)
        {
            _data.PuzzleProgressVisible = true;
            _data.PuzzleProgress = Mathf.Clamp01(progress);
            MarkDirty("puzzle");
        }

        public void HidePuzzleProgress()
        {
            if (!_data.PuzzleProgressVisible) return;
            _data.PuzzleProgressVisible = false;
            MarkDirty("puzzle");
        }

        // ----------------------------------------------------------------
        // Player count
        // ----------------------------------------------------------------

        public void SetPlayerCount(int total, int alive)
        {
            if (_data.PlayerCount == total && _data.AlivePlayerCount == alive) return;
            _data.PlayerCount = total;
            _data.AlivePlayerCount = alive;
            MarkDirty("players");
        }

        // ----------------------------------------------------------------
        // Reset
        // ----------------------------------------------------------------

        public void Reset()
        {
            _data.Reset();
            MarkDirty("reset");
        }

        // ----------------------------------------------------------------
        // Internals
        // ----------------------------------------------------------------

        private void MarkDirty(string field)
        {
            _isDirty = true;
            _dirtyFields.Add(field);
            EventBus.Publish(new HUDUpdatedEvent(_data, field));
        }

        private static bool Approximately(string a, string b) => a == b;
    }
}
