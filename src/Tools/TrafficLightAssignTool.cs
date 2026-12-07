using System.Collections.Generic;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using TrafficLightAssigner.Data;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using SubLane = Game.Net.SubLane;
using Transform = Game.Objects.Transform;

namespace TrafficLightAssigner.Tools
{
    public partial class TrafficLightAssignTool : ToolBaseSystem
    {
        private readonly List<LaneMovement> _movements = new List<LaneMovement>();
        private OverlayRenderSystem _overlay;
        private PrefabSystem _prefabs;
        private Entity _node;

        public override string toolID => "TrafficLightAssigner.Tool";
        internal IReadOnlyList<LaneMovement> Movements => _movements;
        internal bool HasSelection => _node != Entity.Null;
        internal int SelectedMovement { get; private set; }

        protected override void OnCreate()
        {
            base.OnCreate();
            _prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            _overlay = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
        }

        protected override void OnStartRunning()
        {
            base.OnStartRunning();
            applyAction.shouldBeEnabled = true;
            secondaryApplyAction.shouldBeEnabled = true;
            cancelAction.shouldBeEnabled = true;
        }

        protected override void OnStopRunning()
        {
            ClearSelection();
            base.OnStopRunning();
        }

        public override void InitializeRaycast()
        {
            base.InitializeRaycast();
            m_ToolRaycastSystem.typeMask = HasSelection ? TypeMask.StaticObjects : TypeMask.Net;
            m_ToolRaycastSystem.netLayerMask = Layer.Road | Layer.PublicTransportRoad;
            m_ToolRaycastSystem.raycastFlags |= RaycastFlags.SubElements;
        }

        public override PrefabBase GetPrefab() => null;
        public override bool TrySetPrefab(PrefabBase prefab) => false;

        protected override JobHandle OnUpdate(JobHandle inputDeps)
        {
            if (!AssignmentStore.CanEdit || cancelAction.WasPressedThisFrame())
            {
                if (HasSelection) ClearSelection();
                else m_ToolSystem.activeTool = World.GetOrCreateSystemManaged<DefaultToolSystem>();
                return inputDeps;
            }

            bool apply = applyAction.WasPressedThisFrame();
            bool cycle = secondaryApplyAction.WasPressedThisFrame();
            if (!HasSelection && !apply) return inputDeps;
            inputDeps.Complete();

            if (HasSelection)
            {
                if (!IsIntersection(_node) ||
                    (_movements.Count > 0 && !LaneMovement.TryRead(EntityManager, _movements[SelectedMovement].Entity, out _)))
                {
                    ClearSelection();
                    return default;
                }

                if (cycle && _movements.Count > 0) SelectMovement((SelectedMovement + 1) % _movements.Count);
                if (apply && GetRaycastResult(out Entity owner, out RaycastHit hit))
                {
                    Entity prop = IsProp(hit.m_HitEntity) ? hit.m_HitEntity : owner;
                    if (IsProp(prop) && _movements.Count > 0) Assign(prop);
                }

                DrawMovement();
            }
            else if (apply && GetRaycastResult(out Entity owner, out RaycastHit hit))
            {
                Entity node = FindNode(owner, hit);
                if (node != Entity.Null) SelectNode(node);
            }

            return default;
        }

        internal void ClearSelection()
        {
            _node = Entity.Null;
            _movements.Clear();
            SelectedMovement = 0;
        }

        internal void SelectMovement(int index)
        {
            if (index >= 0 && index < _movements.Count) SelectedMovement = index;
        }

        private Entity FindNode(Entity owner, RaycastHit hit)
        {
            if (IsIntersection(hit.m_HitEntity)) return hit.m_HitEntity;
            if (IsIntersection(owner)) return owner;
            if (!EntityManager.HasComponent<Edge>(owner)) return Entity.Null;

            var edge = EntityManager.GetComponentData<Edge>(owner);
            // A road hit can represent the junction at its nearest endpoint.
            Entity node = hit.m_CurvePosition < 0.5f ? edge.m_Start : edge.m_End;
            return IsIntersection(node) && math.distancesq(NodePosition(node), hit.m_HitPosition) <= 24f * 24f
                ? node : Entity.Null;
        }

        private bool IsIntersection(Entity entity) => EntityManager.HasComponent<Node>(entity)
            && EntityManager.HasComponent<TrafficLights>(entity) && EntityManager.HasBuffer<SubLane>(entity)
            && !EntityManager.HasComponent<Deleted>(entity) && !EntityManager.HasComponent<Temp>(entity);

        private bool IsProp(Entity entity) => EntityManager.HasComponent<TrafficLight>(entity)
            && EntityManager.HasComponent<Transform>(entity) && EntityManager.HasComponent<PrefabRef>(entity)
            && !EntityManager.HasComponent<Deleted>(entity) && !EntityManager.HasComponent<Temp>(entity);

        private float3 NodePosition(Entity node) => EntityManager.GetComponentData<Node>(node).m_Position;

        private void SelectNode(Entity node)
        {
            _node = node;
            foreach (var subLane in EntityManager.GetBuffer<SubLane>(node, true))
                if (LaneMovement.TryRead(EntityManager, subLane.m_SubLane, out var movement)) _movements.Add(movement);

            _movements.Sort((left, right) =>
            {
                int result = left.Approach.CompareTo(right.Approach);
                if (result == 0) result = left.Turn.CompareTo(right.Turn);
                if (result == 0) result = left.Exit.CompareTo(right.Exit);
                if (result == 0) result = left.Curve.a.x.CompareTo(right.Curve.a.x);
                if (result == 0) result = left.Curve.a.z.CompareTo(right.Curve.a.z);
                if (result == 0) result = left.Curve.d.x.CompareTo(right.Curve.d.x);
                return result == 0 ? left.Curve.d.z.CompareTo(right.Curve.d.z) : result;
            });
        }

        private void Assign(Entity prop)
        {
            var selected = _movements[SelectedMovement];
            if (!LaneMovement.TryRead(EntityManager, selected.Entity, out var movement)) return;

            var prefab = EntityManager.GetComponentData<PrefabRef>(prop).m_Prefab;
            if (!EntityManager.HasComponent<PrefabData>(prefab)) return;
            string prefabName = _prefabs.GetPrefabName(prefab);
            if (string.IsNullOrEmpty(prefabName)) return;
            var transform = EntityManager.GetComponentData<Transform>(prop);
            float3 node = NodePosition(_node);
            AssignmentStore.Assign(new Assignment
            {
                movement = true,
                nodeX = node.x, nodeY = node.y, nodeZ = node.z,
                laneStart = movement.Curve.a, laneEnd = movement.Curve.d,
                approach = movement.Approach, exit = movement.Exit, turn = movement.Turn,
                propX = transform.m_Position.x, propY = transform.m_Position.y, propZ = transform.m_Position.z,
                propRotY = math.degrees(math.Euler(transform.m_Rotation).y),
                propPrefab = prefabName
            });
        }

        private void DrawMovement()
        {
            if (_movements.Count == 0) return;
            var curve = _movements[SelectedMovement].Curve;
            var buffer = _overlay.GetBuffer(out JobHandle dependencies);
            dependencies.Complete();
            var color = new UnityEngine.Color(0.15f, 0.82f, 1f, 0.95f);
            buffer.DrawCurve(color, curve, 0.5f);
            buffer.DrawCircle(color, curve.d, 1f);
        }
    }
}
