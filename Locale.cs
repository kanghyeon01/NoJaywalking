using System.Collections.Generic;
using Colossal;

namespace NoJaywalking
{
    public abstract class LocaleBase : IDictionarySource
    {
        protected readonly Setting m_Setting;

        protected LocaleBase(Setting setting)
        {
            m_Setting = setting;
        }

        protected abstract Dictionary<string, string> Entries();

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return Entries();
        }

        public void Unload()
        {
        }
    }

    public sealed class LocaleEN : LocaleBase
    {
        public LocaleEN(Setting setting) : base(setting)
        {
        }

        protected override Dictionary<string, string> Entries() => new Dictionary<string, string>
        {
            { m_Setting.GetSettingsLocaleID(), "No Jaywalking" },
            { m_Setting.GetOptionTabLocaleID(Setting.kSection), "Main" },
            { m_Setting.GetOptionGroupLocaleID(Setting.kToolGroup), "No-jaywalking tool" },
            { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ToggleToolBinding)), "Open / close the tool" },
            {
                m_Setting.GetOptionDescLocaleID(nameof(Setting.ToggleToolBinding)),
                "With the tool open, left-click an intersection or a node along a road to forbid or allow crossing there. " +
                "Right-click closes the tool. Nodes where crossing is forbidden are shown as red circles.\n\n" +
                "At a forbidden node pedestrians can still use crosswalks that are painted on the road; " +
                "only crossings without a crosswalk are closed, including sidewalks that run straight across a side road."
            },
            { m_Setting.GetBindingMapLocaleID(), "No Jaywalking" },
            { m_Setting.GetBindingKeyLocaleID(Setting.kToggleToolAction), "Open / close the tool" },
            { "NoJaywalking.Tooltip.Title", "No Jaywalking" },
            { "NoJaywalking.Tooltip.Description", "Left-click an intersection or road node to forbid or allow crossing there without a crosswalk. Right-click closes the tool. Hotkey: Ctrl+J (changeable in Options)." },
        };
    }

    public sealed class LocaleKO : LocaleBase
    {
        public LocaleKO(Setting setting) : base(setting)
        {
        }

        protected override Dictionary<string, string> Entries() => new Dictionary<string, string>
        {
            { m_Setting.GetSettingsLocaleID(), "무단횡단 금지 (No Jaywalking)" },
            { m_Setting.GetOptionTabLocaleID(Setting.kSection), "메인" },
            { m_Setting.GetOptionGroupLocaleID(Setting.kToolGroup), "무단횡단 금지 도구" },
            { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ToggleToolBinding)), "도구 켜기/끄기" },
            {
                m_Setting.GetOptionDescLocaleID(nameof(Setting.ToggleToolBinding)),
                "도구를 켠 상태에서 교차로나 도로 중간 노드를 왼쪽 클릭하면 그 자리의 횡단을 금지하거나 다시 허용합니다. " +
                "오른쪽 클릭하면 도구가 꺼집니다. 금지된 노드는 빨간 원으로 표시됩니다.\n\n" +
                "금지된 노드에서도 도로에 그려진 횡단보도는 그대로 건널 수 있습니다. " +
                "횡단보도가 없는 횡단만 막히고, 가지 도로 입구를 곧장 가로지르는 보도도 여기에 포함됩니다."
            },
            { m_Setting.GetBindingMapLocaleID(), "무단횡단 금지" },
            { m_Setting.GetBindingKeyLocaleID(Setting.kToggleToolAction), "도구 켜기/끄기" },
            { "NoJaywalking.Tooltip.Title", "무단횡단 금지" },
            { "NoJaywalking.Tooltip.Description", "교차로나 도로 노드를 왼쪽 클릭하면 횡단보도 없는 횡단을 금지하거나 다시 허용합니다. 오른쪽 클릭하면 도구가 꺼집니다. 단축키: Ctrl+J (옵션에서 변경 가능)." },
        };
    }
}
