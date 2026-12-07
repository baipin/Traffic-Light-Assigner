using System.Collections.Generic;
using Colossal;

namespace TrafficLightAssigner.Localization
{
    public sealed class LocaleZH_HANS : IDictionarySource
    {
        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { "Options.SECTION[TrafficLightAssigner]", "红绿灯指派" },
                { "Options.GROUP[TrafficLightAssigner]", "红绿灯指派" },
                { "TLA.TOOL_NAME", "红绿灯指派" },
                { "TLA.PHASE", "信号相位" },
                { "TLA.ASSIGN", "指派" },
                { "TLA.CLEAR", "清除" },
                { "TLA.CLEAR_ALL", "清除全部指派" },
                { "TLA.HINT_PICK_NODE", "选择路口与相位，然后点击红绿灯道具" },
                { "TLA.ASSIGNED", "已指派至相位 {0}" },
            };
        }

        public void Unload() { }
    }
}
