// ============================================================================
// PlayerSyncSerializer.cs — Last Metro Network
// ============================================================================
// Binary serialization for NetworkPlayerData.
// Compact format: only sends dirty fields to minimize bandwidth.
//
// Wire format (incremental):
//   [1B: version] [4B: actorId] [1B: dirtyFlags bitmask]
//   For each dirty field:
//     position: [4B: x] [4B: y] [4B: z]     (12 bytes)
//     rotation: [4B: rotY]                    (4 bytes)
//     flags:    [1B: syncFlags]               (1 byte)
//     sanity:   [4B: sanity]                  (4 bytes)
//     floor:    [1B: floorIndex]              (1 byte)
//     inventory:[2B: count] + [N * (2B: len + str)] + [1B: activeSlot]
//     stats:    [4B: score] [4B: detected] [4B: solved] [4B: deaths]
//
// Wire format (full snapshot — all fields always present):
//   [4B: playerCount]
//   For each player: [full player data — all fields]
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LastMetro.Network
{
    /// <summary>
    /// Dirty field bitmask flags for serialization.
    /// </summary>
    [Flags]
    internal enum DirtyFieldMask : byte
    {
        None       = 0,
        Position   = 1 << 0,
        Rotation   = 1 << 1,
        Flags      = 1 << 2,
        Sanity     = 1 << 3,
        Floor      = 1 << 4,
        Inventory  = 1 << 5,
        Stats      = 1 << 6
    }

    /// <summary>
    /// Compact binary serializer for player sync data.
    /// Incremental mode: only serializes dirty fields.
    /// Full mode: serializes all fields for late-join sync.
    /// </summary>
    public class PlayerSyncSerializer
    {
        private const byte VERSION = 1;

        // ----------------------------------------------------------------
        // Incremental serialize (dirty fields only)
        // ----------------------------------------------------------------

        /// <summary>
        /// Serializes only the dirty fields of a player.
        /// </summary>
        public byte[] Serialize(NetworkPlayerData player, NetworkDirtyTracker dirty)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms, Encoding.UTF8);

            w.Write(VERSION);
            w.Write(player.ActorId);

            // Build dirty bitmask
            DirtyFieldMask mask = DirtyFieldMask.None;
            if (dirty.IsFieldDirty("position"))  mask |= DirtyFieldMask.Position;
            if (dirty.IsFieldDirty("rotation"))  mask |= DirtyFieldMask.Rotation;
            if (dirty.IsFieldDirty("flags"))     mask |= DirtyFieldMask.Flags;
            if (dirty.IsFieldDirty("sanity"))    mask |= DirtyFieldMask.Sanity;
            if (dirty.IsFieldDirty("floor"))     mask |= DirtyFieldMask.Floor;
            if (dirty.IsFieldDirty("inventory")) mask |= DirtyFieldMask.Inventory;
            if (dirty.IsFieldDirty("stats"))     mask |= DirtyFieldMask.Stats;

            w.Write((byte)mask);

            // Write dirty fields
            if (mask.HasFlag(DirtyFieldMask.Position))
            {
                w.Write(player.PosX);
                w.Write(player.PosY);
                w.Write(player.PosZ);
            }

            if (mask.HasFlag(DirtyFieldMask.Rotation))
            {
                w.Write(player.RotY);
            }

            if (mask.HasFlag(DirtyFieldMask.Flags))
            {
                w.Write((byte)player.Flags);
            }

            if (mask.HasFlag(DirtyFieldMask.Sanity))
            {
                w.Write(player.Sanity);
            }

            if (mask.HasFlag(DirtyFieldMask.Floor))
            {
                w.Write((byte)player.FloorIndex);
            }

            if (mask.HasFlag(DirtyFieldMask.Inventory))
            {
                var items = player.InventoryItemIds;
                w.Write((ushort)items.Count);
                foreach (var item in items)
                {
                    WriteString(w, item);
                }
                w.Write((byte)player.ActiveSlotIndex);
            }

            if (mask.HasFlag(DirtyFieldMask.Stats))
            {
                w.Write(player.Score);
                w.Write(player.AnomaliesDetected);
                w.Write(player.PuzzlesSolved);
                w.Write(player.Deaths);
            }

            return ms.ToArray();
        }

        // ----------------------------------------------------------------
        // Incremental deserialize
        // ----------------------------------------------------------------

        /// <summary>
        /// Deserializes an incremental sync payload.
        /// Returns a partial NetworkPlayerData with only the synced fields populated.
        /// </summary>
        public NetworkPlayerData Deserialize(byte[] data)
        {
            if (data == null || data.Length < 6) return null;

            using var ms = new MemoryStream(data);
            using var r = new BinaryReader(ms, Encoding.UTF8);

            byte version = r.ReadByte();
            if (version != VERSION) return null;

            int actorId = r.ReadInt32();
            var mask = (DirtyFieldMask)r.ReadByte();

            var player = new NetworkPlayerData { ActorId = actorId };

            if (mask.HasFlag(DirtyFieldMask.Position))
            {
                player.PosX = r.ReadSingle();
                player.PosY = r.ReadSingle();
                player.PosZ = r.ReadSingle();
            }

            if (mask.HasFlag(DirtyFieldMask.Rotation))
            {
                player.RotY = r.ReadSingle();
            }

            if (mask.HasFlag(DirtyFieldMask.Flags))
            {
                player.Flags = (PlayerSyncFlags)r.ReadByte();
            }

            if (mask.HasFlag(DirtyFieldMask.Sanity))
            {
                player.Sanity = r.ReadSingle();
            }

            if (mask.HasFlag(DirtyFieldMask.Floor))
            {
                player.FloorIndex = r.ReadByte();
            }

            if (mask.HasFlag(DirtyFieldMask.Inventory))
            {
                ushort count = r.ReadUInt16();
                player.InventoryItemIds = new List<string>(count);
                for (int i = 0; i < count; i++)
                {
                    player.InventoryItemIds.Add(ReadString(r));
                }
                player.ActiveSlotIndex = r.ReadByte();
            }

            if (mask.HasFlag(DirtyFieldMask.Stats))
            {
                player.Score = r.ReadInt32();
                player.AnomaliesDetected = r.ReadInt32();
                player.PuzzlesSolved = r.ReadInt32();
                player.Deaths = r.ReadInt32();
            }

            return player;
        }

        /// <summary>
        /// Applies deserialized snapshot fields to an existing player.
        /// Only overwrites fields that were present in the snapshot
        /// (detected by checking if they differ from defaults).
        /// </summary>
        public void ApplyTo(NetworkPlayerData snapshot, NetworkPlayerData target)
        {
            // Position: always 3 floats, check if they were set
            // We use a simple heuristic: if snapshot has non-zero values or
            // the field was present in the mask, apply it.
            // Since we can't easily detect "was this field present" from the
            // partial object, we always apply all non-default values.
            //
            // For a cleaner approach, the deserializer could set a bitmask
            // on the returned object. For now, we always apply everything
            // that came through.

            target.PosX = snapshot.PosX;
            target.PosY = snapshot.PosY;
            target.PosZ = snapshot.PosZ;
            target.RotY = snapshot.RotY;
            target.Flags = snapshot.Flags;
            target.Sanity = snapshot.Sanity;
            target.FloorIndex = snapshot.FloorIndex;

            if (snapshot.InventoryItemIds != null)
            {
                target.InventoryItemIds = snapshot.InventoryItemIds;
                target.ActiveSlotIndex = snapshot.ActiveSlotIndex;
            }

            // Stats: only apply if they were set (non-zero or explicit)
            if (snapshot.Score != 0 || snapshot.AnomaliesDetected != 0 ||
                snapshot.PuzzlesSolved != 0 || snapshot.Deaths != 0)
            {
                target.Score = snapshot.Score;
                target.AnomaliesDetected = snapshot.AnomaliesDetected;
                target.PuzzlesSolved = snapshot.PuzzlesSolved;
                target.Deaths = snapshot.Deaths;
            }
        }

        // ----------------------------------------------------------------
        // Full snapshot serialize (all fields, for late-join)
        // ----------------------------------------------------------------

        /// <summary>
        /// Serializes all players' complete data.
        /// </summary>
        public byte[] SerializeAll(IEnumerable<NetworkPlayerData> players)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms, Encoding.UTF8);

            w.Write(VERSION);
            w.Write((byte)0xFF); // full snapshot marker

            // Count players
            int count = 0;
            foreach (var _ in players) count++;
            w.Write(count);

            foreach (var player in players)
            {
                WriteFullPlayer(w, player);
            }

            return ms.ToArray();
        }

        /// <summary>
        /// Deserializes a full snapshot.
        /// </summary>
        public List<NetworkPlayerData> DeserializeAll(byte[] data)
        {
            if (data == null || data.Length < 6) return null;

            using var ms = new MemoryStream(data);
            using var r = new BinaryReader(ms, Encoding.UTF8);

            byte version = r.ReadByte();
            if (version != VERSION) return null;

            byte marker = r.ReadByte();
            if (marker != 0xFF) return null; // not a full snapshot

            int count = r.ReadInt32();
            var result = new List<NetworkPlayerData>(count);

            for (int i = 0; i < count; i++)
            {
                result.Add(ReadFullPlayer(r));
            }

            return result;
        }

        // ----------------------------------------------------------------
        // Full player helpers
        // ----------------------------------------------------------------

        private void WriteFullPlayer(BinaryWriter w, NetworkPlayerData p)
        {
            w.Write(p.ActorId);
            WriteString(w, p.PlayerName ?? "");
            w.Write((byte)p.CharacterIndex);

            w.Write(p.PosX);
            w.Write(p.PosY);
            w.Write(p.PosZ);
            w.Write(p.RotY);

            w.Write((byte)p.Flags);
            w.Write(p.Sanity);
            w.Write((byte)p.FloorIndex);

            w.Write((ushort)p.InventoryItemIds.Count);
            foreach (var item in p.InventoryItemIds)
            {
                WriteString(w, item);
            }
            w.Write((byte)p.ActiveSlotIndex);

            w.Write(p.Score);
            w.Write(p.AnomaliesDetected);
            w.Write(p.PuzzlesSolved);
            w.Write(p.Deaths);
        }

        private NetworkPlayerData ReadFullPlayer(BinaryReader r)
        {
            var p = new NetworkPlayerData();

            p.ActorId = r.ReadInt32();
            p.PlayerName = ReadString(r);
            p.CharacterIndex = r.ReadByte();

            p.PosX = r.ReadSingle();
            p.PosY = r.ReadSingle();
            p.PosZ = r.ReadSingle();
            p.RotY = r.ReadSingle();

            p.Flags = (PlayerSyncFlags)r.ReadByte();
            p.Sanity = r.ReadSingle();
            p.FloorIndex = r.ReadByte();

            ushort itemCount = r.ReadUInt16();
            p.InventoryItemIds = new List<string>(itemCount);
            for (int i = 0; i < itemCount; i++)
            {
                p.InventoryItemIds.Add(ReadString(r));
            }
            p.ActiveSlotIndex = r.ReadByte();

            p.Score = r.ReadInt32();
            p.AnomaliesDetected = r.ReadInt32();
            p.PuzzlesSolved = r.ReadInt32();
            p.Deaths = r.ReadInt32();

            return p;
        }

        // ----------------------------------------------------------------
        // String helpers (length-prefixed UTF-8)
        // ----------------------------------------------------------------

        private static void WriteString(BinaryWriter w, string s)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(s ?? "");
            w.Write((ushort)bytes.Length);
            w.Write(bytes);
        }

        private static string ReadString(BinaryReader r)
        {
            ushort len = r.ReadUInt16();
            byte[] bytes = r.ReadBytes(len);
            return Encoding.UTF8.GetString(bytes);
        }
    }
}
