using System.Linq;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BetterPikes
{
	[HarmonyPatch(typeof(Formation))]
	public class BetterPikesFormation
	{
		public static void Prefix1(Formation __instance, ref MovementOrder input)
		{
			Formation formation = __instance;

			if (BetterPikesHelper.IsPikeFormation(formation) && formation.IsAIControlled && formation.CachedClosestEnemyFormation != null)
			{
				Formation closestAllyFormation = Mission.Current.Teams.Where(t => t.IsFriendOf(formation.Team)).SelectMany(t => t.FormationsIncludingSpecialAndEmpty).Where(f => f != formation).MinBy(f => f.CachedAveragePosition.DistanceSquared(formation.CachedAveragePosition));
				WorldPosition formationPosition = formation.CachedMedianPosition, targetPosition = formation.CreateNewOrderWorldPosition(WorldPosition.WorldPositionEnforcedCache.None);
				bool isNearToTarget = BetterPikesHelper.IsNearToPosition(formation.OrderPosition, formation.CachedAveragePosition, formation.Width / 2);
				bool isAllyNearby = closestAllyFormation != null && BetterPikesHelper.IsNearToPosition(formation.CachedAveragePosition, closestAllyFormation.CachedAveragePosition, (formation.Width / 2) + (closestAllyFormation.Width / 2));
				bool isAheadOfAlly = closestAllyFormation != null && BetterPikesHelper.IsAheadOfPosition(formation.CachedAveragePosition, closestAllyFormation.CachedAveragePosition, closestAllyFormation.CurrentDirection, 0);
				bool isThreatenedByCavalry = BetterPikesHelper.IsThreatenedByCavalry(formation), isDisorganized = formation.CachedFormationIntegrityData.DeviationOfPositionsExcludeFarAgents >= 0.3f;
				bool isUnderSignificantRangedAttack = formation.QuerySystem.IsUnderRangedAttack && formation.QuerySystem.UnderRangedAttackRatio >= 0.1f, isEnemyNearby = BetterPikesHelper.IsEnemyNearby(formation);
				bool hasFarAgents = formation.HasUnitsWithCondition(agent => !BetterPikesHelper.IsNearToPosition(agent.Position.AsVec2, formation.CachedAveragePosition, (formation.Width / 2) + 1));
				bool hasStraightPathToTarget, hasMovingAgents = formation.HasUnitsWithCondition(agent => agent.MovementVelocity.LengthSquared > 0);
				bool hasObstructedAgents = formation.HasUnitsWithCondition(agent => !agent.CanMoveDirectlyToPosition(formation.GetCurrentGlobalPositionOfUnit(agent, true)));

				Mission.Current.Scene.GetPathDistanceBetweenPositions(ref formationPosition, ref targetPosition, 0f, out float pathDistance);
				hasStraightPathToTarget = pathDistance * pathDistance < formation.CachedAveragePosition.DistanceSquared(formation.OrderPosition) * 1.1f;

				// Ensure that the pikemen do not clip into a friendly formation when holding their position.
				if (!isNearToTarget && (!isAllyNearby || !isAheadOfAlly || isThreatenedByCavalry))
				{
					targetPosition = formationPosition;
					targetPosition.SetVec2(targetPosition.AsVec2 + (formation.CurrentDirection * formation.Depth / 2));
				}

				if (isThreatenedByCavalry)
				{
					// If the formation is threatened by cavalry, make the pikemen hold their position.
					input = hasFarAgents || hasMovingAgents ? MovementOrder.MovementOrderMove(targetPosition) : MovementOrder.MovementOrderStop;
				}
				else if (isDisorganized && !isUnderSignificantRangedAttack && !isEnemyNearby && hasStraightPathToTarget && hasMovingAgents && !hasObstructedAgents)
				{
					// If the formation is disorganized, make the pikemen hold their position.
					input = MovementOrder.MovementOrderMove(targetPosition);
				}
				else
				{
					// Else, make the pikemen advance.
					input = MovementOrder.MovementOrderAdvance;
				}
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch("SetArrangementOrder")]
		public static void Prefix2(Formation __instance, ref ArrangementOrder order)
		{
			Formation formation = __instance;

			if (BetterPikesHelper.IsPikeFormation(formation) && formation.IsAIControlled && formation.CachedClosestEnemyFormation != null)
			{
				if (BetterPikesHelper.IsThreatenedByCavalry(formation))
				{
					// If the formation is threatened by cavalry, make the pikemen form a circle.
					order = ArrangementOrder.ArrangementOrderCircle;
				}
				else if (formation.GetCountOfUnitsWithCondition(agent => Mission.Current.GetNearbyAllyAgents(agent.Position.AsVec2, 1, agent.Team, new MBList<Agent>()).Any(allyAgent => allyAgent?.Formation != formation)) < formation.CountOfUnits / 20f || BetterPikesHelper.IsEnemyNearby(formation))
				{
					// Else, make the pikemen form a shield wall.
					order = ArrangementOrder.ArrangementOrderShieldWall;
				}
				else
				{
					// Allow agents from friendly formations to weave through the pikemen.
					order = ArrangementOrder.ArrangementOrderLine;
				}
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch("SetFormOrder")]
		public static void Prefix3(Formation __instance, ref FormOrder order)
		{
			Formation formation = __instance;

			if (BetterPikesHelper.IsPikeFormation(formation) && formation.IsAIControlled && formation.CachedClosestEnemyFormation != null)
			{
				// If the formation is threatened by cavalry, make the pikemen form a wide formation. Else, make the pikemen form a deep formation.
				order = BetterPikesHelper.IsThreatenedByCavalry(formation) ? FormOrder.FormOrderWide : FormOrder.FormOrderDeep;
			}
		}

		[HarmonyPatch("SetControlledByAI")]
		public static void Postfix(Formation __instance, bool isControlledByAI)
		{
			Formation formation = __instance;

			if (BetterPikesHelper.IsPikeFormation(formation))
			{
				if (isControlledByAI)
				{
					formation.SetArrangementOrder(ArrangementOrder.ArrangementOrderShieldWall);
					formation.SetFormOrder(FormOrder.FormOrderDeep);
				}
				else
				{
					formation.ApplyActionOnEachUnit(delegate (Agent agent)
					{
						agent.ClearTargetFrame();
					});
				}
			}
		}
	}
}
