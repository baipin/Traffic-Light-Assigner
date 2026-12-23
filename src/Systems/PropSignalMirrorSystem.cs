using System.Collections.Generic;
using Game;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Simulation;
using Game.Tools;
using TrafficLightAssigner.Data;
using TrafficLightAssigner.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using PedestrianLane = Game.Net.PedestrianLane;
using SignalPhase = Game.Net.TrafficLightState;
using SubLane = Game.Net.SubLane;
using LightState = Game.Objects.TrafficLightState;
using Transform = Game.Objects.Transform;

namespace TrafficLightAssigner.Systems
{
    public partial class PropSignalMirrorSystem : GameSystemBase
    {
        private EntityQuery _nodes, _props;
        private PrefabSystem _prefabs;
        private int _legacyRevision = -1;
        private readonly List<KeyValuePair<Entity, TrafficLight>> _originals = new List<KeyValuePair<Entity, TrafficLight>>();
        private readonly HashSet<Entity> _handledProps = new HashSet<Entity>();

        protected override void OnCreate()
        {
            base.OnCreate();
            _prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            _nodes = GetEntityQuery(ComponentType.ReadOnly<Node>(), ComponentType.ReadOnly<TrafficLights>(),
                ComponentType.Exclude<Deleted>(), ComponentType.Exclude<Temp>());
            _props = GetEntityQuery(ComponentType.ReadOnly<TrafficLight>(), ComponentType.ReadOnly<Transform>(),
                ComponentType.ReadOnly<PrefabRef>(), ComponentType.Exclude<Deleted>(), ComponentType.Exclude<Temp>());
        }

        protected override void OnUpdate()
        {
            Restore();
            var assignments = AssignmentStore.All;
            if (assignments.Count == 0 || GameManager.instance.gameMode != GameMode.Game || GameManager.instance.isGameLoading)
                return;

            ResolveLegacyAssignments();
            DescribeRecoveredAssignments();

            _handledProps.Clear();
            for (int index = assignments.Count - 1; index >= 0; index--)
            {
                var assignment = assignments[index];
                var prop = GetLiveProp(assignment);
                if (!IsResolved(assignment, prop) || !TryGetState(assignment, out LightState state)
                    || !_handledProps.Add(prop)) continue;

                var light = EntityManager.GetComponentData<TrafficLight>(prop);
                ushort lamps = (ushort)state;
                // Stock pedestrian heads read the upper nibble. Preserve the vehicle
                // channel on combination heads and support custom props with only vehicle lamps.
                ushort vehicleLamps = assignment.IsCrosswalk && HasCrossingLamps(prop)
                    ? (ushort)((ushort)light.m_State & 0xf) : lamps;
                var display = (LightState)(vehicleLamps | (lamps << 4));
                if (light.m_State == display) continue;

                _originals.Add(new KeyValuePair<Entity, TrafficLight>(prop, light));
                light.m_State = display;
                EntityManager.SetComponentData(prop, light);
            }
        }

        internal bool IsResolved(Assignment assignment, Entity prop) => assignment.entityBound
            && prop != Entity.Null && IsLive(assignment.Node) && EntityManager.HasComponent<TrafficLights>(assignment.Node)
            && (assignment.movement
                ? IsLive(assignment.Lane) && EntityManager.HasComponent<LaneSignal>(assignment.Lane)
                    && (!assignment.IsCrosswalk || EntityManager.HasComponent<PedestrianLane>(assignment.Lane))
                : assignment.phaseIndex >= 0 && assignment.phaseIndex < EntityManager.GetComponentData<TrafficLights>(assignment.Node).m_SignalGroupCount);

        internal Entity GetLiveProp(Assignment assignment) => IsLive(assignment.Prop)
            && EntityManager.HasComponent<TrafficLight>(assignment.Prop) ? assignment.Prop : Entity.Null;

        private bool HasCrossingLamps(Entity prop)
        {
            if (!EntityManager.HasComponent<PrefabRef>(prop)) return false;
            var prefab = EntityManager.GetComponentData<PrefabRef>(prop).m_Prefab;
            return EntityManager.HasComponent<TrafficLightData>(prefab)
                && (EntityManager.GetComponentData<TrafficLightData>(prefab).m_Type
                    & (TrafficLightType.CrossingLeft | TrafficLightType.CrossingRight)) != 0;
        }

