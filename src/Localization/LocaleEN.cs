using System.Collections.Generic;
using Colossal;

namespace TrafficLightAssigner.Localization
{
    public sealed class LocaleEN : IDictionarySource
    {
        private readonly AssignmentSettings _settings;

        public LocaleEN(AssignmentSettings settings) => _settings = settings;

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { _settings.GetSettingsLocaleID(), "Traffic Light Assigner" },
                { _settings.GetOptionLabelLocaleID(nameof(AssignmentSettings.ClearSavedAssignments)), "Clear saved assignments" },
                { _settings.GetOptionDescLocaleID(nameof(AssignmentSettings.ClearSavedAssignments)), "Clears this city's traffic light assignments. Save again to update the save file." },
                { "TLA.CONFIRM_CLEAR_SAVE", "Clear all Traffic Light Assigner data for this city? Save again to update the save file." },
                { "TLA.CLOSE", "Close" },
                { "TLA.IMPORT_FAILED", "Old assignments could not be imported." },
                { "TLA.TOOL_NAME", "Traffic Light Assigner" },
                { "TLA.START", "Start assigning" },
                { "TLA.EXIT", "Exit tool" },
                { "TLA.PICK_NODE", "Click a signalized intersection." },
                { "TLA.PICK_LANE", "Click a highlighted lane or crosswalk, or choose one from the list." },
                { "TLA.PICK_PROP", "Click the traffic light prop to assign it." },
                { "TLA.NO_MOVEMENTS", "This intersection has no selectable lanes or signalized crosswalks." },
                { "TLA.MOVEMENT", "Movement" },
                { "TLA.MOVEMENT_NAME", "{from} → {to} · {turn}" },
                { "TLA.LANE_NAME", "{movement} · Lane {number}" },
                { "TLA.CROSSWALK_NAME", "Crosswalk · {from} ↔ {to}" },
                { "TLA.CROSSWALK_NUMBER", "{crosswalk} · No. {number}" },
                { "TLA.CHANGE_NODE", "Choose another intersection" },
                { "TLA.REMOVE", "Remove" },
                { "TLA.CLEAR_ALL", "Clear all assignments" },
                { "TLA.CONFIRM_CLEAR", "Remove all assignments from this save?" },
                { "TLA.EMPTY", "No lights assigned at this intersection." },
                { "TLA.LEGACY_PHASE", "Legacy phase {number}" },
                { "TLA.IMPORT", "Import old assignments" },
                { "TLA.LEGACY_HINT", "Import the old assignments only if they belong to this city." },
                { "TLA.STORAGE_UNAVAILABLE", "Assignment storage is unavailable in this playthrough." },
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
