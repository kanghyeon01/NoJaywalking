using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using Game;
using Game.Input;
using Game.Tools;
using Game.UI;

namespace NoJaywalking
{
    /// <summary>Opens and closes the no-jaywalking tool from the top-left UI button and the hotkey.</summary>
    public partial class NoJaywalkingUISystem : UISystemBase
    {
        public const string kGroup = "NoJaywalking";

        private ToolSystem m_ToolSystem;
        private DefaultToolSystem m_DefaultToolSystem;
        private NoJaywalkingToolSystem m_Tool;
        private ProxyAction m_ToggleAction;

        public override GameMode gameMode => GameMode.GameOrEditor;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_DefaultToolSystem = World.GetOrCreateSystemManaged<DefaultToolSystem>();
            m_Tool = World.GetOrCreateSystemManaged<NoJaywalkingToolSystem>();
            m_ToggleAction = Mod.Setting.GetAction(Setting.kToggleToolAction);
            // NoJaywalking.mjs calls this from its button.
            AddBinding(new TriggerBinding(kGroup, "ToggleTool", ToggleTool));
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (m_ToggleAction == null)
            {
                Mod.Log.Error($"Key binding '{Setting.kToggleToolAction}' is not registered; only the UI button can open the tool.");
                return;
            }
            m_ToggleAction.shouldBeEnabled = (mode & GameMode.GameOrEditor) != 0;
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            if (m_ToggleAction != null && m_ToggleAction.WasPerformedThisFrame())
            {
                ToggleTool();
            }
        }

        private void ToggleTool()
        {
            m_ToolSystem.activeTool = m_ToolSystem.activeTool == m_Tool ? m_DefaultToolSystem : (ToolBaseSystem)m_Tool;
        }
    }
}
