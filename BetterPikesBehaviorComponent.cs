using HarmonyLib;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BetterPikes
{
	[HarmonyPatch(typeof(BehaviorComponent), "OnBehaviorActivated")]
	public class BetterPikesBehaviorComponent
	{
		[HarmonyPostfix]
		internal static void Postfix1(BehaviorComponent __instance)
		{
			Formation formation = __instance.Formation;

			if (BetterPikesHelper.IsPikeFormation(formation))
			{
				formation.ApplyActionOnEachUnit(delegate (Agent agent)
				{
					agent.ClearTargetFrame();
				});
			}
		}

		public static void Postfix2(BehaviorComponent __instance)
		{
			Formation formation = __instance.Formation;

			if (BetterPikesHelper.IsPikeFormation(formation))
			{
				bool hasEnemy = formation.HasAnyEnemyFormationsThatIsNotEmpty();

				if (hasEnemy)
				{
					if (formation.GetReadonlyMovementOrderReference() != MovementOrder.MovementOrderAdvance)
					{
						formation.SetMovementOrder(MovementOrder.MovementOrderAdvance);
					}

					if (formation.ArrangementOrder != ArrangementOrder.ArrangementOrderShieldWall)
					{
						formation.SetArrangementOrder(ArrangementOrder.ArrangementOrderShieldWall);
					}

					if (formation.FormOrder != FormOrder.FormOrderDeep)
					{
						formation.SetFormOrder(FormOrder.FormOrderDeep);
					}
				}

				if (formation.ArrangementOrder != ArrangementOrder.ArrangementOrderCircle)
				{
					float formationDepth = formation.Depth;
					Vec2 formationPosition = formation.CachedAveragePosition, formationDirection = formation.CurrentDirection;

					formation.ApplyActionOnEachUnit(delegate (Agent agent)
					{
						Vec2 agentPosition = agent.Position.AsVec2, currentPositionOfUnit = formation.GetCurrentGlobalPositionOfUnit(agent, true);
						bool isAheadOfFirstRank = BetterPikesHelper.IsAheadOfPosition(agentPosition, formationPosition, formationDirection, (formationDepth / 2) + 1);
						bool isAheadOfLastRank = BetterPikesHelper.IsAheadOfPosition(agentPosition, formationPosition, formationDirection, (-formationDepth / 2) - 1);

						if (hasEnemy && (isAheadOfFirstRank || !isAheadOfLastRank) && agent.CanBeAssignedForScriptedMovement() && agent.CanMoveDirectlyToPosition(currentPositionOfUnit) && agent.GetCurrentActionType(1) != Agent.ActionCodeType.Fall)
						{
							// Ensure that the pikemen maintain their formation.
							agent.SetTargetPosition(currentPositionOfUnit);
							agent.InvalidateTargetAgent();
						}
						else
						{
							agent.ClearTargetFrame();
						}
					});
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
