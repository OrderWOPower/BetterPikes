using System.Linq;
using System.Reflection;
using BetterPikes.InteractionWithOtherMods;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BetterPikes
{
	// This mod gives pikes realistic lengths, fixes the pike bracing animation so that the longer pikes can hit enemy cavalry, and makes pikemen use pike formations that are as functional as the game allows.
	public class BetterPikesSubModule : MBSubModuleBase
	{
		private Harmony _harmony;
		private MethodBase _panicFromChargeMethod, _canAttemptMethod, _shouldSprintMethod;

		protected override void OnSubModuleLoad()
		{
			_harmony = new Harmony("mod.bannerlord.betterpikes");
			_harmony.PatchAll();
		}

		protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
		{
			_panicFromChargeMethod = AccessTools.Method(AccessTools.Inner(AccessTools.TypeByName("RBMAI.AgentAi"), "ChargeDamageCallbackPatch"), "PanicFromCharge");
			_canAttemptMethod = AccessTools.Method(AccessTools.Inner(AccessTools.TypeByName("RBMStance.KickBash"), "AiKickBashComponent"), "CanAttempt");
			_shouldSprintMethod = AccessTools.Method(AccessTools.TypeByName("SprintAgentComponent"), "ShouldSprint");

			// Check whether RBM is loaded.
			if (_panicFromChargeMethod != null)
			{
				_harmony.Patch(_panicFromChargeMethod, prefix: new HarmonyMethod(AccessTools.Method(typeof(BetterPikesRbmInteraction), "Prefix")));
			}

			if (_canAttemptMethod != null)
			{
				_harmony.Patch(_canAttemptMethod, postfix: new HarmonyMethod(AccessTools.Method(typeof(BetterPikesRbmInteraction), "Postfix")));
			}

			// Check whether Artem's Cinematic Charges is loaded.
			if (_shouldSprintMethod != null)
			{
				_harmony.Patch(_shouldSprintMethod, postfix: new HarmonyMethod(AccessTools.Method(typeof(BetterPikesCinematicChargesInteraction), "Postfix")));
			}
		}

		public override void OnBeforeMissionBehaviorInitialize(Mission mission)
		{
			mission.AddMissionBehavior(new BetterPikesMissionBehavior());

			_harmony.Unpatch(AccessTools.Method(typeof(Formation), "SetMovementOrder"), AccessTools.Method(typeof(BetterPikesFormation), "Prefix1"));
			_harmony.Patch(AccessTools.Method(typeof(Formation), "SetMovementOrder"), prefix: new HarmonyMethod(AccessTools.Method(typeof(BetterPikesFormation), "Prefix1"), after: new string[] { "com.rbmai" }));

			foreach (MethodBase method in AccessTools.AllTypes().Where(type => type.IsSubclassOf(typeof(BehaviorComponent))).Select(type => AccessTools.Method(type, "TickOccasionally")).Where(method => method.DeclaringType != method.GetBaseDefinition().DeclaringType))
			{
				_harmony.Unpatch(method, AccessTools.Method(typeof(BetterPikesBehaviorComponent), "Postfix2"));
				_harmony.Patch(method, postfix: new HarmonyMethod(AccessTools.Method(typeof(BetterPikesBehaviorComponent), "Postfix2")));
			}
		}

		public override void OnGameEnd(Game game)
		{
			if (_panicFromChargeMethod != null)
			{
				_harmony.Unpatch(_panicFromChargeMethod, AccessTools.Method(typeof(BetterPikesRbmInteraction), "Prefix"));
			}

			if (_canAttemptMethod != null)
			{
				_harmony.Unpatch(_canAttemptMethod, AccessTools.Method(typeof(BetterPikesRbmInteraction), "Postfix"));
			}

			if (_shouldSprintMethod != null)
			{
				_harmony.Unpatch(_shouldSprintMethod, AccessTools.Method(typeof(BetterPikesCinematicChargesInteraction), "Postfix"));
			}
		}
	}
}
