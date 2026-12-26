using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace BetterPikes.InteractionWithOtherMods
{
	[HarmonyPatch]
	[HarmonyPatchCategory("InteractionWithOtherMods")]
	public class BetterPikesCinematicCombatInteraction
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(AccessTools.TypeByName("CCKillmoveDataAtk"), "PerformKillmove");
			yield return AccessTools.Method(AccessTools.TypeByName("CCKillmoveDataPlayer"), "PerformKillmove");
			yield return AccessTools.Method(AccessTools.TypeByName("CCMatchedCombatData"), "TryStart");
			yield return AccessTools.Method(AccessTools.TypeByName("CinematicCombatMasterstrikeLogic"), "TryAiMasterstrike");
			yield return AccessTools.Method(AccessTools.TypeByName("CinematicCombatMasterstrikeLogic"), "CinematicCombatMasterStrikePlayerLogic");
		}

		// Check whether Artem's Cinematic Combat is loaded.
		private static bool Prepare() => TargetMethods().All(method => method != null);

		public static bool Prefix(Agent affectedAgent)
		{
			if (BetterPikesHelper.IsWieldingPike(affectedAgent) && !BetterPikesSettings.Instance.CanPikemenPerformCinematicCombat)
			{
				// Disable cinematic combat for pikemen.
				return false;
			}

			return true;
		}
	}
}
