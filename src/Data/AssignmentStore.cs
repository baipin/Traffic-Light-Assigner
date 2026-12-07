using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TrafficLightAssigner.Data
{
    /// <summary>
    /// One assignment: a traffic light prop shows the state of one signal phase
    /// of one intersection. Stored by world position, never by entity index,
    /// because entity indices are not stable across loads.
    /// </summary>
    [Serializable]
    public sealed class Assignment
    {
        public float nodeX, nodeZ;   // intersection position
        public int phaseIndex;       // which signal phase to mirror
        public float propX, propZ;   // traffic light prop position
        public float propRotY;       // prop rotation (degrees around Y)
    }

    [Serializable]
    internal sealed class AssignmentFile
    {
        public int version = 1;
        public List<Assignment> assignments = new List<Assignment>();
    }

    /// <summary>
    /// Stores assignments in a file owned by this mod, under the user data folder.
    /// Removing the mod leaves the save untouched: no data is written into the save.
    /// </summary>
    public static class AssignmentStore
    {
        private static string _folder;
        private static string _cityKey;
        private static AssignmentFile _data = new AssignmentFile();
        private static bool _dirty;

        public static IReadOnlyList<Assignment> All => _data.assignments;

        public static void Initialize(string modId)
        {
            _folder = Path.Combine(
                Application.persistentDataPath, "ModsData", modId);
            Directory.CreateDirectory(_folder);
        }

        /// <summary>Call when a city is loaded. Each city gets its own file.</summary>
        public static void LoadCity(string cityName)
        {
            Flush();
            _cityKey = Sanitize(cityName);
            _data = new AssignmentFile();
            string path = FilePath();
            if (path == null || !File.Exists(path)) return;

            try
            {
                _data = JsonUtility.FromJson<AssignmentFile>(File.ReadAllText(path)) ?? new AssignmentFile();
                _data.assignments ??= new List<Assignment>();
            }
            catch (Exception e)
            {
                Mod.Log.Error($"Failed to read assignments: {e}");
                _data = new AssignmentFile();
            }
        }

        public static void Add(Assignment a)
        {
            _data.assignments.Add(a);
            _dirty = true;
        }

        public static void Clear()
        {
            _data.assignments.Clear();
            _dirty = true;
        }

        public static void RemoveAt(int index)
        {
            if (index < 0 || index >= _data.assignments.Count) return;
            _data.assignments.RemoveAt(index);
            _dirty = true;
        }

        public static void Flush()
        {
            string path = FilePath();
            if (!_dirty || path == null) return;
            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(_data, true));
                _dirty = false;
            }
            catch (Exception e)
            {
                Mod.Log.Error($"Failed to write assignments: {e}");
            }
        }

        private static string FilePath()
        {
            if (_folder == null || _cityKey == null) return null;
            return Path.Combine(_folder, _cityKey + ".json");
        }

        private static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return string.IsNullOrEmpty(name) ? "default" : name;
        }
    }
}
