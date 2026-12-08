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
using SubLane = Game.Net.SubLane;
using LightState = Game.Objects.TrafficLightState;
using Transform = Game.Objects.Transform;

namespace TrafficLightAssigner.Systems
{
    public partial class PropSignalMirrorSystem : GameSystemBase
    {
        private struct Match
        {
            internal Entity Node, Lane, Prop;
        }

        private EntityQuery _nodes, _props;
        private PrefabSystem _prefabs;
        private Match[] _matches = System.Array.Empty<Match>();
        private int _revision = -1;
        private float _nextResolve;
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

            TrackPropPositions();
            float now = UnityEngine.Time.unscaledTime;
            if (_revision != AssignmentStore.Revision || now >= _nextResolve)
            {
                Resolve(assignments);
                _revision = AssignmentStore.Revision;
                _nextResolve = now + 3f;
                AssignmentStore.FlushPropPositions();
            }

            _handledProps.Clear();
            for (int index = assignments.Count - 1; index >= 0; index--)
            {
                var assignment = assignments[index];
                var match = _matches[index];
                if (!IsLive(match.Prop) || !IsLive(match.Node) || !EntityManager.HasComponent<TrafficLights>(match.Node)
                    || !CanTrackProp(match.Prop)
                    || !NodeMatches(match.Node, assignment) || !TryGetState(match, assignment, out LightState state)
                    || !_handledProps.Add(match.Prop)) continue;

                var light = EntityManager.GetComponentData<TrafficLight>(match.Prop);
                ushort lamps = (ushort)state;
                var display = (LightState)(lamps | (lamps << 4));
                if (light.m_State == display) continue;

                _originals.Add(new KeyValuePair<Entity, TrafficLight>(match.Prop, light));
                light.m_State = display;
                EntityManager.SetComponentData(match.Prop, light);
            }
        }

        internal bool IsResolved(int index) => _revision == AssignmentStore.Revision && index < _matches.Length
            && CanTrackProp(_matches[index].Prop) && IsLive(_matches[index].Node)
            && (!AssignmentStore.All[index].movement || IsLive(_matches[index].Lane));

        internal Entity GetLiveProp(Assignment assignment) => CanTrackProp(assignment.LiveProp)
            ? assignment.LiveProp : Entity.Null;

        internal void TrackPropPositions()
        {
            foreach (var assignment in AssignmentStore.All)
            {
                var prop = GetLiveProp(assignment);
                if (prop == Entity.Null) continue;
                var transform = EntityManager.GetComponentData<Transform>(prop);
                AssignmentStore.TrackPropPosition(assignment, transform.m_Position,
                    math.degrees(math.Euler(transform.m_Rotation).y));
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

        private void Resolve(IReadOnlyList<Assignment> assignments)
        {
            _matches = new Match[assignments.Count];
            using var nodes = _nodes.ToEntityArray(Allocator.Temp);
            using var props = _props.ToEntityArray(Allocator.Temp);

            for (int index = 0; index < assignments.Count; index++)
            {
                var assignment = assignments[index];
                if (assignment.LiveProp == Entity.Null)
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
                    assignment.LiveProp = prop;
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
                _matches[index] = new Match { Node = node, Lane = lane, Prop = GetLiveProp(assignment) };
            }
        }

        private bool IsLive(Entity entity) => EntityManager.Exists(entity)
            && !EntityManager.HasComponent<Deleted>(entity) && !EntityManager.HasComponent<Temp>(entity);

        private bool CanTrackProp(Entity prop) => prop != Entity.Null && IsLive(prop)
            && EntityManager.HasComponent<TrafficLight>(prop) && EntityManager.HasComponent<Transform>(prop);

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

        private bool TryGetState(Match match, Assignment assignment, out LightState state)
        {
            state = LightState.None;
            var lights = EntityManager.GetComponentData<TrafficLights>(match.Node);
            if (assignment.movement)
            {
                if (!LaneMatches(match.Lane, assignment)) return false;
                var signal = EntityManager.GetComponentData<LaneSignal>(match.Lane);
                state = signal.m_Signal switch
                {
                    LaneSignalType.Go => LightState.Green,
                    LaneSignalType.SafeStop => LightState.Yellow,
                    LaneSignalType.Yield => LightState.Red | LightState.Yellow,
                    LaneSignalType.Stop => LightState.Red,
                    _ => LightState.None
                };
                return true;
            }

            if (assignment.phaseIndex >= lights.m_SignalGroupCount) return false;
            ushort mask = (ushort)(1 << assignment.phaseIndex);
            LightState initial = lights.m_CurrentSignalGroup == assignment.phaseIndex + 1 ? LightState.Green : LightState.Red;
            var phase = new TrafficLight { m_GroupMask0 = mask, m_State = initial };
            TrafficLightSystem.UpdateTrafficLightState(lights, ref phase);
            state = (LightState)((ushort)phase.m_State & 0xf);
            return true;
        }
    }

    public partial class RestoreTrafficLightSystem : GameSystemBase
    {
        protected override void OnUpdate()
        {
            var mirror = World.GetExistingSystemManaged<PropSignalMirrorSystem>();
            mirror?.Restore();
            if (World.GetExistingSystemManaged<UpdateSystem>().currentPhase == SystemUpdatePhase.Serialize)
            {
                mirror?.TrackPropPositions();
                AssignmentStore.FlushPropPositions();
            }
        }
    }
}
