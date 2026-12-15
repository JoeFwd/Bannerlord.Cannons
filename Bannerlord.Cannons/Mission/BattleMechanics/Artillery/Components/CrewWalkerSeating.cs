using System.Collections.Generic;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.Cannons.BattleMechanics.Artillery.Components
{
    /// <summary>
    /// Seats a crew man who has stood next to his standing point without reaching it. A walking AI
    /// may only use a point from within 0.5 m (Agent.GetInteractionDistanceToUsable); at a gun whose
    /// ammo point sits against the pile, the carrier stopped 0.6 m short, held the point for the rest
    /// of the battle, and the gun never reloaded (DADG siege run 101: Newcastle, Brougham).
    /// </summary>
    public class CrewWalkerSeating
    {
        // 1.5 m left a Lancaster reloader stalled 1.96 m from his point on the same face (run 101 RR24).
        private const float SeatRadius = 2.5f;
        private const float HeightBand = 1f;
        private const float StallSeconds = 2f;

        private readonly Dictionary<StandingPoint, (Agent Agent, float Since)> _nextTo = new();

        public void Tick(UsableMachine machine)
        {
            var now = Mission.Current.CurrentTime;

            foreach (var point in machine.StandingPoints)
            {
                var mover = point.HasAIMovingTo ? point.MovingAgent : null;

                if (mover == null || !IsNextTo(mover, point))
                {
                    _nextTo.Remove(point);
                    continue;
                }

                if (!_nextTo.TryGetValue(point, out var nextTo) || nextTo.Agent != mover)
                {
                    _nextTo[point] = (mover, now);
                    continue;
                }

                if (now - nextTo.Since >= StallSeconds)
                {
                    _nextTo.Remove(point);
                    Seat(point, mover);
                }
            }
        }

        private static bool IsNextTo(Agent mover, StandingPoint point)
        {
            var at = point.GameEntity.GlobalPosition;

            return mover.Position.AsVec2.DistanceSquared(at.AsVec2) <= SeatRadius * SeatRadius &&
                   MathF.Abs(mover.Position.z - at.z) <= HeightBand;
        }

        private static void Seat(StandingPoint point, Agent mover)
        {
            if (point.IsDisabled || point.HasUser || mover.IsPaused || mover.IsUsingGameObject || !mover.CanUseObject(point))
            {
                return;
            }

            mover.UseGameObject(point);
            mover.SetScriptedFlags(mover.GetScriptedFlags() & ~point.DisableScriptedFrameFlags);
            Debug.Print($"[cannon-crew] seated agent {mover.Index} at {point.GameEntity.Name} {point.GameEntity.GlobalPosition} from {mover.Position}");
        }
    }
}
