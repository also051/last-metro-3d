// ============================================================================
// GazeDetection.cs — Last Metro Entities
// ============================================================================
// Three-layer gaze detection system:
//   1. Distance check (≤ maxDist)
//   2. FOV cone check (dot product)
//   3. Raycast occlusion (walls, pillars block gaze)
//
// Pure C# logic — no Unity physics dependency.
// Uses RaycastProvider delegate for occlusion testing.
//
// GDD: design/gdd/entity-system.md
// ============================================================================

using UnityEngine;

namespace LastMetro.Entities
{
    /// <summary>
    /// Delegate for raycast occlusion testing.
    /// Returns true if the path from origin to target is blocked.
    /// </summary>
    /// <param name="origin">Ray origin (player camera).</param>
    /// <param name="target">Target position (entity).</param>
    /// <returns>True if path is blocked (entity NOT visible).</returns>
    public delegate bool RaycastProvider(Vector3 origin, Vector3 target);

    /// <summary>
    /// Gaze detection system. Determines if a viewer is looking at a target.
    /// Three-layer filter: distance → FOV cone → raycast occlusion.
    /// </summary>
    public static class GazeDetection
    {
        /// <summary>
        /// Check if the viewer is looking at the target position.
        /// </summary>
        /// <param name="viewerPos">Viewer position (camera).</param>
        /// <param name="viewerForward">Viewer forward direction.</param>
        /// <param name="targetPos">Target position (entity center).</param>
        /// <param name="fov">Field of view angle in degrees.</param>
        /// <param name="maxDistance">Maximum detection distance.</param>
        /// <param name="raycastProvider">Optional occlusion provider. Null = no occlusion check.</param>
        /// <returns>True if viewer is looking at target.</returns>
        public static bool IsLookingAt(
            Vector3 viewerPos,
            Vector3 viewerForward,
            Vector3 targetPos,
            float fov,
            float maxDistance,
            RaycastProvider raycastProvider = null)
        {
            // Layer 1: Distance check
            Vector3 toTarget = targetPos - viewerPos;
            float distance = toTarget.magnitude;
            if (distance > maxDistance || distance < 0.01f)
                return false;

            // Layer 2: FOV cone check (dot product)
            // cos(halfFOV) — if dot product is less, target is outside FOV
            float halfFOV = fov * 0.5f;
            float cosHalfFOV = Mathf.Cos(halfFOV * Mathf.Deg2Rad);
            Vector3 dirToTarget = toTarget.normalized;
            float dot = Vector3.Dot(viewerForward, dirToTarget);
            if (dot < cosHalfFOV)
                return false;

            // Layer 3: Raycast occlusion (optional)
            if (raycastProvider != null)
            {
                if (raycastProvider(viewerPos, targetPos))
                    return false; // Path blocked
            }

            return true;
        }

        /// <summary>
        /// Get the cosine of the half-angle for a given FOV.
        /// Useful for pre-computing the threshold.
        /// </summary>
        public static float GetCosHalfFOV(float fovDegrees)
        {
            return Mathf.Cos(fovDegrees * 0.5f * Mathf.Deg2Rad);
        }

        /// <summary>
        /// Check if a direction is within the FOV cone.
        /// </summary>
        /// <param name="forward">Viewer forward direction.</param>
        /// <param name="toTarget">Direction to target (normalized).</param>
        /// <param name="cosHalfFOV">Pre-computed cos(halfFOV).</param>
        /// <returns>True if direction is within the cone.</returns>
        public static bool IsInFOVCone(Vector3 forward, Vector3 toTarget, float cosHalfFOV)
        {
            return Vector3.Dot(forward, toTarget) >= cosHalfFOV;
        }
    }
}
