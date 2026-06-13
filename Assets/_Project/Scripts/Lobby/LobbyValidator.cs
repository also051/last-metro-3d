// ============================================================================
// LobbyValidator.cs — Last Metro Lobby
// ============================================================================
// Validation utilities for lobby operations.
// Pure C# — no Unity dependencies beyond string operations.
//
// GDD: design/gdd/lobby-system.md
// ============================================================================

using System.Text.RegularExpressions;

namespace LastMetro.Lobby
{
    /// <summary>
    /// Validation utilities for lobby operations.
    /// </summary>
    public static class LobbyValidator
    {
        // Room name: Chinese, English, digits, underscore only
        private static readonly Regex RoomNameRegex = new Regex(
            @"^[一-鿿㐀-䶿a-zA-Z0-9_]+$",
            RegexOptions.Compiled);

        /// <summary>
        /// Validate room name format.
        /// </summary>
        /// <returns>Null if valid, error message if invalid.</returns>
        public static string ValidateRoomName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "Room name cannot be empty";
            if (name.Length > 12)
                return "Room name must be 12 characters or less";
            if (!RoomNameRegex.IsMatch(name))
                return "Room name can only contain Chinese, English, digits, and underscores";
            return null;
        }

        /// <summary>
        /// Validate password format.
        /// </summary>
        /// <returns>Null if valid, error message if invalid.</returns>
        public static string ValidatePassword(string password)
        {
            if (password != null && password.Length > 8)
                return "Password must be 8 characters or less";
            return null;
        }

        /// <summary>
        /// Check if the game can start.
        /// can_start = (online_count >= min_players) AND (all_ready OR host_force)
        /// </summary>
        /// <param name="playerCount">Current online player count.</param>
        /// <param name="minPlayers">Minimum players required.</param>
        /// <param name="allReady">Whether all players are ready.</param>
        /// <param name="hostForce">Whether Host is force-starting.</param>
        /// <returns>True if game can start.</returns>
        public static bool CanStartGame(int playerCount, int minPlayers, bool allReady, bool hostForce)
        {
            if (playerCount < minPlayers) return false;
            return allReady || hostForce;
        }

        /// <summary>
        /// Check if countdown should be cancelled.
        /// should_cancel = (any_player_unready) OR (online_count < min_players) OR (host_cancel)
        /// </summary>
        public static bool ShouldCancelCountdown(int playerCount, int minPlayers, bool anyUnready, bool hostCancel)
        {
            if (hostCancel) return true;
            if (playerCount < minPlayers) return true;
            if (anyUnready) return true;
            return false;
        }
    }
}
