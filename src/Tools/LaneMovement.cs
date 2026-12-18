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
        // Stored in the existing movement field alongside the four vehicle turns.
        internal const int Crosswalk = 4;

        internal Entity Entity;
        internal Bezier4x3 Curve;
        internal int Approach;
        internal int Exit;
        internal int Turn;
        internal bool IsCrosswalk => Turn == Crosswalk;

        internal static bool TryRead(EntityManager manager, Entity lane, out LaneMovement movement)
        {
            movement = default;
            if (!manager.HasComponent<LaneSignal>(lane) || !manager.HasComponent<Curve>(lane)
                || manager.HasComponent<MasterLane>(lane)
                || manager.HasComponent<SecondaryLane>(lane) || manager.HasComponent<Deleted>(lane)
                || manager.HasComponent<Temp>(lane)) return false;

            int turn;
            if (manager.HasComponent<PedestrianLane>(lane))
            {
                var flags = manager.GetComponentData<PedestrianLane>(lane).m_Flags;
                if ((flags & PedestrianLaneFlags.Crosswalk) == 0) return false;
                turn = Crosswalk;
            }
            else
            {
                if (!manager.HasComponent<CarLane>(lane)) return false;
                var flags = manager.GetComponentData<CarLane>(lane).m_Flags;
                if ((flags & CarLaneFlags.Forbidden) != 0) return false;
                turn = TurnFromFlags(flags);
            }

            var curve = manager.GetComponentData<Curve>(lane).m_Bezier;
            int approach = Bearing(-MathUtils.StartTangent(curve).xz);
            int exit = Bearing(MathUtils.EndTangent(curve).xz);
            if (turn == Crosswalk && approach > exit) (approach, exit) = (exit, approach);
            movement = new LaneMovement
            {
                Entity = lane,
                Curve = curve,
                Approach = approach,
                Exit = exit,
                Turn = turn
            };
            return true;
        }

        internal bool SameDirection(LaneMovement other) =>
            Approach == other.Approach && Exit == other.Exit && Turn == other.Turn;

        internal static int Compare(LaneMovement left, LaneMovement right)
        {
            int result = left.IsCrosswalk.CompareTo(right.IsCrosswalk);
            if (result == 0) result = left.Approach.CompareTo(right.Approach);
            if (result == 0) result = left.Turn.CompareTo(right.Turn);
            if (result == 0) result = left.Exit.CompareTo(right.Exit);
            if (result == 0) result = left.Curve.a.x.CompareTo(right.Curve.a.x);
            if (result == 0) result = left.Curve.a.z.CompareTo(right.Curve.a.z);
            if (result == 0) result = left.Curve.d.x.CompareTo(right.Curve.d.x);
            return result == 0 ? left.Curve.d.z.CompareTo(right.Curve.d.z) : result;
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
