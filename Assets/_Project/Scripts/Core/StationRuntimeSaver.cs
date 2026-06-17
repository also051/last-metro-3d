// ============================================================================
// StationRuntimeSaver.cs — Last Metro Core
// ============================================================================
// Extension methods for saving/restoring StationRuntime state.
// Serializes anomalies, puzzles, terror level, and floor state.
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Audio;
using LastMetro.Station;

namespace LastMetro.Core
{
    /// <summary>
    /// Serializable snapshot of StationRuntime state.
    /// </summary>
    [Serializable]
    public class StationSaveData
    {
        public int Seed;
        public int CurrentFloor;
        public int RoomCount;
        public List<AnomalySaveData> Anomalies = new List<AnomalySaveData>();
        public List<PuzzleSaveData> Puzzles = new List<PuzzleSaveData>();
        public float TerrorLevel;
    }

    [Serializable]
    public class AnomalySaveData
    {
        public int AnomalyId;
        public int RoomId;
        public string State;
        public string Type;
        public string Severity;
    }

    [Serializable]
    public class PuzzleSaveData
    {
        public int PuzzleId;
        public int RoomId;
        public string State;
        public float Progress;
    }

    /// <summary>
    /// Extension methods for StationRuntime serialization.
    /// </summary>
    public static class StationRuntimeSaver
    {
        /// <summary>
        /// Serialize StationRuntime state to save data.
        /// </summary>
        public static StationSaveData ToSaveData(this StationRuntime runtime)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));

            var data = new StationSaveData
            {
                Seed = runtime.Config != null ? runtime.Config.seed : 0,
                CurrentFloor = runtime.CurrentFloor,
                RoomCount = runtime.Layout?.RoomCount ?? 0,
                TerrorLevel = runtime.Audio?.Terror?.TerrorLevel ?? 0f
            };

            // Save anomalies
            if (runtime.Anomalies != null)
            {
                foreach (var anomaly in runtime.Anomalies.All)
                {
                    data.Anomalies.Add(new AnomalySaveData
                    {
                        AnomalyId = anomaly.AnomalyId,
                        RoomId = anomaly.RoomId,
                        State = anomaly.State.ToString(),
                        Type = anomaly.Type.ToString(),
                        Severity = anomaly.Severity.ToString()
                    });
                }
            }

            // Save puzzles
            if (runtime.Puzzles != null)
            {
                foreach (var puzzle in runtime.Puzzles)
                {
                    data.Puzzles.Add(new PuzzleSaveData
                    {
                        PuzzleId = puzzle.PuzzleId,
                        RoomId = puzzle.RoomId,
                        State = puzzle.State.ToString(),
                        Progress = puzzle.Progress
                    });
                }
            }

            return data;
        }

        /// <summary>
        /// Restore StationRuntime state from save data.
        /// Note: Layout must be regenerated from seed before calling this.
        /// </summary>
        public static void LoadFromSaveData(this StationRuntime runtime, StationSaveData data)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));
            if (data == null) throw new ArgumentNullException(nameof(data));

            // Restore terror level
            if (runtime.Audio?.Terror != null)
            {
                runtime.Audio.Terror.Reset();
                if (data.TerrorLevel > 0f)
                {
                    runtime.Audio.Terror.SetContribution(
                        LastMetro.Events.Audio.TerrorSource.Event,
                        data.TerrorLevel);
                }
            }
        }
    }
}
