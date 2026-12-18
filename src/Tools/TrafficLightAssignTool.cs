using System.Collections.Generic;
using Colossal.Mathematics;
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
using PedestrianLane = Game.Net.PedestrianLane;
using SubLane = Game.Net.SubLane;
using Transform = Game.Objects.Transform;

namespace TrafficLightAssigner.Tools
{
    public partial class TrafficLightAssignTool : ToolBaseSystem
    {
        private readonly List<LaneMovement> _movements = new List<LaneMovement>();
        private OverlayRenderSystem _overlay;
        private Entity _node;

        public override string toolID => "TrafficLightAssigner.Tool";
        internal IReadOnlyList<LaneMovement> Movements => _movements;
        internal Entity SelectedNode => _node;
        internal bool HasSelection => _node != Entity.Null;
        internal int SelectedMovement { get; private set; } = -1;

        protected override void OnCreate()
        {
            base.OnCreate();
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
            m_ToolRaycastSystem.typeMask = TypeMask.Net;
            if (HasSelection) m_ToolRaycastSystem.typeMask |= TypeMask.StaticObjects;
            m_ToolRaycastSystem.netLayerMask = Layer.Road | Layer.PublicTransportRoad;
            if (HasSelection) m_ToolRaycastSystem.netLayerMask |= Layer.Pathway;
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
                if (!IsIntersection(_node))
                {
                    ClearSelection();
                    return default;
                }

                if (SelectedMovement >= 0
                    && !LaneMovement.TryRead(EntityManager, _movements[SelectedMovement].Entity, out _))
                    SelectNode(_node);

                if (cycle && _movements.Count > 0) SelectMovement((SelectedMovement + 1) % _movements.Count);

                int hovered = -1;
                if (GetRaycastResult(out Entity owner, out RaycastHit hit))
                {
                    Entity prop = IsProp(hit.m_HitEntity) ? hit.m_HitEntity : owner;
                    if (IsProp(prop))
                    {
                        if (apply && SelectedMovement >= 0) Assign(prop);
                    }
                    else if (IsNetworkHit(owner) || IsNetworkHit(hit.m_HitEntity))
                    {
                        hovered = PickMovement(hit);
                        if (apply) SelectMovement(hovered);
                    }
                }

                DrawMovements(hovered);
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
            SelectedMovement = -1;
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

        private bool IsNetworkHit(Entity entity) => EntityManager.HasComponent<Node>(entity)
            || EntityManager.HasComponent<Edge>(entity) || EntityManager.HasComponent<PedestrianLane>(entity);

        private bool IsProp(Entity entity) => EntityManager.HasComponent<TrafficLight>(entity)
            && EntityManager.HasComponent<Transform>(entity) && EntityManager.HasComponent<PrefabRef>(entity)
            && !EntityManager.HasComponent<Deleted>(entity) && !EntityManager.HasComponent<Temp>(entity);

        private float3 NodePosition(Entity node) => EntityManager.GetComponentData<Node>(node).m_Position;

        private void SelectNode(Entity node)
        {
            ClearSelection();
            _node = node;
            foreach (var subLane in EntityManager.GetBuffer<SubLane>(node, true))
                if (LaneMovement.TryRead(EntityManager, subLane.m_SubLane, out var movement)) _movements.Add(movement);

            _movements.Sort(LaneMovement.Compare);
        }

        private void Assign(Entity prop)
        {
            var selected = _movements[SelectedMovement];
            if (!LaneMovement.TryRead(EntityManager, selected.Entity, out var movement)) return;

            AssignmentStore.Assign(new Assignment
            {
                movement = true,
                entityBound = true,
                Node = _node,
                Lane = movement.Entity,
                Prop = prop,
                approach = movement.Approach, exit = movement.Exit, turn = movement.Turn,
                laneNumber = LaneNumber(SelectedMovement)
            });
        }

        internal int LaneNumber(int index)
        {
            int number = 1;
            for (int i = index - 1; i >= 0 && _movements[i].SameDirection(_movements[index]); i--) number++;
            return number;
        }

        private int PickMovement(RaycastHit hit)
        {
            const int samples = 16;
            const float maxDistance = 2.5f;
            int best = -1;
            float bestDistance = maxDistance * maxDistance;

            for (int i = 0; i < _movements.Count; i++)
            {
                if (_movements[i].Entity == hit.m_HitEntity) return i;
                var curve = _movements[i].Curve;
                float3 previous = curve.a;
                for (int j = 1; j <= samples; j++)
                {
                    float3 next = MathUtils.Position(curve, (float)j / samples);
                    float3 segment = next - previous;
                    float t = math.saturate(math.dot(hit.m_HitPosition - previous, segment)
                        / math.max(math.lengthsq(segment), 0.0001f));
                    float distance = math.distancesq(hit.m_HitPosition, previous + segment * t);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = i;
                    }
                    previous = next;
                }
            }

            return best;
        }

        private void DrawMovements(int hovered)
        {
            if (_movements.Count == 0) return;
            var buffer = _overlay.GetBuffer(out JobHandle dependencies);
            dependencies.Complete();

            var preview = new UnityEngine.Color(0.25f, 0.68f, 0.85f, 0.45f);
            var crossingPreview = new UnityEngine.Color(0.72f, 0.44f, 1f, 0.65f);
            if (SelectedMovement < 0 || hovered >= 0)
                for (int i = 0; i < _movements.Count; i++)
                    if (i != SelectedMovement && i != hovered)
                        buffer.DrawCurve(_movements[i].IsCrosswalk ? crossingPreview : preview, _movements[i].Curve, 0.18f);

            if (hovered >= 0 && hovered != SelectedMovement)
                buffer.DrawCurve(new UnityEngine.Color(1f, 0.8f, 0.28f, 0.95f), _movements[hovered].Curve, 0.4f);

            if (SelectedMovement < 0) return;
            var selected = _movements[SelectedMovement];
            var curve = selected.Curve;
            var color = new UnityEngine.Color(0.15f, 0.82f, 1f, 0.95f);
            buffer.DrawCurve(color, curve, 0.5f);
            buffer.DrawCircle(color, selected.IsCrosswalk ? MathUtils.Position(curve, 0.5f) : curve.d, 1f);
        }
    }
}
