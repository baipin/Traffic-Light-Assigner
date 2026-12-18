using System.Collections.Generic;
using Colossal;

namespace TrafficLightAssigner.Localization
{
    public sealed class LocaleZH_HANS : IDictionarySource
    {
        private readonly AssignmentSettings _settings;

        public LocaleZH_HANS(AssignmentSettings settings) => _settings = settings;

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { _settings.GetSettingsLocaleID(), "红绿灯指派" },
                { _settings.GetOptionLabelLocaleID(nameof(AssignmentSettings.ClearSavedAssignments)), "清除存档中的指派" },
                { _settings.GetOptionDescLocaleID(nameof(AssignmentSettings.ClearSavedAssignments)), "清除当前城市的红绿灯指派。请再次保存游戏以更新存档。" },
                { "TLA.CONFIRM_CLEAR_SAVE", "确定清除当前城市的全部红绿灯指派？请再次保存游戏以更新存档。" },
                { "TLA.CLOSE", "关闭" },
                { "TLA.IMPORT_FAILED", "无法导入旧版指派。" },
                { "TLA.TOOL_NAME", "红绿灯指派" },
                { "TLA.START", "开始指派" },
                { "TLA.EXIT", "退出工具" },
                { "TLA.PICK_NODE", "点击一个有红绿灯的路口。" },
                { "TLA.PICK_LANE", "点击高亮的车道或人行横道，也可从列表选择。" },
                { "TLA.PICK_PROP", "点击红绿灯道具完成指派。" },
                { "TLA.NO_MOVEMENTS", "此路口没有可选的车道或带信号灯的人行横道。" },
                { "TLA.MOVEMENT", "通行方向" },
                { "TLA.MOVEMENT_NAME", "{from} → {to} · {turn}" },
                { "TLA.LANE_NAME", "{movement} · 车道 {number}" },
                { "TLA.CROSSWALK_NAME", "人行横道 · {from} ↔ {to}" },
                { "TLA.CROSSWALK_NUMBER", "{crosswalk} · {number} 号" },
                { "TLA.CHANGE_NODE", "选择其他路口" },
                { "TLA.REMOVE", "移除" },
                { "TLA.CLEAR_ALL", "清除全部指派" },
                { "TLA.CONFIRM_CLEAR", "要移除当前存档的全部指派吗？" },
                { "TLA.EMPTY", "这个路口还没有指派的灯具。" },
                { "TLA.LEGACY_PHASE", "旧版相位 {number}" },
                { "TLA.IMPORT", "导入旧版指派" },
                { "TLA.LEGACY_HINT", "请确认旧指派属于当前城市后再导入。" },
                { "TLA.STORAGE_UNAVAILABLE", "当前城市进程无法使用指派存储。" },
                { "TLA.LOCATE_PROP", "定位灯具" },
                { "TLA.UNRESOLVED", "找不到来源或灯具" },
                { "TLA.BEARING_0", "北" },
                { "TLA.BEARING_1", "东北" },
                { "TLA.BEARING_2", "东" },
                { "TLA.BEARING_3", "东南" },
                { "TLA.BEARING_4", "南" },
                { "TLA.BEARING_5", "西南" },
                { "TLA.BEARING_6", "西" },
                { "TLA.BEARING_7", "西北" },
                { "TLA.TURN_0", "直行" },
                { "TLA.TURN_1", "左转" },
                { "TLA.TURN_2", "右转" },
                { "TLA.TURN_3", "掉头" },
            };
        }

        public void Unload() { }
    }
}