        internal void DescribeRecoveredAssignments()
        {
            foreach (var assignment in AssignmentStore.All)
            {
                if (!assignment.NeedsLaneDescription
                    || !LaneMovement.TryRead(EntityManager, assignment.Lane, out var movement)) continue;

                assignment.approach = movement.Approach;
                assignment.exit = movement.Exit;
                assignment.turn = movement.Turn;
                if (EntityManager.HasBuffer<SubLane>(assignment.Node))
                {
                    int number = 1;
                    foreach (var subLane in EntityManager.GetBuffer<SubLane>(assignment.Node, true))
                        if (LaneMovement.TryRead(EntityManager, subLane.m_SubLane, out var other)
                            && other.SameDirection(movement) && LaneMovement.Compare(other, movement) < 0) number++;
                    assignment.laneNumber = number;
                }

                assignment.NeedsLaneDescription = false;
            }
        }

        internal void Restore()
        {
            if (_originals.Count == 0) return;

            // Wait for the renderer's component readers before restoring the vanilla data.
            EntityManager.CompleteDependencyBeforeRW<TrafficLight>();
            foreach (var original in _originals)
            {
                if (EntityManager.HasComponent<TrafficLight>(original.Key))
                    EntityManager.SetComponentData(original.Key, original.Value);
            }

            _originals.Clear();
        }

        protected override void OnDestroy()
        {
            Restore();
            base.OnDestroy();
        }

        internal void ResolveLegacyAssignments()
        {
            if (_legacyRevision == AssignmentStore.Revision) return;
            _legacyRevision = AssignmentStore.Revision;
            var assignments = AssignmentStore.All;
            bool needsMigration = false;
            foreach (var assignment in assignments) needsMigration |= !assignment.entityBound;
            if (!needsMigration) return;
            using var nodes = _nodes.ToEntityArray(Allocator.Temp);
            using var props = _props.ToEntityArray(Allocator.Temp);

            for (int index = 0; index < assignments.Count; index++)
            {
                var assignment = assignments[index];
                if (assignment.entityBound) continue;
                if (assignment.Prop == Entity.Null)
                {
                    Entity prop = Entity.Null;
                    foreach (var candidate in props)
                    {
                        if (!PropMatches(candidate, assignment)) continue;
                        if (prop != Entity.Null)
                        {
                            prop = Entity.Null;
                            break;
                        }
                        prop = candidate;
                    }
                    assignment.Prop = prop;
                }
                Entity node = Entity.Null;
                foreach (var candidate in nodes)
                {
                    if (!NodeMatches(candidate, assignment)) continue;
                    if (node != Entity.Null)
                    {
                        node = Entity.Null;
                        break;
                    }
                    node = candidate;
                }
                assignment.Node = node;
                if (node == Entity.Null) continue;

                Entity lane = Entity.Null;
                if (assignment.movement)
                {
                    if (!EntityManager.HasBuffer<SubLane>(node)) continue;
                    foreach (var subLane in EntityManager.GetBuffer<SubLane>(node, true))
                    {
                        if (!LaneMatches(subLane.m_SubLane, assignment)) continue;
                        if (lane != Entity.Null)
                        {
                            lane = Entity.Null;
                            break;
                        }
                        lane = subLane.m_SubLane;
                    }
                    if (lane == Entity.Null) continue;
                }

                if (assignment.movement && LaneMovement.TryRead(EntityManager, lane, out var selected))
                {
                    int number = 1;
                    foreach (var subLane in EntityManager.GetBuffer<SubLane>(node, true))
                        if (LaneMovement.TryRead(EntityManager, subLane.m_SubLane, out var other)
                            && other.SameDirection(selected) && LaneMovement.Compare(other, selected) < 0) number++;
                    assignment.laneNumber = number;
                }
                assignment.Lane = lane;
                assignment.entityBound = assignment.Prop != Entity.Null;
            }
        }

        private bool IsLive(Entity entity) => entity != Entity.Null && EntityManager.Exists(entity)
            && !EntityManager.HasComponent<Deleted>(entity) && !EntityManager.HasComponent<Temp>(entity);

