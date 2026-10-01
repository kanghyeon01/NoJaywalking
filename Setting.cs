using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.Settings;

namespace NoJaywalking
{
    [FileLocation("ModsSettings/" + Mod.kName + "/" + Mod.kName)]
    [SettingsUIGroupOrder(kToolGroup)]
    [SettingsUIShowGroupName(kToolGroup)]
    [SettingsUIKeyboardAction(kToggleToolAction, "DefaultTool", "Editor", "Tool")]
    public sealed class Setting : ModSetting
    {
        public const string kSection = "Main";
        public const string kToolGroup = "Tool";
        public const string kToggleToolAction = "ToggleTool";

        public Setting(IMod mod) : base(mod)
        {
        }

        [SettingsUISection(kSection, kToolGroup)]
        [SettingsUIKeyboardBinding(BindingKeyboard.J, kToggleToolAction, ctrl: true)]
        public ProxyBinding ToggleToolBinding { get; set; }

        public override void SetDefaults()
        {
        }
    }
}
