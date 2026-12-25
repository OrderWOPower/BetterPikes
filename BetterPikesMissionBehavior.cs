using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BetterPikes
{
	public class BetterPikesMissionBehavior : MissionBehavior
	{
		private readonly ActionIndexCache _readyThrustActionIndex, _guardUpActionIndex;
		private readonly Dictionary<Agent, BetterPikesAgentComponent> _agentComponents;

		public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

		public BetterPikesMissionBehavior()
		{
			_readyThrustActionIndex = ActionIndexCache.Create("act_ready_thrust_pike");
			_guardUpActionIndex = ActionIndexCache.Create("act_guard_up_pike");
			_agentComponents = new Dictionary<Agent, BetterPikesAgentComponent>();
		}

		public override void OnAgentBuild(Agent agent, Banner banner)
		{
			if (agent.IsHuman)
			{
				BetterPikesAgentComponent agentComponent = new BetterPikesAgentComponent(agent);

				agent.AddComponent(agentComponent);
				agent.SetHasOnAiInputSetCallback(true);

				_agentComponents.Add(agent, agentComponent);
			}
		}

		public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow) => _agentComponents.Remove(affectedAgent);

		public override void OnAgentPanicked(Agent affectedAgent)
		{
			if (affectedAgent.IsHuman && affectedAgent.IsActive() && (affectedAgent.GetCurrentAction(1) == _readyThrustActionIndex || affectedAgent.GetCurrentAction(1) == _guardUpActionIndex))
			{
				affectedAgent.SetActionChannel(1, ActionIndexCache.act_none, ignorePriority: true, blendInPeriod: 0.5f);
			}
		}

		public override void OnMissionTick(float dt)
		{
			foreach (BetterPikesAgentComponent agentComponent in _agentComponents.Values)
			{
				agentComponent.ForceWalking(false);
				agentComponent.ForceRunning(false);
			}

			foreach (Formation formation in Mission.Teams.SelectMany(team => team.FormationsIncludingSpecialAndEmpty))
			{
				if (BetterPikesHelper.IsPikeFormation(formation))
				{
					bool isTight = !formation.IsLoose, hasEnemy = formation.HasAnyEnemyFormationsThatIsNotEmpty(), isEnemyNearby = BetterPikesHelper.IsEnemyNearby(formation);
					bool shouldAlwaysReadyPikes = (formation.ArrangementOrder == ArrangementOrder.ArrangementOrderCircle || formation.ArrangementOrder == ArrangementOrder.ArrangementOrderSquare) && formation.CachedCurrentVelocity.LengthSquared < 1;
					float formationWidth = formation.Width, formationDepth = formation.Depth;
					float formationDiagonal = MathF.Sqrt((formationWidth * formationWidth) + (formationDepth * formationDepth));
					float unitSpacing = formation.UnitSpacing, meanRotation = float.NaN;
					Vec2 formationPosition = formation.CachedAveragePosition, formationDirection = formation.CurrentDirection;
					Formation.FormationIntegrityDataGroup cachedFormationIntegrityData = formation.CachedFormationIntegrityData;
					IEnumerable<Agent> nearbyPikemen = Mission.GetNearbyAllyAgents(formationPosition, (formationDiagonal / 2) + 1, formation.Team, new MBList<Agent>()).Where(agent => BetterPikesHelper.IsWieldingPike(agent));

					if (nearbyPikemen.Any())
					{
						meanRotation = nearbyPikemen.Average(agent => agent.MovementDirectionAsAngle).ToDegrees();
					}

					foreach (Agent agent in formation.GetUnitsWithoutDetachedOnes().Where(a => a.IsHuman && a.IsActive()))
					{
						Vec2 agentPosition = agent.Position.AsVec2;
						bool isAheadOfLastRank = BetterPikesHelper.IsAheadOfPosition(agentPosition, formationPosition, formationDirection, (-formationDepth / 2) - 1);
						bool isNearToFormation = BetterPikesHelper.IsNearToPosition(agentPosition, formationPosition, (formationDiagonal / 2) + 1);
						bool isWieldingPike = BetterPikesHelper.IsWieldingPike(agent);
						float agentRotation = agent.MovementDirectionAsAngle.ToDegrees();

						if (isTight)
						{
							if (_agentComponents.TryGetValue(agent, out BetterPikesAgentComponent agentComponent))
							{
								agentComponent.ForceWalking(hasEnemy && isAheadOfLastRank && isNearToFormation && !agent.InteractingWithAnyGameObject());
								agentComponent.ForceRunning(!isAheadOfLastRank || !isNearToFormation);
								agent.SetMaximumSpeedLimit(agent.GetMaximumForwardUnlimitedSpeed(), false);
							}

							if (agent.HumanAIComponent?.GetCurrentlyMovingGameObject() != null && !BetterPikesHelper.IsNearToPosition(agent.HumanAIComponent.GetCurrentlyMovingGameObject().GetUserFrameForAgent(agent).Origin.AsVec2, agentPosition, 5))
							{
								// Prevent the pikemen from picking up items that are further than 5m.
								agent.StopUsingGameObject();
							}
						}

						if (MBRandom.RandomFloat < 0.2f)
						{
							ActionIndexCache currentAction = agent.GetCurrentAction(1);

							if (((isEnemyNearby && isTight && isAheadOfLastRank) || shouldAlwaysReadyPikes) && isNearToFormation && isWieldingPike && agent.IsAIControlled && !agent.IsDoingPassiveAttack)
							{
								agent.GetFormationFileAndRankInfo(out _, out int rankIndex);

								// Make the pikemen ready their pikes in different positions.
								if (rankIndex < 5)
								{
									if (currentAction != _readyThrustActionIndex)
									{
										// Make the first five ranks ready their pikes for a thrust.
										agent.SetActionChannel(1, _readyThrustActionIndex, startProgress: MBRandom.RandomFloat);
									}
								}
								else
								{
									if (currentAction != _guardUpActionIndex)
									{
										// Make the sixth rank onwards ready their pikes at an angle.
										agent.SetActionChannel(1, _guardUpActionIndex, startProgress: MBRandom.RandomFloat);
									}
								}
							}
							else
							{
								if (currentAction == _readyThrustActionIndex || currentAction == _guardUpActionIndex)
								{
									agent.SetActionChannel(1, ActionIndexCache.act_none, ignorePriority: true, blendInPeriod: 0.5f);
								}
							}
						}

						if (isWieldingPike)
						{
							if (isEnemyNearby && agent.IsAIControlled)
							{
								if (unitSpacing == 0)
								{
									// Ensure that the pikemen maintain their formation.
									agent.SetFormationIntegrityData(formation.GetCurrentGlobalPositionOfUnit(agent, true), formationDirection, cachedFormationIntegrityData.AverageVelocityExcludeFarAgents, cachedFormationIntegrityData.AverageMaxUnlimitedSpeedExcludeFarAgents, cachedFormationIntegrityData.DeviationOfPositionsExcludeFarAgents, true);
								}

								if (isTight && isNearToFormation && !float.IsNaN(meanRotation) && !BetterPikesSettings.Instance.CanPikemenTurnSideways)
								{
									float angularDifference = meanRotation - agentRotation, targetRotation = float.NaN;

									angularDifference = ((((angularDifference + 180) % 360) + 360) % 360) - 180;

									// Prevent the pikemen from turning sideways when in pike formation.
									if (angularDifference > 15 && angularDifference <= 20)
									{
										targetRotation = meanRotation - 15;
									}
									else if (angularDifference > 20)
									{
										targetRotation = agentRotation + 5;
									}
									else if (angularDifference < -15 && angularDifference >= -20)
									{
										targetRotation = meanRotation + 15;
									}
									else if (angularDifference < -20)
									{
										targetRotation = agentRotation - 5;
									}

									if (!float.IsNaN(targetRotation))
									{
										agent.SetMovementDirection(Vec2.FromRotation(targetRotation.ToRadians()));
									}
								}
							}

							if (unitSpacing == 0 && (agent.GetCurrentActionType(1) == Agent.ActionCodeType.ReadyMelee || agent.GetCurrentActionType(1) == Agent.ActionCodeType.ReleaseMelee) && BetterPikesSettings.Instance.DoPikesHaveCollision)
							{
								WeaponDesignElement handle = BetterPikesHelper.GetWieldedWeapon(agent).Item.WeaponDesign.UsedPieces[2];
								// Find the frame of the agent's main hand.
								MatrixFrame mainHandFrame = agent.AgentVisuals.GetGlobalFrame().TransformToParent(agent.AgentVisuals.GetSkeleton().GetBoneEntitialFrame(agent.Monster.MainHandItemBoneIndex));
								MatrixFrame handleBottomFrame = new MatrixFrame(mainHandFrame.rotation, mainHandFrame.origin).Elevate(handle.ScaledPieceOffset + (handle.ScaledLength * 0.3f));
								MatrixFrame handleTopFrame = new MatrixFrame(handleBottomFrame.rotation, handleBottomFrame.origin).Elevate(handle.ScaledLength * 0.1f);
								// Get the closest agent colliding with the pike handle.
								Agent collidedAgent = Mission.RayCastForClosestAgent(handleBottomFrame.origin, handleTopFrame.origin, -1, 0.04f, out _);

								if (collidedAgent != null && collidedAgent.IsHuman && collidedAgent.IsEnemyOf(agent) && !collidedAgent.HasMount)
								{
									// Push the collided agent away from the pike handle.
									collidedAgent.TeleportToPosition(collidedAgent.Position + (mainHandFrame.rotation.u * 0.03f));
								}
							}
						}
					}
				}
				else
				{
					foreach (Agent agent in formation.GetUnitsWithoutDetachedOnes().Where(a => a.IsHuman && a.IsActive() && (a.GetCurrentAction(1) == _readyThrustActionIndex || a.GetCurrentAction(1) == _guardUpActionIndex)))
					{
						agent.SetActionChannel(1, ActionIndexCache.act_none, ignorePriority: true, blendInPeriod: 0.5f);
					}
				}
			}
		}
	}
}
