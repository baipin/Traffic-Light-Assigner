using System.Collections.Generic;
using Colossal;

namespace TrafficLightAssigner.Localization
{
    public sealed class LocaleZH_HANT : IDictionarySource
    {
        private readonly AssignmentSettings _settings;

        public LocaleZH_HANT(AssignmentSettings settings) => _settings = settings;

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { _settings.GetSettingsLocaleID(), "紅綠燈指派" },
                { _settings.GetOptionLabelLocaleID(nameof(AssignmentSettings.ClearSavedAssignments)), "清除存檔中的指派" },
                { _settings.GetOptionDescLocaleID(nameof(AssignmentSettings.ClearSavedAssignments)), "清除目前城市的紅綠燈指派。請再次儲存遊戲以更新存檔。" },
                { "TLA.CONFIRM_CLEAR_SAVE", "確定清除目前城市的所有紅綠燈指派？請再次儲存遊戲以更新存檔。" },
                { "TLA.CLOSE", "關閉" },
                { "TLA.IMPORT_FAILED", "無法匯入舊版指派。" },
                { "TLA.TOOL_NAME", "紅綠燈指派" },
                { "TLA.START", "開始指派" },
                { "TLA.EXIT", "離開工具" },
                { "TLA.PICK_NODE", "點擊一個設有紅綠燈的路口。" },
                { "TLA.PICK_LANE", "點擊高亮顯示的車道或行人穿越道，也可從清單選擇。" },
                { "TLA.PICK_PROP", "點擊紅綠燈道具完成指派。" },
                { "TLA.NO_MOVEMENTS", "此路口沒有可選的車道或設有號誌的行人穿越道。" },
                { "TLA.MOVEMENT", "行車方向" },
                { "TLA.MOVEMENT_NAME", "{from} → {to} · {turn}" },
                { "TLA.LANE_NAME", "{movement} · 車道 {number}" },
                { "TLA.CROSSWALK_NAME", "行人穿越道 · {from} ↔ {to}" },
                { "TLA.CROSSWALK_NUMBER", "{crosswalk} · {number} 號" },
                { "TLA.CHANGE_NODE", "選擇其他路口" },
                { "TLA.REMOVE", "移除" },
                { "TLA.CLEAR_ALL", "清除所有指派" },
                { "TLA.CONFIRM_CLEAR", "要移除目前存檔的所有指派嗎？" },
                { "TLA.EMPTY", "這個路口還沒有指派的燈具。" },
                { "TLA.LEGACY_PHASE", "舊版號誌時相 {number}" },
                { "TLA.IMPORT", "匯入舊版指派" },
                { "TLA.LEGACY_HINT", "請確認舊指派屬於目前的城市再匯入。" },
                { "TLA.STORAGE_UNAVAILABLE", "目前的城市進程無法使用指派儲存功能。" },
                { "TLA.LOCATE_PROP", "定位燈具" },
                { "TLA.UNRESOLVED", "找不到來源或燈具" },
                { "TLA.BEARING_0", "北" },
                { "TLA.BEARING_1", "東北" },
                { "TLA.BEARING_2", "東" },
                { "TLA.BEARING_3", "東南" },
                { "TLA.BEARING_4", "南" },
                { "TLA.BEARING_5", "西南" },
                { "TLA.BEARING_6", "西" },
                { "TLA.BEARING_7", "西北" },
                { "TLA.TURN_0", "直行" },
                { "TLA.TURN_1", "左轉" },
                { "TLA.TURN_2", "右轉" },
                { "TLA.TURN_3", "迴轉" },
            };
        }

        public void Unload() { }
    }
}
