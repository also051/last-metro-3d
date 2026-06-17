// ============================================================================
// RunResultExporter.cs — Last Metro Core
// ============================================================================
// Exports run results to SaveData and generates SummaryData for the UI.
// Called when a run ends (Completed or Failed).
//
// Responsibilities:
//   - Copy RunData → RunSaveData for persistence
//   - Update PersistentSaveData (best records, totals)
//   - Update StatisticsSaveData
//   - Generate SummaryData for the summary screen
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Core
{
    /// <summary>
    /// Summary data for the end-of-run screen.
    /// </summary>
    [Serializable]
    public class SummaryData
    {
        public int Floor;
        public int Score;
        public int AnomaliesDetected;
        public int PuzzlesSolved;
        public int Deaths;
        public float SurvivalTime;
        public float FinalSanity;
        public string Grade; // S/A/B/C/D
        public bool IsNewBestFloor;
        public bool IsNewBestScore;
        public int TotalRuns;

        public SummaryData()
        {
            Grade = "D";
        }
    }

    /// <summary>
    /// Exports run results and generates summary data.
    /// </summary>
    public class RunResultExporter
    {
        private readonly RunManager _runManager;
        private readonly SanitySystem _sanitySystem;

        public RunResultExporter(RunManager runManager, SanitySystem sanitySystem)
        {
            _runManager = runManager ?? throw new ArgumentNullException(nameof(runManager));
            _sanitySystem = sanitySystem ?? throw new ArgumentNullException(nameof(sanitySystem));
        }

        // ── Export to SaveData ───────────────────────────────────────

        /// <summary>
        /// Export current run data to a SaveData structure.
        /// Creates new SaveData if none provided.
        /// </summary>
        public SaveData ExportToSaveData(SaveData existing = null)
        {
            var data = existing ?? new SaveData
            {
                FormatVersion = SaveFormat.CurrentVersion,
                CurrentRun = new RunSaveData(),
                Persistent = new PersistentSaveData(),
                Statistics = new StatisticsSaveData()
            };

            var run = _runManager.Data;

            // Update current run
            data.CurrentRun.Floor = run.FloorIndex;
            data.CurrentRun.ElapsedTime = run.ElapsedTime;
            data.CurrentRun.Score = run.Score;
            data.CurrentRun.AnomaliesDetected = run.AnomaliesDetected;
            data.CurrentRun.PuzzlesSolved = run.PuzzlesSolved;
            data.CurrentRun.Deaths = run.PlayerDeaths;
            data.CurrentRun.Sanity = _sanitySystem.Current;
            data.CurrentRun.HasActiveRun = _runManager.Phase == RunPhase.Playing;

            // Update persistent totals
            data.Persistent.TotalRuns++;
            if (run.FloorIndex > data.Persistent.BestFloor)
                data.Persistent.BestFloor = run.FloorIndex;
            if (run.Score > data.Persistent.BestScore)
                data.Persistent.BestScore = run.Score;
            data.Persistent.TotalAnomaliesDetected += run.AnomaliesDetected;
            data.Persistent.TotalPuzzlesSolved += run.PuzzlesSolved;

            // Update statistics
            data.Statistics.TotalPlayTime += run.ElapsedTime;
            data.Statistics.TotalDeaths += run.PlayerDeaths;

            return data;
        }

        // ── Summary generation ───────────────────────────────────────

        /// <summary>
        /// Generate summary data for the end-of-run screen.
        /// </summary>
        public SummaryData GenerateSummary(SaveData saveData = null)
        {
            var run = _runManager.Data;
            var summary = new SummaryData
            {
                Floor = run.FloorIndex,
                Score = run.Score,
                AnomaliesDetected = run.AnomaliesDetected,
                PuzzlesSolved = run.PuzzlesSolved,
                Deaths = run.PlayerDeaths,
                SurvivalTime = run.ElapsedTime,
                FinalSanity = _sanitySystem.Current,
                Grade = CalculateGrade(run.Score, run.PlayerDeaths, run.FloorIndex)
            };

            // Check new records against save data
            if (saveData != null)
            {
                summary.IsNewBestFloor = run.FloorIndex > saveData.Persistent.BestFloor;
                summary.IsNewBestScore = run.Score > saveData.Persistent.BestScore;
                summary.TotalRuns = saveData.Persistent.TotalRuns + 1;
            }
            else
            {
                summary.IsNewBestFloor = true;
                summary.IsNewBestScore = true;
                summary.TotalRuns = 1;
            }

            return summary;
        }

        // ── Grade calculation ────────────────────────────────────────

        /// <summary>
        /// Calculate letter grade based on performance.
        /// S: score > 5000, 0 deaths, floor > 5
        /// A: score > 3000, deaths <= 1
        /// B: score > 1500, deaths <= 3
        /// C: score > 500
        /// D: everything else
        /// </summary>
        public static string CalculateGrade(int score, int deaths, int floor)
        {
            if (score >= 5000 && deaths == 0 && floor >= 5) return "S";
            if (score >= 3000 && deaths <= 1) return "A";
            if (score >= 1500 && deaths <= 3) return "B";
            if (score >= 500) return "C";
            return "D";
        }
    }
}
