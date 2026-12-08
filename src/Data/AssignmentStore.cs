using System;
using System.Collections.Generic;
using System.IO;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace TrafficLightAssigner.Data
{
    [Serializable]
    internal sealed class Assignment
    {
        public float nodeX, nodeZ, propX, propZ, propRotY;
        public int phaseIndex = 0; // Used only by imported v1 assignments.
        public bool movement;
        public float nodeY, propY;
        public float3 laneStart, laneEnd;
        public int approach, exit, turn;
        public string propPrefab;
        public int laneNumber;

        [NonSerialized] internal Entity LiveProp;

        internal float3 NodePosition => new float3(nodeX, nodeY, nodeZ);
        internal float3 PropPosition => new float3(propX, propY, propZ);

        internal bool MatchesProp(float3 position, float yaw, string prefab)
        {
            if (movement && !string.Equals(propPrefab, prefab, StringComparison.Ordinal)) return false;
            float distance = movement ? math.distancesq(PropPosition, position)
                : math.distancesq(PropPosition.xz, position.xz);
            return distance <= 0.01f && Mathf.Abs(Mathf.DeltaAngle(propRotY, yaw)) <= 2f;
        }
    }

    [Serializable]
    internal sealed class AssignmentFile
    {
        public int version;
        public List<Assignment> assignments;
    }

    internal static class AssignmentStore
    {
        private const int Version = 2;
        private static string _folder;
        private static string _path;
        private static string _legacyPath;
        private static bool _propLocationsDirty;
        private static List<Assignment> _assignments = new List<Assignment>();

        internal static IReadOnlyList<Assignment> All => _assignments;
        internal static int Revision { get; private set; }
        internal static bool CanEdit { get; private set; }
        internal static bool WriteFailed { get; private set; }
        internal static bool CanImportLegacy { get; private set; }

        internal static void Initialize(string modId)
        {
            _folder = Path.Combine(Application.persistentDataPath, "ModsData", modId);
        }

        internal static void Load(Guid playthrough, string cityName)
        {
            Unload();
            if (playthrough == Guid.Empty) return;

            _path = Path.Combine(_folder, "playthroughs", playthrough.ToString("N") + ".json");
            try
            {
                if (File.Exists(_path)) _assignments = Read(_path, Version);
                string legacyName = cityName ?? string.Empty;
                foreach (char c in Path.GetInvalidFileNameChars()) legacyName = legacyName.Replace(c, '_');
                if (string.IsNullOrEmpty(legacyName)) legacyName = "default";
                _legacyPath = Path.Combine(_folder, legacyName + ".json");
                CanImportLegacy = !File.Exists(_path) && File.Exists(_legacyPath);
                CanEdit = true;
            }
            catch (Exception e)
            {
                Mod.Log.Error($"Failed to read assignments from {_path}: {e}");
            }
        }

        internal static void Unload()
        {
            _path = null;
            _legacyPath = null;
            _propLocationsDirty = false;
            _assignments = new List<Assignment>();
            CanEdit = false;
            CanImportLegacy = false;
            WriteFailed = false;
            Revision++;
        }

        internal static void Assign(Assignment assignment)
        {
            var next = new List<Assignment>(_assignments);
            next.RemoveAll(item => item.LiveProp == assignment.LiveProp || (item.LiveProp == Entity.Null
                && item.MatchesProp(assignment.PropPosition, assignment.propRotY, assignment.propPrefab)));
            next.Add(assignment);
            Commit(next);
        }

        internal static void TrackPropPosition(Assignment assignment, float3 position, float yaw)
        {
            if (math.distancesq(position, assignment.PropPosition) < 0.0001f
                && Mathf.Abs(Mathf.DeltaAngle(assignment.propRotY, yaw)) < 0.1f) return;

            assignment.propX = position.x;
            assignment.propY = position.y;
            assignment.propZ = position.z;
            assignment.propRotY = yaw;
            _propLocationsDirty = true;
        }

        internal static void FlushPropPositions()
        {
            if (_propLocationsDirty) Commit(_assignments, changeRevision: false);
        }

        internal static void RemoveAt(int index, int revision)
        {
            if (revision != Revision || index < 0 || index >= _assignments.Count) return;
            var next = new List<Assignment>(_assignments);
            next.RemoveAt(index);
            Commit(next);
        }

        internal static void Clear(int revision)
        {
            if (revision == Revision && _assignments.Count > 0) Commit(new List<Assignment>());
        }

        internal static void ImportLegacy()
        {
            if (!CanEdit || !CanImportLegacy) return;
            try
            {
                Commit(Read(_legacyPath, 1));
            }
            catch (Exception e)
            {
                WriteFailed = true;
                Mod.Log.Error($"Failed to import legacy assignments from {_legacyPath}: {e}");
            }
        }

        private static List<Assignment> Read(string path, int version)
        {
            var file = JsonUtility.FromJson<AssignmentFile>(File.ReadAllText(path));
            if (file?.version != version || file.assignments == null)
                throw new InvalidDataException("Unsupported or malformed assignment file.");

            var assignments = new List<Assignment>();
            foreach (Assignment item in file.assignments)
            {
                if (item == null) continue;
                if (version == 1) item.movement = false;
                if (!math.all(math.isfinite(item.NodePosition)) || !math.all(math.isfinite(item.PropPosition))
                    || !math.isfinite(item.propRotY)) continue;
                if (item.movement ? !math.all(math.isfinite(item.laneStart)) || !math.all(math.isfinite(item.laneEnd))
                    || string.IsNullOrEmpty(item.propPrefab) || item.approach < 0 || item.approach > 7
                    || item.exit < 0 || item.exit > 7 || item.turn < 0 || item.turn > 3
                    : item.phaseIndex < 0 || item.phaseIndex >= 16) continue;
                // The last entry wins for props assigned more than once by the beta.
                assignments.RemoveAll(previous => previous.MatchesProp(item.PropPosition, item.propRotY, item.propPrefab));
                assignments.Add(item);
            }

            return assignments;
        }

        private static void Commit(List<Assignment> next, bool changeRevision = true)
        {
            if (!CanEdit) return;
            string temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(temporary, JsonUtility.ToJson(new AssignmentFile
                {
                    version = Version,
                    assignments = next
                }, true));
                if (File.Exists(_path)) File.Replace(temporary, _path, null);
                else File.Move(temporary, _path);
                _assignments = next;
                CanImportLegacy = false;
                WriteFailed = false;
                _propLocationsDirty = false;
                if (changeRevision) Revision++;
            }
            catch (Exception e)
            {
                WriteFailed = true;
                Mod.Log.Error($"Failed to write assignments to {_path}: {e}");
            }
            finally
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
