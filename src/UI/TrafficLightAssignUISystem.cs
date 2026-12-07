using Colossal.UI.Binding;
using Game;
using Game.SceneFlow;
using Game.City;
using Game.UI;
using TrafficLightAssigner.Data;
using TrafficLightAssigner.Tools;
using Game.Tools;
using Unity.Entities;

namespace TrafficLightAssigner.UI
{
    /// <summary>
    /// Bridge between the React panel (ui/src) and the C# tool and store.
    /// Binding group: "TLA". The panel reads "state" and triggers "activate", "clearSelection",
    /// "cyclePhase", "clearAll" and "remove" (with an index argument).
    /// </summary>
    public partial class TrafficLightAssignUISystem : UISystemBase
    {
        private const string Group = "TLA";

        private ToolSystem _toolSystem;
        private TrafficLightAssignTool _tool;
        private RawValueBinding _stateBinding;

        protected override void OnCreate()
        {
            base.OnCreate();

            _toolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            _tool = World.GetOrCreateSystemManaged<TrafficLightAssignTool>();

            _stateBinding = new RawValueBinding(Group, "state", WriteState);
            AddUpdateBinding(_stateBinding);

            AddBinding(new TriggerBinding(Group, "activate", () => _toolSystem.activeTool = _tool));
            AddBinding(new TriggerBinding(Group, "clearSelection", () => _tool.ClearSelection()));
            AddBinding(new TriggerBinding(Group, "cyclePhase", () => _tool.CyclePhase()));
            AddBinding(new TriggerBinding(Group, "clearAll", () =>
            {
                AssignmentStore.Clear();
                AssignmentStore.Flush();
            }));
            AddBinding(new TriggerBinding<int>(Group, "remove", index =>
            {
                AssignmentStore.RemoveAt(index);
                AssignmentStore.Flush();
            }, ValueReaders.Create<int>()));

            // This system lives for the whole session, so the subscription is never removed.
            GameManager.instance.onGameLoadingComplete += (_, mode) =>
            {
                if (mode == GameMode.Game) LoadCityAssignments();
            };
        }

        protected override void OnDestroy()
        {
            AssignmentStore.Flush();
            base.OnDestroy();
        }

        private void LoadCityAssignments()
        {
            var config = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            AssignmentStore.LoadCity(config.cityName);
        }

        private void WriteState(IJsonWriter w)
        {
            w.TypeBegin("TLA.State");

            w.PropertyName("active");
            w.Write(_toolSystem.activeTool == _tool);

            w.PropertyName("hasSelection");
            w.Write(_tool.HasSelection);

            w.PropertyName("phase");
            w.Write(_tool.SelectedPhase);

            w.PropertyName("phaseCount");
            w.Write(_tool.PhaseCount);

            var assignments = AssignmentStore.All;
            w.PropertyName("assignments");
            w.ArrayBegin((uint)assignments.Count);
            for (int i = 0; i < assignments.Count; i++)
            {
                var a = assignments[i];
                w.TypeBegin("TLA.Assignment");
                w.PropertyName("index");
                w.Write(i);
                w.PropertyName("phase");
                w.Write(a.phaseIndex);
                w.PropertyName("x");
                w.Write(a.propX);
                w.PropertyName("z");
                w.Write(a.propZ);
                w.TypeEnd();
            }
            w.ArrayEnd();

            w.TypeEnd();
        }
    }
}
