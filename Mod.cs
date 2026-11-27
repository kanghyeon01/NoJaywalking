using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.Net;
using Game.Pathfind;
using Game.SceneFlow;

namespace NoJaywalking
{
    public sealed class Mod : IMod
    {
        public const string kName = "NoJaywalking";

        public static readonly ILog Log = LogManager.GetLogger(kName).SetShowsErrorsInUI(false);

        public static Setting Setting { get; private set; }

        public void OnLoad(UpdateSystem updateSystem)
        {
            Log.Info(nameof(OnLoad));
            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                Log.Info($"Mod asset at {asset.path}");
            }

            // ModSetting registers each instance under the mod's id, so build the defaults first
            // and let the live instance be the one that stays registered.
            Setting defaults = new Setting(this);
            Setting = new Setting(this);
            Setting.RegisterInOptionsUI();
            GameManager.instance.localizationManager.AddSource("en-US", new LocaleEN(Setting));
            GameManager.instance.localizationManager.AddSource("ko-KR", new LocaleKO(Setting));
            AssetDatabase.global.LoadSettings(kName, Setting, defaults);
            Setting.RegisterKeyBindings();

            // Unmarked crossings are deleted between lane generation (vanilla or Traffic) and everything that reads lanes.
            updateSystem.UpdateAt<RestrictedNodeRefreshSystem>(SystemUpdatePhase.Modification1);
            updateSystem.UpdateBefore<CrossingRemovalSystem, LaneReferencesSystem>(SystemUpdatePhase.Modification4B);

            // Must run after the vanilla system that pushes lane edges into the pathfinding graph,
            // so our overrides are queued behind its create/update actions in the same frame.
            updateSystem.UpdateAfter<CrossingRestrictionSystem, LanesModifiedSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<NoJaywalkingToolSystem>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<NoJaywalkingUISystem>(SystemUpdatePhase.UIUpdate);
        }

        public void OnDispose()
        {
            Log.Info(nameof(OnDispose));
            if (Setting != null)
            {
                Setting.UnregisterInOptionsUI();
                Setting = null;
            }
        }
    }
}
