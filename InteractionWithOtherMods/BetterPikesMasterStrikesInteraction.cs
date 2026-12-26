using System.Reflection;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace BetterPikes.InteractionWithOtherMods
{
	[HarmonyPatch]
	[HarmonyPatchCategory("InteractionWithOtherMods")]
	public class BetterPikesMasterStrikesInteraction
	{
		private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("MasterstrikesLogic"), "IsAgentPairEligibleForMasterstrike");

		// Check whether Artem's Master Strikes is loaded.
		private static bool Prepare() => TargetMethod() != null;

		private static void Postfix(ref bool __result, Agent a)
		{
			if (BetterPikesHelper.IsWieldingPike(a) && !BetterPikesSettings.Instance.CanPikemenPerformMasterStrikes)
			{
				// Disable master strikes for pikemen.
				__result = false;
			}
		}
	}
}
