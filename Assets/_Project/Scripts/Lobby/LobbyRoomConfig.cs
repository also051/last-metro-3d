// ============================================================================
// LobbyRoomConfig.cs — Last Metro Lobby
// ============================================================================
// Lobby room configuration ScriptableObject.
// Contains all parameters for room creation.
//
// GDD: design/gdd/lobby-system.md
// ============================================================================

using UnityEngine;

namespace LastMetro.Lobby
{
    /// <summary>
    /// Room configuration for lobby creation.
    /// Create via Assets menu: LastMetro > LobbyRoomConfig.
    /// </summary>
    [CreateAssetMenu(menuName = "LastMetro/LobbyRoomConfig")]
    public class LobbyRoomConfig : ScriptableObject
    {
        [Header("Room Info")]
        [Tooltip("Room name (Chinese/English/digits/underscore, max 12 chars)")]
        [SerializeField] private string _roomName = "";

        [Tooltip("Room password (empty = no password, max 8 chars)")]
        [SerializeField] private string _password = "";

        [Header("Player Settings")]
        [Tooltip("Maximum players in room")]
        [Range(1, 4)]
        [SerializeField] private byte _maxPlayers = 4;

        [Tooltip("Minimum players to start game")]
        [Range(1, 4)]
        [SerializeField] private byte _minPlayersToStart = 2;

        [Header("Room Visibility")]
        [Tooltip("Whether room appears in room list")]
        [SerializeField] private bool _isVisible = false;

        [Header("Countdown")]
        [Tooltip("Departure countdown duration in seconds")]
        [Range(3f, 30f)]
        [SerializeField] private float _lobbyCountdown = 5f;

        // ================================================================
        // Properties
        // ================================================================

        public string RoomName
        {
            get => _roomName;
            set => _roomName = value;
        }

        public string Password
        {
            get => _password;
            set => _password = value;
        }

        public byte MaxPlayers
        {
            get => _maxPlayers;
            set => _maxPlayers = value;
        }

        public byte MinPlayersToStart
        {
            get => _minPlayersToStart;
            set => _minPlayersToStart = value;
        }

        public bool IsVisible
        {
            get => _isVisible;
            set => _isVisible = value;
        }

        public float LobbyCountdown
        {
            get => _lobbyCountdown;
            set => _lobbyCountdown = Mathf.Clamp(value, 3f, 30f);
        }

        /// <summary>Whether the room has a password.</summary>
        public bool HasPassword => !string.IsNullOrEmpty(_password);

        // ================================================================
        // Validation
        // ================================================================

        /// <summary>
        /// Validate room name: Chinese/English/digits/underscore, 1-12 chars.
        /// </summary>
        public static bool IsValidRoomName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (name.Length > 12) return false;

            foreach (char c in name)
            {
                if (!IsValidRoomNameChar(c)) return false;
            }
            return true;
        }

        /// <summary>
        /// Validate password: max 8 chars, any character allowed.
        /// </summary>
        public static bool IsValidPassword(string password)
        {
            return password == null || password.Length <= 8;
        }

        private static bool IsValidRoomNameChar(char c)
        {
            // Chinese characters (CJK Unified Ideographs)
            if (c >= '一' && c <= '鿿') return true;
            // English letters
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) return true;
            // Digits
            if (c >= '0' && c <= '9') return true;
            // Underscore
            if (c == '_') return true;
            return false;
        }
    }
}
