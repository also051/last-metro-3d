// ============================================================================
// LobbyValidatorTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for LobbyValidator (room name, password, CanStart, ShouldCancel).
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using LastMetro.Lobby;

namespace LastMetro.Tests
{
    [TestFixture]
    public class LobbyValidatorTests
    {
        // ----------------------------------------------------------------
        // Room Name Validation
        // ----------------------------------------------------------------

        [Test]
        public void ValidateRoomName_Chinese_ReturnsNull()
        {
            Assert.IsNull(LobbyValidator.ValidateRoomName("地铁_7B"));
        }

        [Test]
        public void ValidateRoomName_English_ReturnsNull()
        {
            Assert.IsNull(LobbyValidator.ValidateRoomName("Room1"));
        }

        [Test]
        public void ValidateRoomName_Digits_ReturnsNull()
        {
            Assert.IsNull(LobbyValidator.ValidateRoomName("12345"));
        }

        [Test]
        public void ValidateRoomName_Underscore_ReturnsNull()
        {
            Assert.IsNull(LobbyValidator.ValidateRoomName("Test_Room"));
        }

        [Test]
        public void ValidateRoomName_Empty_ReturnsError()
        {
            Assert.IsNotNull(LobbyValidator.ValidateRoomName(""));
        }

        [Test]
        public void ValidateRoomName_Null_ReturnsError()
        {
            Assert.IsNotNull(LobbyValidator.ValidateRoomName(null));
        }

        [Test]
        public void ValidateRoomName_Spaces_ReturnsError()
        {
            Assert.IsNotNull(LobbyValidator.ValidateRoomName("Room With Spaces"));
        }

        [Test]
        public void ValidateRoomName_SpecialChars_ReturnsError()
        {
            Assert.IsNotNull(LobbyValidator.ValidateRoomName("Room@#$"));
        }

        [Test]
        public void ValidateRoomName_TooLong_ReturnsError()
        {
            Assert.IsNotNull(LobbyValidator.ValidateRoomName("1234567890123")); // 13 chars
        }

        [Test]
        public void ValidateRoomName_MaxLength_ReturnsNull()
        {
            Assert.IsNull(LobbyValidator.ValidateRoomName("123456789012")); // 12 chars
        }

        // ----------------------------------------------------------------
        // Password Validation
        // ----------------------------------------------------------------

        [Test]
        public void ValidatePassword_Empty_ReturnsNull()
        {
            Assert.IsNull(LobbyValidator.ValidatePassword(""));
        }

        [Test]
        public void ValidatePassword_Null_ReturnsNull()
        {
            Assert.IsNull(LobbyValidator.ValidatePassword(null));
        }

        [Test]
        public void ValidatePassword_MaxLength_ReturnsNull()
        {
            Assert.IsNull(LobbyValidator.ValidatePassword("12345678")); // 8 chars
        }

        [Test]
        public void ValidatePassword_TooLong_ReturnsError()
        {
            Assert.IsNotNull(LobbyValidator.ValidatePassword("123456789")); // 9 chars
        }

        // ----------------------------------------------------------------
        // CanStartGame
        // ----------------------------------------------------------------

        [Test]
        public void CanStartGame_AllReady_ReturnsTrue()
        {
            Assert.IsTrue(LobbyValidator.CanStartGame(4, 2, true, false));
        }

        [Test]
        public void CanStartGame_HostForce_ReturnsTrue()
        {
            Assert.IsTrue(LobbyValidator.CanStartGame(4, 2, false, true));
        }

        [Test]
        public void CanStartGame_NotEnoughPlayers_ReturnsFalse()
        {
            Assert.IsFalse(LobbyValidator.CanStartGame(1, 2, true, false));
        }

        [Test]
        public void CanStartGame_NotReadyNotForce_ReturnsFalse()
        {
            Assert.IsFalse(LobbyValidator.CanStartGame(4, 2, false, false));
        }

        [Test]
        public void CanStartGame_ExactlyMinPlayers_ReturnsTrue()
        {
            Assert.IsTrue(LobbyValidator.CanStartGame(2, 2, true, false));
        }

        // ----------------------------------------------------------------
        // ShouldCancelCountdown
        // ----------------------------------------------------------------

        [Test]
        public void ShouldCancel_HostCancel_ReturnsTrue()
        {
            Assert.IsTrue(LobbyValidator.ShouldCancelCountdown(4, 2, false, true));
        }

        [Test]
        public void ShouldCancel_BelowMinPlayers_ReturnsTrue()
        {
            Assert.IsTrue(LobbyValidator.ShouldCancelCountdown(1, 2, false, false));
        }

        [Test]
        public void ShouldCancel_PlayerUnready_ReturnsTrue()
        {
            Assert.IsTrue(LobbyValidator.ShouldCancelCountdown(4, 2, true, false));
        }

        [Test]
        public void ShouldCancel_AllConditionsMet_ReturnsFalse()
        {
            Assert.IsFalse(LobbyValidator.ShouldCancelCountdown(4, 2, false, false));
        }
    }
}
