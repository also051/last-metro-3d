// ============================================================================
// MockSaveAdapter.cs — Last Metro Tests
// ============================================================================
// In-memory mock implementation of ISaveAdapter for EditMode tests.
// ============================================================================

using System.Collections.Generic;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode.SaveTests
{
    /// <summary>
    /// In-memory save adapter for testing.
    /// </summary>
    public class MockSaveAdapter : ISaveAdapter
    {
        public Dictionary<string, string> Store = new Dictionary<string, string>();
        public int SaveCount;
        public int LoadCount;
        public int DeleteCount;

        public void Save(string key, string value)
        {
            Store[key] = value;
            SaveCount++;
        }

        public string Load(string key)
        {
            LoadCount++;
            return Store.TryGetValue(key, out string value) ? value : null;
        }

        public bool HasKey(string key)
        {
            return Store.ContainsKey(key);
        }

        public void Delete(string key)
        {
            Store.Remove(key);
            DeleteCount++;
        }

        public void DeleteAll()
        {
            Store.Clear();
            DeleteCount++;
        }

        public void Reset()
        {
            Store.Clear();
            SaveCount = 0;
            LoadCount = 0;
            DeleteCount = 0;
        }
    }
}
