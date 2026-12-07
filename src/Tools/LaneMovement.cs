using Colossal.Mathematics;
using Game.Common;
using Game.Net;
using Game.Tools;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficLightAssigner.Tools
{
    internal struct LaneMovement
    {
        internal Entity Entity;
        internal Bezier4x3 Curve;
        internal int Approach;
        internal int Exit;
        internal int Turn;

        internal static bool TryRead(EntityManager manager, Entity lane, out LaneMovement movement)
        {
            movement = default;
            if (!manager.HasComponent<LaneSignal>(lane) || !manager.HasComponent<CarLane>(lane)
                || !manager.HasComponent<Curve>(lane) || manager.HasComponent<MasterLane>(lane)
                || manager.HasComponent<SecondaryLane>(lane) || manager.HasComponent<Deleted>(lane)
                || manager.HasComponent<Temp>(lane)) return false;

            var flags = manager.GetComponentData<CarLane>(lane).m_Flags;
            if ((flags & CarLaneFlags.Forbidden) != 0) return false;
            var curve = manager.GetComponentData<Curve>(lane).m_Bezier;
            movement = new LaneMovement
            {
                Entity = lane,
                Curve = curve,
                Approach = Bearing(-MathUtils.StartTangent(curve).xz),
                Exit = Bearing(MathUtils.EndTangent(curve).xz),
                Turn = TurnFromFlags(flags)
            };
            return true;
        }

        private static int Bearing(float2 direction)
        {
            return ((int)math.round(math.atan2(direction.x, direction.y) * (4f / math.PI)) + 8) % 8;
        }

        private static int TurnFromFlags(CarLaneFlags flags)
        {
            if ((flags & (CarLaneFlags.UTurnLeft | CarLaneFlags.UTurnRight)) != 0) return 3;
            if ((flags & (CarLaneFlags.TurnLeft | CarLaneFlags.GentleTurnLeft)) != 0) return 1;
            if ((flags & (CarLaneFlags.TurnRight | CarLaneFlags.GentleTurnRight)) != 0) return 2;
            return 0;
        }
    }
}
