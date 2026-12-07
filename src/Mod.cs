using Colossal;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.Rendering;
using Game.SceneFlow;
using TrafficLightAssigner.Data;
using TrafficLightAssigner.Localization;
using TrafficLightAssigner.Systems;
using TrafficLightAssigner.Tools;
using TrafficLightAssigner.UI;

namespace TrafficLightAssigner
{
    public sealed class Mod : IMod
    {
        public const string ModId = "TrafficLightAssigner";
        public static readonly ILog Log = LogManager.GetLogger(ModId).SetShowsErrorsInUI(false);

        private readonly (string Locale, IDictionarySource Source)[] _localizations =
        {
            ("en-US", new LocaleEN()),
            ("zh-HANS", new LocaleZH_HANS()),
            ("zh-HANT", new LocaleZH_HANT())
        };

        public void OnLoad(UpdateSystem updateSystem)
        {
            AssignmentStore.Initialize(ModId);
            var localization = GameManager.instance.localizationManager;
            foreach (var (locale, source) in _localizations) localization.AddSource(locale, source);

            updateSystem.UpdateBefore<PropSignalMirrorSystem, ObjectInterpolateSystem>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateAfter<RestoreTrafficLightSystem, ObjectInterpolateSystem>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateBefore<RestoreTrafficLightSystem>(SystemUpdatePhase.Serialize);
            updateSystem.UpdateAt<TrafficLightAssignTool>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<TrafficLightAssignUISystem>(SystemUpdatePhase.UIUpdate);
        }

        public void OnDispose()
        {
            var localization = GameManager.instance?.localizationManager;
            foreach (var (locale, source) in _localizations) localization?.RemoveSource(locale, source);
            AssignmentStore.Unload();
        }
    }
}
