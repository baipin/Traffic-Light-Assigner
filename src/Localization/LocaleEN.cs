using System.Collections.Generic;
using Colossal;

namespace TrafficLightAssigner.Localization
{
    public sealed class LocaleEN : IDictionarySource
    {
        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { "TLA.TOOL_NAME", "Traffic Light Assigner" },
                { "TLA.START", "Start assigning" },
                { "TLA.EXIT", "Exit tool" },
                { "TLA.PICK_NODE", "Click a signalized intersection." },
                { "TLA.PICK_PROP", "Choose a movement, then click a traffic light prop." },
                { "TLA.NO_MOVEMENTS", "This intersection has no selectable vehicle movements." },
                { "TLA.MOVEMENT", "Movement" },
                { "TLA.MOVEMENT_NAME", "{from} → {to} · {turn}" },
                { "TLA.LANE_NAME", "{movement} · Lane {number}" },
                { "TLA.CHANGE_NODE", "Choose another intersection" },
                { "TLA.REMOVE", "Remove" },
                { "TLA.CLEAR_ALL", "Clear all assignments" },
                { "TLA.CONFIRM_CLEAR", "Remove all assignments in this playthrough?" },
                { "TLA.EMPTY", "No assignments yet." },
                { "TLA.LEGACY_PHASE", "Legacy phase {number}" },
                { "TLA.IMPORT", "Import city-name assignments" },
                { "TLA.LEGACY_HINT", "Import the old assignments only if they belong to this city." },
                { "TLA.STORAGE_UNAVAILABLE", "Assignment storage is unavailable in this playthrough." },
                { "TLA.WRITE_FAILED", "The assignment file could not be updated." },
                { "TLA.LOCATE_PROP", "Locate light" },
                { "TLA.UNRESOLVED", "Source or prop unavailable" },
                { "TLA.BEARING_0", "North" },
                { "TLA.BEARING_1", "Northeast" },
                { "TLA.BEARING_2", "East" },
                { "TLA.BEARING_3", "Southeast" },
                { "TLA.BEARING_4", "South" },
                { "TLA.BEARING_5", "Southwest" },
                { "TLA.BEARING_6", "West" },
                { "TLA.BEARING_7", "Northwest" },
                { "TLA.TURN_0", "Straight" },
                { "TLA.TURN_1", "Left turn" },
                { "TLA.TURN_2", "Right turn" },
                { "TLA.TURN_3", "U-turn" },
            };
        }

        public void Unload() { }
    }
}
