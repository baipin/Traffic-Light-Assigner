using Game;
using Game.Net;
using Game.Objects;
using Unity.Entities;
using Unity.Mathematics;
using TrafficLightAssigner.Data;

namespace TrafficLightAssigner.Systems
{
    /// <summary>
    /// Each frame group, for every assignment, reads the intersection's current
    /// signal phase and decides whether the assigned traffic light prop should show
    /// green (its phase is active) or red (it is not).
    ///
    /// Entities are resolved by position every ~1 s, so no entity indices are stored.
    /// </summary>
    public partial class PropSignalMirrorSystem : GameSystemBase
    {
        private const float ResolveIntervalSeconds = 1f;
        private float _timer;
        private Entity[] _nodes = new Entity[0];
        private Entity[] _props = new Entity[0];

        private EntityQuery _intersectionQuery;
        private EntityQuery _propQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            _intersectionQuery = GetEntityQuery(
                ComponentType.ReadOnly<TrafficLights>(),
                ComponentType.ReadOnly<Node>(),
                ComponentType.ReadOnly<Game.Objects.Transform>());
            _propQuery = GetEntityQuery(
                ComponentType.ReadOnly<Game.Prefabs.PrefabRef>(),
                ComponentType.ReadOnly<Game.Objects.Transform>());
        }

        protected override void OnUpdate()
        {
            if (AssignmentStore.All.Count == 0) return;

            _timer -= UnityEngine.Time.deltaTime;
            if (_timer <= 0f)
            {
                _timer = ResolveIntervalSeconds;
                ResolveEntities();
            }

            for (int i = 0; i < _nodes.Length && i < AssignmentStore.All.Count; i++)
            {
                if (_nodes[i] == Entity.Null || _props[i] == Entity.Null) continue;
                // Phase/state reading and prop writing are implemented in ApplyState.
                ApplyState(i);
            }
        }

        private void ResolveEntities()
        {
            var assignments = AssignmentStore.All;
            _nodes = new Entity[assignments.Count];
            _props = new Entity[assignments.Count];

            using var intersections = _intersectionQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
            using var props = _propQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

            for (int i = 0; i < assignments.Count; i++)
            {
                var a = assignments[i];
                _nodes[i] = FindByPosition(intersections, new float2(a.nodeX, a.nodeZ), 1f, false);
                _props[i] = FindByPosition(props, new float2(a.propX, a.propZ), 0.5f, true);
            }
        }

        private Entity FindByPosition(Unity.Collections.NativeArray<Entity> entities, float2 target, float tolerance, bool mustBeTrafficLightProp)
        {
            foreach (var e in entities)
            {
                if (mustBeTrafficLightProp)
                {
                    var prefab = EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(e).m_Prefab;
                    if (!EntityManager.HasComponent<Game.Prefabs.TrafficLightObject>(prefab)) continue;
                }
                var pos = EntityManager.GetComponentData<Game.Objects.Transform>(e).m_Position;
                if (math.distance(new float2(pos.x, pos.z), target) <= tolerance) return e;
            }
            return Entity.Null;
        }

        /// <summary>
        /// Names verified from Game.dll metadata:
        ///   Game.Net.TrafficLights { m_State: Game.Net.TrafficLightState, m_CurrentSignalGroup: byte, m_NextSignalGroup: byte }
        ///   Game.Objects.TrafficLight { m_State: Game.Objects.TrafficLightState (Red/Yellow/Green/...), m_GroupMask0/1: ushort }
        /// Assumption to verify in game: phaseIndex equals the signal group index as m_CurrentSignalGroup uses it.
        /// </summary>
        private void ApplyState(int index)
        {
            var assignment = AssignmentStore.All[index];
            Entity node = _nodes[index];
            Entity prop = _props[index];

            if (!EntityManager.HasComponent<Game.Net.TrafficLights>(node)) return;
            if (!EntityManager.HasComponent<Game.Objects.TrafficLight>(prop)) return;

            var signals = EntityManager.GetComponentData<Game.Net.TrafficLights>(node);
            var light = EntityManager.GetComponentData<Game.Objects.TrafficLight>(prop);

            bool phaseActive = signals.m_CurrentSignalGroup == assignment.phaseIndex;

            Game.Objects.TrafficLightState desired;
            if (!phaseActive)
            {
                desired = Game.Objects.TrafficLightState.Red;
            }
            else if (signals.m_State == Game.Net.TrafficLightState.Ending ||
                     signals.m_State == Game.Net.TrafficLightState.Changing)
            {
                desired = Game.Objects.TrafficLightState.Yellow;
            }
            else
            {
                desired = Game.Objects.TrafficLightState.Green;
            }

            if (light.m_State != desired)
            {
                light.m_State = desired;
                EntityManager.SetComponentData(prop, light);
            }
        }
    }
}