        private bool NodeMatches(Entity node, Assignment assignment)
        {
            if (!EntityManager.HasComponent<Node>(node)) return false;
            float3 position = EntityManager.GetComponentData<Node>(node).m_Position;
            return assignment.movement ? math.distancesq(position, assignment.NodePosition) <= 0.04f
                : math.distancesq(position.xz, assignment.NodePosition.xz) <= 1f;
        }

        private bool PropMatches(Entity prop, Assignment assignment)
        {
            if (!EntityManager.HasComponent<Transform>(prop) || !EntityManager.HasComponent<PrefabRef>(prop)) return false;
            var transform = EntityManager.GetComponentData<Transform>(prop);
            if (math.distancesq(transform.m_Position.xz, assignment.PropPosition.xz) > 0.01f) return false;
            var prefab = EntityManager.GetComponentData<PrefabRef>(prop).m_Prefab;
            string name = assignment.movement ? _prefabs.GetPrefabName(prefab) : null;
            return assignment.MatchesProp(transform.m_Position, math.degrees(math.Euler(transform.m_Rotation).y), name);
        }

        private bool LaneMatches(Entity lane, Assignment assignment) =>
            LaneMovement.TryRead(EntityManager, lane, out var movement)
            && movement.Approach == assignment.approach && movement.Exit == assignment.exit && movement.Turn == assignment.turn
            && math.distancesq(movement.Curve.a, assignment.laneStart) <= 0.04f
            && math.distancesq(movement.Curve.d, assignment.laneEnd) <= 0.04f;

        private bool TryGetState(Assignment assignment, out LightState state)
        {
            state = LightState.None;
            if (assignment.movement)
            {
                var signal = EntityManager.GetComponentData<LaneSignal>(assignment.Lane);
                if (assignment.IsCrosswalk)
                {
                    // Pedestrian heads open during the vehicle red-yellow transition
                    // and flash green during the crossing clearance interval.
                    state = signal.m_Signal switch
                    {
                        LaneSignalType.Go or LaneSignalType.Yield => LightState.Green,
                        LaneSignalType.SafeStop => LightState.Green | LightState.Flashing,
                        LaneSignalType.Stop => LightState.Red,
                        _ => LightState.None
                    };
                    return true;
                }

                state = signal.m_Signal == LaneSignalType.Yield
                    ? GetYieldDisplay(signal.m_GroupMask, EntityManager.GetComponentData<TrafficLights>(assignment.Node))
                    : signal.m_Signal switch
                    {
                        LaneSignalType.Go => LightState.Green,
                        LaneSignalType.SafeStop => LightState.Yellow,
                        LaneSignalType.Stop => LightState.Red,
                        _ => LightState.None
                    };
                return true;
            }

            var lights = EntityManager.GetComponentData<TrafficLights>(assignment.Node);
            if (assignment.phaseIndex >= lights.m_SignalGroupCount) return false;
            ushort mask = (ushort)(1 << assignment.phaseIndex);
            LightState initial = lights.m_CurrentSignalGroup == assignment.phaseIndex + 1 ? LightState.Green : LightState.Red;
            var phase = new TrafficLight { m_GroupMask0 = mask, m_State = initial };
            TrafficLightSystem.UpdateTrafficLightState(lights, ref phase);
            state = (LightState)((ushort)phase.m_State & 0xf);
            return true;
        }

        private static LightState GetYieldDisplay(ushort laneGroups, TrafficLights lights)
        {
            // Yield can be a steady permissive green at intersections with custom phases.
            // Only show red-yellow when this lane is opening for the next group.
            if (lights.m_State != SignalPhase.Beginning || lights.m_NextSignalGroup == 0)
                return LightState.Green;

            int next = 1 << (lights.m_NextSignalGroup - 1);
            int current = lights.m_CurrentSignalGroup == 0 ? 0 : 1 << (lights.m_CurrentSignalGroup - 1);
            int all = (1 << math.min(16, lights.m_SignalGroupCount)) - 1;
            bool staysOpen = (laneGroups & current) != 0 || (all != 0 && (laneGroups & all) == all);
            return (laneGroups & next) != 0 && !staysOpen ? LightState.Red | LightState.Yellow : LightState.Green;
        }
    }

    public partial class RestoreTrafficLightSystem : GameSystemBase
    {
        protected override void OnUpdate()
        {
            World.GetExistingSystemManaged<PropSignalMirrorSystem>()?.Restore();
        }
    }
}
