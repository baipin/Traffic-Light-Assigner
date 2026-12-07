using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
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
        public static readonly ILog Log = LogManager.GetLogger($"{nameof(TrafficLightAssigner)}").SetShowsErrorsInUI(false);

        public void OnLoad(UpdateSystem updateSystem)
        {
            Log.Info(nameof(OnLoad));

            // Localization: English, Simplified Chinese, Traditional Chinese.
            GameManager.instance.localizationManager.AddSource("en-US", new LocaleEN());
            GameManager.instance.localizationManager.AddSource("zh-HANS", new LocaleZH_HANS());
            GameManager.instance.localizationManager.AddSource("zh-HANT", new LocaleZH_HANT());

            // Sidecar storage: the assignment data lives in its own file, never in the save.
            AssignmentStore.Initialize(ModId);

            // Game systems.
            updateSystem.UpdateAt<PropSignalMirrorSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<TrafficLightAssignTool>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<TrafficLightAssignUISystem>(SystemUpdatePhase.UIUpdate);
        }

        public void OnDispose()
        {
            Log.Info(nameof(OnDispose));
            AssignmentStore.Flush();
        }
    }
}
