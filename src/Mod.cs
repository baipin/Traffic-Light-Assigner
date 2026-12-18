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

        private (string Locale, IDictionarySource Source)[] _localizations;
        private int _registeredLocaleCount;
        private AssignmentSettings _settings;

        public void OnLoad(UpdateSystem updateSystem)
        {
            _settings = new AssignmentSettings(this);

            // The game creates IMod instances without running their constructors.
            _localizations = new (string, IDictionarySource)[]
            {
                ("en-US", new LocaleEN(_settings)),
                ("zh-HANS", new LocaleZH_HANS(_settings)),
                ("zh-HANT", new LocaleZH_HANT(_settings))
            };
            var localization = GameManager.instance.localizationManager;
            foreach (var (locale, source) in _localizations)
            {
                localization.AddSource(locale, source);
                _registeredLocaleCount++;
            }

            _settings.RegisterInOptionsUI();
            updateSystem.World.GetOrCreateSystemManaged<AssignmentSaveSystem>();
            updateSystem.UpdateBefore<PropSignalMirrorSystem, ObjectInterpolateSystem>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateAfter<RestoreTrafficLightSystem, ObjectInterpolateSystem>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateBefore<RestoreTrafficLightSystem>(SystemUpdatePhase.Serialize);
            updateSystem.UpdateAt<TrafficLightAssignTool>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<TrafficLightAssignUISystem>(SystemUpdatePhase.UIUpdate);
        }

        public void OnDispose()
        {
            var localization = GameManager.instance?.localizationManager;
            try
            {
                _settings?.UnregisterInOptionsUI();
                while (_registeredLocaleCount > 0)
                {
                    var (locale, source) = _localizations[--_registeredLocaleCount];
                    localization?.RemoveSource(locale, source);
                }
            }
            finally
            {
                _localizations = null;
                _registeredLocaleCount = 0;
                _settings = null;
                AssignmentStore.Unload();
            }
        }
    }
}
