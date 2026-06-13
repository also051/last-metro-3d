// ============================================================================
// GazeDetectionTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for GazeDetection three-layer gaze system.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using UnityEngine;
using LastMetro.Entities;

namespace LastMetro.Tests
{
    [TestFixture]
    public class GazeDetectionTests
    {
        // ----------------------------------------------------------------
        // TC-01: Looking directly at target → true
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_DirectLine_ReturnsTrue()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            var targetPos = new Vector3(0, 0, 10); // 10m ahead

            bool result = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f);

            Assert.IsTrue(result);
        }

        // ----------------------------------------------------------------
        // TC-02: Target outside FOV → false
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_OutsideFOV_ReturnsFalse()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            var targetPos = new Vector3(10, 0, 0); // 90° to the right

            bool result = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f);

            Assert.IsFalse(result, "Target at 90° should be outside 60° FOV");
        }

        // ----------------------------------------------------------------
        // TC-03: Target just inside FOV → true
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_JustInsideFOV_ReturnsTrue()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            // 25° off-center (inside 30° half-FOV)
            var targetPos = new Vector3(Mathf.Sin(25f * Mathf.Deg2Rad) * 10, 0,
                                         Mathf.Cos(25f * Mathf.Deg2Rad) * 10);

            bool result = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f);

            Assert.IsTrue(result, "Target at 25° should be inside 60° FOV");
        }

        // ----------------------------------------------------------------
        // TC-04: Target just outside FOV → false
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_JustOutsideFOV_ReturnsFalse()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            // 35° off-center (outside 30° half-FOV)
            var targetPos = new Vector3(Mathf.Sin(35f * Mathf.Deg2Rad) * 10, 0,
                                         Mathf.Cos(35f * Mathf.Deg2Rad) * 10);

            bool result = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f);

            Assert.IsFalse(result, "Target at 35° should be outside 60° FOV");
        }

        // ----------------------------------------------------------------
        // TC-05: Target beyond max distance → false
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_BeyondMaxDistance_ReturnsFalse()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            var targetPos = new Vector3(0, 0, 50); // 50m, max is 30m

            bool result = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f);

            Assert.IsFalse(result);
        }

        // ----------------------------------------------------------------
        // TC-06: Target at exact max distance → true
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_AtMaxDistance_ReturnsTrue()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            var targetPos = new Vector3(0, 0, 30); // Exactly 30m

            bool result = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f);

            Assert.IsTrue(result);
        }

        // ----------------------------------------------------------------
        // TC-07: Raycast blocks → false
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_BlockedByWall_ReturnsFalse()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            var targetPos = new Vector3(0, 0, 10);

            // Raycast provider that always says "blocked"
            RaycastProvider blocked = (origin, target) => true;

            bool result = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f, blocked);

            Assert.IsFalse(result, "Blocked raycast should return false");
        }

        // ----------------------------------------------------------------
        // TC-08: Raycast clear → true
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_NotBlocked_ReturnsTrue()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            var targetPos = new Vector3(0, 0, 10);

            RaycastProvider clear = (origin, target) => false;

            bool result = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f, clear);

            Assert.IsTrue(result);
        }

        // ----------------------------------------------------------------
        // TC-09: Crouching reduces FOV
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_CrouchingReducedFOV_TargetOutside()
        {
            var viewerPos = Vector3.zero;
            var viewerForward = Vector3.forward;
            // 25° off-center — inside 60° FOV but outside 40° FOV
            var targetPos = new Vector3(Mathf.Sin(25f * Mathf.Deg2Rad) * 10, 0,
                                         Mathf.Cos(25f * Mathf.Deg2Rad) * 10);

            // Standing: visible
            bool standing = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 60f, 30f);
            Assert.IsTrue(standing, "Should see at 25° with 60° FOV");

            // Crouching (40° FOV): not visible
            bool crouching = GazeDetection.IsLookingAt(
                viewerPos, viewerForward, targetPos, 40f, 30f);
            Assert.IsFalse(crouching, "Should NOT see at 25° with 40° FOV");
        }

        // ----------------------------------------------------------------
        // TC-10: GetCosHalfFOV
        // ----------------------------------------------------------------

        [Test]
        public void GetCosHalfFOV_60Degrees()
        {
            // cos(30°) ≈ 0.866
            float result = GazeDetection.GetCosHalfFOV(60f);
            Assert.AreEqual(0.866f, result, 0.01f);
        }

        [Test]
        public void GetCosHalfFOV_180Degrees()
        {
            // cos(90°) = 0
            float result = GazeDetection.GetCosHalfFOV(180f);
            Assert.AreEqual(0f, result, 0.001f);
        }

        // ----------------------------------------------------------------
        // TC-11: IsInFOVCone helper
        // ----------------------------------------------------------------

        [Test]
        public void IsInFOVCone_DirectAhead_ReturnsTrue()
        {
            float cosHalfFOV = GazeDetection.GetCosHalfFOV(60f);
            bool result = GazeDetection.IsInFOVCone(Vector3.forward, Vector3.forward, cosHalfFOV);
            Assert.IsTrue(result);
        }

        [Test]
        public void IsInFOVCone_90Degrees_ReturnsFalse()
        {
            float cosHalfFOV = GazeDetection.GetCosHalfFOV(60f);
            bool result = GazeDetection.IsInFOVCone(Vector3.forward, Vector3.right, cosHalfFOV);
            Assert.IsFalse(result);
        }

        // ----------------------------------------------------------------
        // TC-12: Zero distance → false (degenerate case)
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_ZeroDistance_ReturnsFalse()
        {
            bool result = GazeDetection.IsLookingAt(
                Vector3.zero, Vector3.forward, Vector3.zero, 60f, 30f);

            Assert.IsFalse(result, "Zero distance should return false");
        }

        // ----------------------------------------------------------------
        // TC-13: Behind viewer → false
        // ----------------------------------------------------------------

        [Test]
        public void IsLookingAt_BehindViewer_ReturnsFalse()
        {
            bool result = GazeDetection.IsLookingAt(
                Vector3.zero, Vector3.forward, new Vector3(0, 0, -10), 60f, 30f);

            Assert.IsFalse(result, "Target behind viewer should return false");
        }
    }
}
