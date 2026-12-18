using System;
using System.Collections.Generic;
using System.IO;
using TrafficLightAssigner.Tools;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace TrafficLightAssigner.Data
{
    [Serializable]
    internal sealed class Assignment
    {
        // Legacy JSON fields, read by JsonUtility for coordinate-based migration.
        public float nodeX = 0, nodeZ = 0, propX = 0, propZ = 0, propRotY = 0;
        public int phaseIndex = 0; // Used only by imported v1 assignments.
        public bool movement;
        public float nodeY = 0, propY = 0;
        public float3 laneStart = default, laneEnd = default;
        public int approach, exit, turn;
        public string propPrefab = null;
        public int laneNumber;

        public bool entityBound;
        [NonSerialized] internal Entity Node, Lane, Prop;
        [NonSerialized] internal bool NeedsLaneDescription;

        internal bool IsCrosswalk => movement && turn == LaneMovement.Crosswalk;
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
        public int version = 0;
        public List<Assignment> assignments = null;
    }

    internal static class AssignmentStore
    {
        private const int Version = 2;
        private static string _legacyPath;
        private static bool _hasSavedData;
        private static List<Assignment> _assignments = new List<Assignment>();

        internal static IReadOnlyList<Assignment> All => _assignments;
        internal static int Revision { get; private set; }
        internal static bool CanEdit { get; private set; }
        internal static bool ImportFailed { get; private set; }
        internal static bool CanImportLegacy => CanEdit && !_hasSavedData && _legacyPath != null;

        internal static void OpenCity(Guid playthrough, string cityName)
        {
            CanEdit = true;
            if (_hasSavedData) return;

            string folder = Path.Combine(Application.persistentDataPath, "ModsData", Mod.ModId);
            string playthroughFile = playthrough == Guid.Empty ? null
                : Path.Combine(folder, "playthroughs", playthrough.ToString("N") + ".json");
            if (File.Exists(playthroughFile))
            {
                _legacyPath = playthroughFile;
                return;
            }

            string legacyName = cityName ?? string.Empty;
            foreach (char c in Path.GetInvalidFileNameChars()) legacyName = legacyName.Replace(c, '_');
            if (string.IsNullOrEmpty(legacyName)) legacyName = "default";
            string cityFile = Path.Combine(folder, legacyName + ".json");
            if (File.Exists(cityFile)) _legacyPath = cityFile;
        }

        internal static void Unload()
        {
            _legacyPath = null;
            _hasSavedData = false;
            _assignments = new List<Assignment>();
            CanEdit = false;
            ImportFailed = false;
            Revision++;
        }

        internal static void Assign(Assignment assignment)
        {
            if (!CanEdit) return;
            _assignments.RemoveAll(item => item.Prop == assignment.Prop);
            _assignments.Add(assignment);
            MarkUpdated();
        }

        internal static void RemoveAt(int index, int revision, Entity node)
        {
            if (!CanEdit || revision != Revision || index < 0 || index >= _assignments.Count
                || node == Entity.Null || _assignments[index].Node != node) return;
            _assignments.RemoveAt(index);
            MarkUpdated();
        }

        internal static void ClearCurrentSave()
        {
            if (!CanEdit) return;
            _assignments.Clear();
            MarkUpdated();
        }

        internal static void ImportLegacy()
        {
            if (!CanImportLegacy) return;
            try
            {
                _assignments = Read(File.ReadAllText(_legacyPath));
                MarkUpdated();
            }
            catch (Exception e)
            {
                ImportFailed = true;
                Mod.Log.Warn($"Failed to import old assignments from {_legacyPath}: {e}");
            }
        }

        private static void MarkUpdated()
        {
            _hasSavedData = true;
            ImportFailed = false;
            Revision++;
        }

        internal static void ReplaceFromSave(List<Assignment> assignments)
        {
            Unload();
            _hasSavedData = true;
            _assignments = assignments;
        }

        internal static IReadOnlyList<Assignment> Deserialize(string data, bool withEntityReferences = false)
        {
            Unload();
            _hasSavedData = true;
            try
            {
                if (!string.IsNullOrEmpty(data)) _assignments = Read(data, withEntityReferences);
            }
            catch (Exception e)
            {
                Mod.Log.Warn($"Could not read the saved traffic light assignments: {e}");
            }
            return _assignments;
        }

        internal static void RemoveInvalidRecords() => _assignments.RemoveAll(item => item == null);

        private static List<Assignment> Read(string data, bool withEntityReferences = false)
        {
            var file = JsonUtility.FromJson<AssignmentFile>(data);
            if (file == null || (file.version != 1 && file.version != Version))
                throw new InvalidDataException("Unsupported or malformed assignment data.");

            var assignments = new List<Assignment>();
            // Unity omitted the assignments field after the old Clear All action.
            if (file.assignments == null) return assignments;
            // These records have corresponding Entity values in the same order in the save block.
            if (withEntityReferences) return file.assignments;

            foreach (Assignment item in file.assignments)
            {
                if (item == null) continue;
                if (file.version == 1) item.movement = false;
                item.entityBound = false;
                if (!math.all(math.isfinite(item.NodePosition)) || !math.all(math.isfinite(item.PropPosition))
                    || !math.isfinite(item.propRotY)) continue;
                if (item.movement ? !math.all(math.isfinite(item.laneStart)) || !math.all(math.isfinite(item.laneEnd))
                    || string.IsNullOrEmpty(item.propPrefab) || item.approach < 0 || item.approach > 7
                    || item.exit < 0 || item.exit > 7 || item.turn < 0 || item.turn > 3
                    : item.phaseIndex < 0 || item.phaseIndex >= 16) continue;
                assignments.RemoveAll(previous => previous.MatchesProp(item.PropPosition, item.propRotY, item.propPrefab));
                assignments.Add(item);
            }

            return assignments;
        }
    }
}
