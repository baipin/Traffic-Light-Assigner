using System.Collections.Generic;
using Colossal;

namespace TrafficLightAssigner.Localization
{
    public sealed class LocaleZH_HANS : IDictionarySource
    {
        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { "TLA.TOOL_NAME", "红绿灯指派" },
                { "TLA.START", "开始指派" },
                { "TLA.EXIT", "退出工具" },
                { "TLA.PICK_NODE", "点击一个有红绿灯的路口。" },
                { "TLA.PICK_PROP", "选择通行方向，再点击红绿灯道具。" },
                { "TLA.NO_MOVEMENTS", "此路口没有可选的机动车通行方向。" },
                { "TLA.MOVEMENT", "通行方向" },
                { "TLA.MOVEMENT_NAME", "{from} → {to} · {turn}" },
                { "TLA.LANE_NAME", "{movement} · 车道 {number}" },
                { "TLA.CHANGE_NODE", "选择其他路口" },
                { "TLA.REMOVE", "移除" },
                { "TLA.CLEAR_ALL", "清除全部指派" },
                { "TLA.CONFIRM_CLEAR", "要移除当前城市进程的全部指派吗？" },
                { "TLA.EMPTY", "暂无指派。" },
                { "TLA.LEGACY_PHASE", "旧版相位 {number}" },
                { "TLA.IMPORT", "导入按城市名称保存的指派" },
                { "TLA.LEGACY_HINT", "请确认旧指派属于当前城市后再导入。" },
                { "TLA.STORAGE_UNAVAILABLE", "当前城市进程无法使用指派存储。" },
                { "TLA.WRITE_FAILED", "无法更新指派文件。" },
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
