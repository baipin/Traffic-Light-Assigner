using System;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Tools;
using TrafficLightAssigner.Data;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficLightAssigner.Tools
{
    /// <summary>
    /// Assignment tool.
    ///   Apply (left click) on an intersection  -> select it (phase resets to 0).
    ///   Apply (left click) on a traffic light prop -> assign the selected phase of the selected intersection.
    ///   Secondary apply (right click) on an intersection -> cycle the selected phase.
    ///   Cancel -> clear the selection.
    /// </summary>
    public partial class TrafficLightAssignTool : ToolBaseSystem
    {
        private ToolRaycastSystem _raycast;
        private Entity _selectedNode = Entity.Null;
        private float3 _selectedNodePosition;
        private int _selectedPhase;
        private int _phaseCount;

        public override string toolID => "TrafficLightAssigner.Tool";

        public int SelectedPhase => _selectedPhase;
        public int PhaseCount => _phaseCount;
        public bool HasSelection => _selectedNode != Entity.Null;

        protected override void OnCreate()
        {
            base.OnCreate();
            _raycast = World.GetOrCreateSystemManaged<ToolRaycastSystem>();
        }

        protected override void OnStopRunning()
        {
            base.OnStopRunning();
            _selectedNode = Entity.Null;
        }

        // This tool places nothing, so it has no prefab.
        public override PrefabBase GetPrefab() => null;

        public override bool TrySetPrefab(PrefabBase prefab) => false;

        protected override JobHandle OnUpdate(JobHandle inputDeps)
        {
            if (cancelAction.WasPressedThisFrame())
            {
                ClearSelection();
                return inputDeps;
            }

            if (!_raycast.GetRaycastResult(out RaycastResult result))
                return inputDeps;

            Entity hit = result.m_Hit.m_HitEntity;
            if (hit == Entity.Null)
                return inputDeps;

            if (applyAction.WasPressedThisFrame())
            {
                if (EntityManager.HasComponent<TrafficLights>(hit))
                {
                    SelectNode(hit);
                }
                else if (HasSelection && IsTrafficLightProp(hit))
                {
                    AssignToProp(hit);
                }
            }
            else if (secondaryApplyAction.WasPressedThisFrame() && HasSelection && hit == _selectedNode)
            {
                CyclePhase();
            }

            return inputDeps;
        }

        private void SelectNode(Entity node)
        {
            _selectedNode = node;
            _selectedNodePosition = EntityManager.GetComponentData<Game.Objects.Transform>(node).m_Position;
            _selectedPhase = 0;
            _phaseCount = Math.Max(1, (int)EntityManager.GetComponentData<TrafficLights>(node).m_SignalGroupCount);
        }

        /// <summary>Advances the selected phase, wrapping around. Used by the panel and right click.</summary>
        public void CyclePhase()
        {
            if (!HasSelection) return;
            _selectedPhase = (_selectedPhase + 1) % _phaseCount;
        }

        /// <summary>Drops the selected intersection and resets the phase.</summary>
        public void ClearSelection()
        {
            _selectedNode = Entity.Null;
            _selectedPhase = 0;
            _phaseCount = 0;
        }

        private bool IsTrafficLightProp(Entity e)
        {
            if (!EntityManager.HasComponent<Game.Prefabs.PrefabRef>(e)) return false;
            var prefab = EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(e).m_Prefab;
            return EntityManager.HasComponent<Game.Prefabs.TrafficLightObject>(prefab);
        }

        private void AssignToProp(Entity prop)
        {
            var propPos = EntityManager.GetComponentData<Game.Objects.Transform>(prop).m_Position;
            var rot = EntityManager.GetComponentData<Game.Objects.Transform>(prop).m_Rotation;
            float yaw = math.degrees(math.Euler(rot).y);

            AssignmentStore.Add(new Assignment
            {
                nodeX = _selectedNodePosition.x,
                nodeZ = _selectedNodePosition.z,
                phaseIndex = _selectedPhase,
                propX = propPos.x,
                propZ = propPos.z,
                propRotY = yaw,
            });
            AssignmentStore.Flush();
            Mod.Log.Info($"Assigned phase {_selectedPhase} to prop at {propPos}");
        }
    }
}
