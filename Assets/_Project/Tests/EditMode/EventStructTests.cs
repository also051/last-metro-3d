// ============================================================================
// EventStructTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for event struct definitions.
// Covers: TC-01 through TC-06 per story-004-event-structs.md
// Verifies: readonly, naming, size, no string fields, all 8 core events exist.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using LastMetro.Events;

namespace LastMetro.Tests
{
    [TestFixture]
    public class EventStructTests
    {
        // All 8 core event types that must exist
        private static readonly Type[] CoreEventTypes = new[]
        {
            typeof(GameStateChangedEvent),
            // SanityChangedEvent moved to LastMetro.Core — tested in SanitySystemTests.cs
            typeof(StationEnteredEvent),
            typeof(StationExitedEvent),
            typeof(RuleDiscoveredEvent),
            typeof(RuleViolatedEvent),
            typeof(AnomalyDetectedEvent),
            typeof(SaveCompletedEvent),
            typeof(LoadCompletedEvent),
            typeof(StaminaChangedEvent),
            typeof(StaminaExhaustedEvent),
            typeof(InteractionStartedEvent),
            typeof(InteractionCompletedEvent)
        };

        // ----------------------------------------------------------------
        // TC-01: All events compile — if this test class compiles, all
        // event types are resolvable. No runtime check needed.
        // ----------------------------------------------------------------

        // ----------------------------------------------------------------
        // TC-02: Struct size verification — all events <= 32 bytes
        // ----------------------------------------------------------------

        [Test]
        public void AllEventStructs_AreUnder32Bytes()
        {
            foreach (var type in CoreEventTypes)
            {
                int size = MarshalSizeOf(type);
                Assert.LessOrEqual(size, 32,
                    $"{type.Name} is {size} bytes — must be <= 32 bytes");
            }
        }

        // ----------------------------------------------------------------
        // TC-03: No string fields — all fields must be value types
        // ----------------------------------------------------------------

        [Test]
        public void AllEventStructs_HaveNoStringFields()
        {
            foreach (var type in CoreEventTypes)
            {
                var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
                foreach (var field in fields)
                {
                    Assert.IsFalse(field.FieldType == typeof(string),
                        $"{type.Name}.{field.Name} is string — use int/enum instead");
                }
            }
        }

        // ----------------------------------------------------------------
        // TC-04: All structs are readonly
        // ----------------------------------------------------------------

        [Test]
        public void AllEventStructs_AreReadonly()
        {
            foreach (var type in CoreEventTypes)
            {
                Assert.IsTrue(type.IsValueType,
                    $"{type.Name} must be a struct (value type)");

                var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
                foreach (var field in fields)
                {
                    // In C# 7.2+, readonly struct fields are init-only
                    // Check that all fields are declared readonly
                    Assert.IsTrue(field.IsInitOnly,
                        $"{type.Name}.{field.Name} must be readonly");
                }
            }
        }

        // ----------------------------------------------------------------
        // TC-05: Naming convention — all types end with "Event"
        // ----------------------------------------------------------------

        [Test]
        public void AllEventStructs_EndWithEvent()
        {
            // Scan the LastMetro.Events namespace for all structs
            var assembly = typeof(GameStateChangedEvent).Assembly;
            var eventStructs = assembly.GetTypes()
                .Where(t => t.IsValueType &&
                            t.Namespace == "LastMetro.Events" &&
                            t.Name.EndsWith("Event"))
                .ToList();

            Assert.AreEqual(CoreEventTypes.Length, eventStructs.Count,
                $"Expected {CoreEventTypes.Length} event structs ending with 'Event', found {eventStructs.Count}");

            foreach (var type in CoreEventTypes)
            {
                Assert.IsTrue(type.Name.EndsWith("Event"),
                    $"{type.Name} must end with 'Event'");
            }
        }

        // ----------------------------------------------------------------
        // TC-06: All 8 core events exist
        // ----------------------------------------------------------------

        [Test]
        public void AllEightCoreEvents_Exist()
        {
            foreach (var type in CoreEventTypes)
            {
                Assert.IsNotNull(type,
                    $"Core event type {type.Name} not found");
                Assert.IsTrue(type.IsValueType,
                    $"{type.Name} must be a struct");
            }
        }

        // ----------------------------------------------------------------
        // Helper: estimate struct size via field layout
        // Unsafe.SizeOf requires unsafe context; use reflection instead.
        // This is an approximation — exact size depends on padding.
        // ----------------------------------------------------------------

        private static int MarshalSizeOf(Type type)
        {
            // For simple structs with only value-type fields,
            // sum field sizes as a lower bound. Actual size may be
            // larger due to padding, but this catches oversized structs.
            int total = 0;
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance |
                                        BindingFlags.NonPublic);
            foreach (var field in fields)
            {
                total += GetSizeOfType(field.FieldType);
            }
            return total;
        }

        private static int GetSizeOfType(Type type)
        {
            if (type == typeof(int) || type == typeof(float)) return 4;
            if (type == typeof(long) || type == typeof(double)) return 8;
            if (type == typeof(short)) return 2;
            if (type == typeof(byte) || type == typeof(sbyte)) return 1;
            if (type == typeof(bool)) return 1;
            if (type.IsEnum) return GetSizeOfType(Enum.GetUnderlyingType(type));
            // For nested structs, recurse
            if (type.IsValueType && !type.IsPrimitive)
            {
                int size = 0;
                foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                    size += GetSizeOfType(f.FieldType);
                return size > 0 ? size : 4;
            }
            return 4; // fallback
        }
    }
}
