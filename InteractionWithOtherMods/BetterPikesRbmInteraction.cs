using System.Reflection;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace BetterPikes.InteractionWithOtherMods
{
	public class BetterPikesRbmInteraction
	{
		[HarmonyPatch]
		[HarmonyPatchCategory("InteractionWithOtherMods")]
		public class BetterPikesRbmInteractionPanicFromCharge
		{
			private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.Inner(AccessTools.TypeByName("RBMAI.AgentAi"), "ChargeDamageCallbackPatch"), "PanicFromCharge");

			// Check whether RBM is loaded.
			private static bool Prepare() => TargetMethod() != null;

			private static bool Prefix(Agent victim)
			{
				if (BetterPikesHelper.IsPikeFormation(victim.Formation) && !BetterPikesSettings.Instance.CanPikemenPanicFromCharge)
				{
					// Exclude pikemen from panicking due to cavalry charges.
					return false;
				}

				return true;
			}
		}

		[HarmonyPatch]
		[HarmonyPatchCategory("InteractionWithOtherMods")]
		public class BetterPikesRbmInteractionKickBash
		{
			private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.Inner(AccessTools.TypeByName("RBMStance.KickBash"), "AiKickBashComponent"), "CanAttempt");

			// Check whether RBM is loaded.
			private static bool Prepare() => TargetMethod() != null;

			private static void Postfix(ref bool __result, Agent ___Agent)
			{
				if (BetterPikesHelper.IsWieldingPike(___Agent) && !BetterPikesSettings.Instance.CanPikemenKickBash)
				{
					// Disable kicking and bashing for pikemen.
					__result = false;
				}
			}
		}
	}
}
