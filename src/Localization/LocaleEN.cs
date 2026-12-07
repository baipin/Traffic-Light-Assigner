using System.Collections.Generic;
using Colossal;

namespace TrafficLightAssigner.Localization
{
    public sealed class LocaleEN : IDictionarySource
    {
        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { "Options.SECTION[TrafficLightAssigner]", "Traffic Light Assigner" },
                { "Options.GROUP[TrafficLightAssigner]", "Traffic Light Assigner" },
                { "TLA.TOOL_NAME", "Traffic Light Assigner" },
                { "TLA.PHASE", "Signal phase" },
                { "TLA.ASSIGN", "Assign" },
                { "TLA.CLEAR", "Clear" },
                { "TLA.CLEAR_ALL", "Clear all assignments" },
                { "TLA.HINT_PICK_NODE", "Select an intersection and a phase, then click a traffic light prop" },
                { "TLA.ASSIGNED", "Assigned to phase {0}" },
            };
        }

        public void Unload() { }
    }
}
