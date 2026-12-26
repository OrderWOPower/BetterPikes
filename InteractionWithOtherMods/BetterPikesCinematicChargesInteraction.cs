using System.Reflection;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace BetterPikes.InteractionWithOtherMods
{
	public class BetterPikesCinematicChargesInteraction
	{
		[HarmonyPatch]
		[HarmonyPatchCategory("InteractionWithOtherMods")]
		public class BetterPikesCinematicChargesInteractionSprinting
		{
			private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("SprintAgentComponent"), "ShouldSprint");

			// Check whether Artem's Cinematic Charges is loaded.
			private static bool Prepare() => TargetMethod() != null;

			public static void Postfix(ref bool __result, Agent agent)
			{
				Formation formation = agent.Formation;

				if (BetterPikesHelper.IsPikeFormation(formation) && BetterPikesHelper.IsAheadOfPosition(agent.Position.AsVec2, formation.CachedAveragePosition, formation.CurrentDirection, 0) && !BetterPikesSettings.Instance.CanPikemenPerformCinematicCharges)
				{
					// Disable sprinting for pikemen.
					__result = false;
				}
			}
		}

		[HarmonyPatch]
		[HarmonyPatchCategory("InteractionWithOtherMods")]
		public class BetterPikesCinematicChargesInteractionGiving
		{
			private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("CinematicChargesAgentComponent"), "TryPerformCharge");

			// Check whether Artem's Cinematic Charges is loaded.
			private static bool Prepare() => TargetMethod() != null;

			private static bool Prefix(Agent agent)
			{
				if (BetterPikesHelper.IsPikeFormation(agent.Formation) && !BetterPikesSettings.Instance.CanPikemenPerformCinematicCharges)
				{
					// Disable cinematic charges for pikemen.
					return false;
				}

				return true;
			}
		}

		[HarmonyPatch]
		[HarmonyPatchCategory("InteractionWithOtherMods")]
		public class BetterPikesCinematicChargesInteractionReceiving
		{
			private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("CinematicChargesAgentComponent"), "IsChargeable");

			// Check whether Artem's Cinematic Charges is loaded.
			private static bool Prepare() => TargetMethod() != null;

			private static void Postfix(ref bool __result, Agent agent)
			{
				if (BetterPikesHelper.IsPikeFormation(agent.Formation) && !BetterPikesSettings.Instance.CanPikemenPerformCinematicCharges)
				{
					// Disable cinematic charges for pikemen.
					__result = false;
				}
			}
		}
	}
}
