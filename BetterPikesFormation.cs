using System.Linq;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine;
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
				bool isThreatenedByCavalry = BetterPikesHelper.IsThreatenedByCavalry(formation);
				bool isDisorganized = formation.CachedFormationIntegrityData.DeviationOfPositionsExcludeFarAgents >= 0.3f, isEnemyNearby = BetterPikesHelper.IsEnemyNearby(formation);
				bool isUnderSignificantRangedAttack = formation.QuerySystem.IsUnderRangedAttack && formation.QuerySystem.UnderRangedAttackRatio >= 0.1f;
				bool hasMovingAgents = formation.HasUnitsWithCondition(agent => agent.MovementVelocity.LengthSquared > 0);
				bool hasObstructedAgents = formation.HasUnitsWithCondition(agent => !agent.CanMoveDirectlyToPosition(formation.GetOrderPositionOfUnit(agent).AsVec2));
				bool hasFarAgents = formation.HasUnitsWithCondition(agent => !BetterPikesHelper.IsNearToPosition(agent.Position.AsVec2, formation.CachedAveragePosition, (formation.Width / 2) + 1));
				bool shouldReorganize = isDisorganized && !isEnemyNearby && !isUnderSignificantRangedAttack && hasMovingAgents && !hasObstructedAgents;
				WorldPosition holdPosition = formation.CreateNewOrderWorldPosition(WorldPosition.WorldPositionEnforcedCache.None);

				if (!BetterPikesHelper.IsNearToPosition(formation.OrderPosition, formation.CachedAveragePosition, formation.Width / 2))
				{
					float holdDistance = formation.Depth / 2;
					Formation closestAllyFormation = Mission.Current.Teams.Where(t => t.IsFriendOf(formation.Team)).SelectMany(t => t.FormationsIncludingSpecialAndEmpty).Where(f => f != formation).MinBy(f => f.CachedAveragePosition.DistanceSquared(formation.CachedAveragePosition));

					if (closestAllyFormation != null && BetterPikesHelper.IsNearToPosition(formation.CachedAveragePosition, closestAllyFormation.CachedAveragePosition, (formation.Width / 2) + (closestAllyFormation.Width / 2)))
					{
						// Ensure that the pikemen do not clip into a friendly formation when holding their position.
						holdDistance += BetterPikesHelper.IsAheadOfPosition(formation.CachedAveragePosition, closestAllyFormation.CachedAveragePosition, closestAllyFormation.CurrentDirection, 0) ? formation.Depth : -formation.Depth;
					}

					holdPosition = formation.CachedMedianPosition;
					holdPosition.SetVec2(holdPosition.AsVec2 + (formation.CurrentDirection * holdDistance));
				}

				if (isThreatenedByCavalry)
				{
					// If the formation is threatened by cavalry, make the pikemen hold their position.
					input = hasMovingAgents || hasFarAgents ? MovementOrder.MovementOrderMove(holdPosition) : MovementOrder.MovementOrderStop;
				}
				else if (shouldReorganize)
				{
					// If the formation is disorganized, make the pikemen hold their position.
					input = MovementOrder.MovementOrderMove(holdPosition);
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
				// If the formation is threatened by cavalry, make the pikemen form a circle. Else, make the pikemen form a shield wall.
				order = BetterPikesHelper.IsThreatenedByCavalry(formation) ? ArrangementOrder.ArrangementOrderCircle : ArrangementOrder.ArrangementOrderShieldWall;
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
