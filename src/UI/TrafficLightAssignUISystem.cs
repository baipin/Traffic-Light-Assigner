using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using Game;
using Game.City;
using Game.PSI;
using Game.SceneFlow;
using Game.Tools;
using Game.UI;
using Unity.Entities;
using Unity.Mathematics;
using PropTransform = Game.Objects.Transform;
using TrafficLightAssigner.Data;
using TrafficLightAssigner.Systems;
using TrafficLightAssigner.Tools;

namespace TrafficLightAssigner.UI
{
    public partial class TrafficLightAssignUISystem : UISystemBase
    {
        private const string Group = "TLA";
        private ToolSystem _tools;
        private TrafficLightAssignTool _tool;
        private DefaultToolSystem _defaultTool;
        private PropSignalMirrorSystem _mirror;
        private bool _cityLoaded;

        protected override void OnCreate()
        {
            base.OnCreate();
            _tools = World.GetOrCreateSystemManaged<ToolSystem>();
            _tool = World.GetOrCreateSystemManaged<TrafficLightAssignTool>();
            _defaultTool = World.GetOrCreateSystemManaged<DefaultToolSystem>();
            _mirror = World.GetOrCreateSystemManaged<PropSignalMirrorSystem>();

            AddUpdateBinding(new RawValueBinding(Group, "state", WriteState));
            AddBinding(new TriggerBinding(Group, "toggleTool", () =>
            {
                if (_tools.activeTool == _tool)
                    _tools.activeTool = _defaultTool;
                else if (_cityLoaded && AssignmentStore.CanEdit)
                    _tools.activeTool = _tool;
            }));
            AddBinding(new TriggerBinding(Group, "clearSelection", _tool.ClearSelection));
            AddBinding(new TriggerBinding<int>(Group, "selectMovement", _tool.SelectMovement, ValueReaders.Create<int>()));
            AddBinding(new TriggerBinding(Group, "importLegacy", AssignmentStore.ImportLegacy));
            AddBinding(new TriggerBinding<int, int>(Group, "remove",
                (index, revision) => AssignmentStore.RemoveAt(index, revision, _tool.SelectedNode),
                ValueReaders.Create<int>(), ValueReaders.Create<int>()));
        }

        public override GameMode gameMode => GameMode.Game;

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            _mirror.Restore();
            _cityLoaded = false;
            AssignmentStore.Unload();
            _tool.ClearSelection();
            if (_tools.activeTool == _tool) _tools.activeTool = _defaultTool;
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            if (mode != GameMode.Game) return;
            var city = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            AssignmentStore.OpenCity(Telemetry.GetCurrentSession(), city.cityName);
            _cityLoaded = true;
        }

        private void WriteState(IJsonWriter writer)
        {
            writer.TypeBegin("TLA.State");
            writer.PropertyName("ready"); writer.Write(_cityLoaded);
            writer.PropertyName("canEdit"); writer.Write(AssignmentStore.CanEdit);
            writer.PropertyName("importFailed"); writer.Write(AssignmentStore.ImportFailed);
            writer.PropertyName("canImport"); writer.Write(AssignmentStore.CanImportLegacy);
            writer.PropertyName("revision"); writer.Write(AssignmentStore.Revision);
            writer.PropertyName("active"); writer.Write(_tools.activeTool == _tool);
            writer.PropertyName("hasSelection"); writer.Write(_tool.HasSelection);
            writer.PropertyName("selected"); writer.Write(_tool.SelectedMovement);

            writer.PropertyName("movements");
            writer.ArrayBegin((uint)_tool.Movements.Count);
            for (int i = 0; i < _tool.Movements.Count; i++)
            {
                var movement = _tool.Movements[i];
                writer.TypeBegin("TLA.Movement");
                writer.PropertyName("approach"); writer.Write(movement.Approach);
                writer.PropertyName("exit"); writer.Write(movement.Exit);
                writer.PropertyName("turn"); writer.Write(movement.Turn);
                writer.PropertyName("crosswalk"); writer.Write(movement.IsCrosswalk);
                writer.PropertyName("laneNumber"); writer.Write(_tool.LaneNumber(i));
                writer.TypeEnd();
            }
            writer.ArrayEnd();

            var assignments = AssignmentStore.All;
            Entity node = _tools.activeTool == _tool ? _tool.SelectedNode : Entity.Null;
            uint count = 0;
            if (node != Entity.Null)
                foreach (var assignment in assignments)
                    if (assignment.Node == node) count++;

            writer.PropertyName("assignments");
            writer.ArrayBegin(count);
            for (int i = 0; node != Entity.Null && i < assignments.Count; i++)
            {
                var assignment = assignments[i];
                if (assignment.Node != node) continue;

                var prop = _mirror.GetLiveProp(assignment);
                bool hasPosition = prop != Entity.Null && EntityManager.HasComponent<PropTransform>(prop);
                float3 position = hasPosition ? EntityManager.GetComponentData<PropTransform>(prop).m_Position : default;
                writer.TypeBegin("TLA.Assignment");
                writer.PropertyName("index"); writer.Write(i);
                writer.PropertyName("movement"); writer.Write(assignment.movement);
                writer.PropertyName("resolved"); writer.Write(_mirror.IsResolved(assignment, prop));
                writer.PropertyName("approach"); writer.Write(assignment.approach);
                writer.PropertyName("exit"); writer.Write(assignment.exit);
                writer.PropertyName("turn"); writer.Write(assignment.turn);
                writer.PropertyName("crosswalk"); writer.Write(assignment.IsCrosswalk);
                writer.PropertyName("phase"); writer.Write(assignment.phaseIndex + 1);
                writer.PropertyName("laneNumber"); writer.Write(assignment.laneNumber);
                writer.PropertyName("propIndex"); writer.Write(prop.Index);
                writer.PropertyName("propVersion"); writer.Write(prop.Version);
                writer.PropertyName("hasPosition"); writer.Write(hasPosition);
                writer.PropertyName("x"); writer.Write(position.x);
                writer.PropertyName("y"); writer.Write(position.y);
                writer.PropertyName("z"); writer.Write(position.z);
                writer.TypeEnd();
            }
            writer.ArrayEnd();
            writer.TypeEnd();
        }
    }
}
