using System.Collections.Generic;
using Colossal;

namespace TrafficLightAssigner.Localization
{
    public sealed class LocaleZH_HANT : IDictionarySource
    {
        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { "Options.SECTION[TrafficLightAssigner]", "紅綠燈指派" },
                { "Options.GROUP[TrafficLightAssigner]", "紅綠燈指派" },
                { "TLA.TOOL_NAME", "紅綠燈指派" },
                { "TLA.PHASE", "號誌相位" },
                { "TLA.ASSIGN", "指派" },
                { "TLA.CLEAR", "清除" },
                { "TLA.CLEAR_ALL", "清除全部指派" },
                { "TLA.HINT_PICK_NODE", "選擇路口與相位，然後點擊紅綠燈道具" },
                { "TLA.ASSIGNED", "已指派至相位 {0}" },
            };
        }

        public void Unload() { }
    }
}
