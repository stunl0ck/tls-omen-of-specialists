using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TheLastStand.Manager.Unit;
using TheLastStand.Manager.Meta;
using TheLastStand.Database.Unit;
using TheLastStand.Manager;
using TheLastStand.Definition.Unit.Trait;
using TheLastStand.Controller.Unit.Perk.PerkEffect;
using TPLib;
using Stunl0ck.ModConfigManager;

namespace Stunl0ck.OmenOfSpecialists
{
    [BepInPlugin(ModId, ModName, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string ModId = "com.omenofspecialists.mod";
        public const string ModName = "Omen of Specialists";
        public const string Version = "1.0.0";

        public static Plugin Instance { get; private set; }
        public static ManualLogSource Log { get; private set; }
        private static MethodInfo _miRemoveSlot; // lazily filled

        private void Awake()
        {      
            Instance = this;
            MCM.Register(this);
            Harmony.CreateAndPatchAll(typeof(Plugin));
            Log = Logger; 
            Log.LogInfo("[OmenOfSpecialists] Plugin initialized.");
        }
        
        /// <summary>
        /// After the game creates the starting units, schedule a one-frame–later pass
        /// to replay any equipment-slot removals we deferred during unit construction.
        /// 
        /// Why: when the Specialist omen/native perk unlocks at load time, the game's
        /// RemoveSlot() can run before PlayableUnitView/EquipmentSlots are ready, causing NREs.
        /// Impact: deferring to the next frame ensures views exist, then we re-invoke the
        /// game's own RemoveSlot() so behavior is identical to vanilla (e.g. 2nd weapon set gets blocked).
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayableUnitManager), "CreateStartUnits")]
        private static void CreateStartUnits_Postfix()
        {
            // Kick to next frame so all views are constructed
            Plugin.Instance.StartCoroutine(ApplyDeferredNextFrame());
        }

        /// <summary>
        /// Replays all deferred RemoveSlot operations once UI/views are guaranteed to exist.
        /// Uses reflection to call the original RemoveSlot(controller, slotModifier, availableViews=null).
        /// Safe even if nothing was deferred (no-ops).
        /// </summary>
        private static IEnumerator ApplyDeferredNextFrame()
        {
            // Resolve the target method lazily (avoid type-init errors)
            _miRemoveSlot ??= AccessTools.Method(typeof(EquipmentSlotModifierEffectController), "RemoveSlot");
            if (_miRemoveSlot == null)
            {
                Plugin.Log?.LogError("[OmenOfSpecialists] Could not reflect RemoveSlot; cannot apply deferred removals.");
                yield break;
            }

            yield return null; // 1 frame

            var items = Deferred.ToArray();
            Deferred.Clear();

            int applied = 0;
            foreach (var (ctrl, mod) in items)
            {
                if (ctrl?.Perk?.Owner?.PlayableUnitView == null) continue; // still not ready; skip to be safe
                try
                {
                    // availableViews isn't used; null is fine
                    _miRemoveSlot.Invoke(ctrl, new object[] { mod, null });
                    applied++;
                }
                catch (System.Exception ex)
                {
                    Plugin.Log?.LogError($"[OmenOfSpecialists] Deferred RemoveSlot failed: {ex}");
                }
            }
            if (applied > 0)
                Plugin.Log?.LogInfo($"[OmenOfSpecialists] Applied {applied} deferred slot removals.");
        }
        
        // queue of deferred removes (controller instance + its slotModifier)
        // Rationale: glyph/perk unlock can fire before views/slots exist; we capture the intent here
        // and re-apply it later from CreateStartUnits_Postfix to avoid load-time NREs.
        internal static readonly List<(EquipmentSlotModifierEffectController ctrl, UnitTraitDefinition.SlotModifier mod)>
            Deferred = new();

        /// <summary>
        /// Guard against RemoveSlot running too early during load/unlock.
        /// If the owning unit's view/slots aren't initialized yet, enqueue the operation and skip
        /// the original call; it will be applied safely next frame in CreateStartUnits_Postfix.
        /// 
        /// Impact: prevents null-reference crashes at load while preserving the exact vanilla logic
        /// (we later call the same RemoveSlot the game would have called).
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(EquipmentSlotModifierEffectController), "RemoveSlot")]
        private static bool RemoveSlot_Prefix(EquipmentSlotModifierEffectController __instance, UnitTraitDefinition.SlotModifier slotModifier)
        {
            var owner = __instance?.Perk?.Owner;

            // If views/slots aren’t ready yet, defer the call
            if (owner == null || owner.PlayableUnitView == null || owner.EquipmentSlots == null)
            {
                Deferred.Add((__instance, slotModifier));
                Plugin.Log?.LogWarning("[OmenOfSpecialists] Deferring RemoveSlot until views are ready.");
                return false; // skip original now
            }
            return true; // safe -> run original
        }
    }
}
