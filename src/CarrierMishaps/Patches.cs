using System;
using HarmonyLib;
using SeaPower;

namespace CarrierMishaps
{
    internal static class Patches
    {
        public static void Install(Harmony h)
        {
            Do(h, AccessTools.Constructor(typeof(RecoveryTask), new[] { typeof(FlightDeck), typeof(ObjectBase), typeof(RecoveryPoint), typeof(Elevator) }), post: nameof(TaskMade));
            Do(h, AccessTools.Method(typeof(Approach), "onFixedUpdate"), post: nameof(ApproachFixed));
            Do(h, AccessTools.Method(typeof(Approach), "onUpdate"), post: nameof(ApproachUpdate));
            Do(h, AccessTools.Method(typeof(Rollout), "onUpdate"), post: nameof(RolloutUpdate));
            Do(h, AccessTools.Method(typeof(Rollout), "onEnter"), post: nameof(RolloutEnter));
            Do(h, AccessTools.Method(typeof(Circuit), "onEnter"), post: nameof(CircuitEnter));
            Do(h, AccessTools.Method(typeof(FinishFlightDeckTask), "onEnter"), post: nameof(FinishEnter));
            Do(h, AccessTools.Constructor(typeof(CoolDownTask), new[] { typeof(FlightDeck), typeof(string), typeof(string), typeof(string), typeof(string), typeof(string), typeof(float), typeof(string) }), pre: nameof(CoolDown));
        }

        static void Do(Harmony h, System.Reflection.MethodBase m, string pre = null, string post = null)
        {
            try { h.Patch(m, pre == null ? null : new HarmonyMethod(typeof(Patches), pre), post == null ? null : new HarmonyMethod(typeof(Patches), post)); }
            catch (Exception e) { Plugin.Log($"Patch {pre ?? post}: {e.Message}"); }
        }

        static void TaskMade(RecoveryTask __instance) { try { Pass.Begin(__instance); } catch (Exception e) { Plugin.Once("Task: " + e); } }

        static void ApproachFixed(FlightDeckTask ____flightDeckTask)
        {
            Pass p = Pass.Of(____flightDeckTask); if (p == null) return;
            try { p.Tick(); Barrier.Want(p); } catch (Exception e) { Plugin.Once("Approach: " + e); }
        }

        static void ApproachUpdate(FlightDeckTask ____flightDeckTask) { try { Pass.Of(____flightDeckTask)?.Steer(); } catch (Exception e) { Plugin.Once("Steer: " + e); } }

        static void RolloutEnter(Rollout __instance) { if (!(__instance is IntoBarrier)) Pass.Home(__instance._flightDeckTask.Vehicle); }

        static void RolloutUpdate(Rollout __instance) { try { Pass p = Pass.Of(__instance._flightDeckTask); if (p != null) Barrier.Want(p); } catch (Exception e) { Plugin.Once("Rollout: " + e); } }

        static void CircuitEnter(Circuit __instance, FlightDeckTask ____flightDeckTask) { try { GoAround.Fly(__instance, ____flightDeckTask); } catch (Exception e) { Plugin.Once("Circuit: " + e); } }

        /// <summary>The old task ends after the new pattern has begun, and would erase its name.</summary>
        static void FinishEnter(FlightDeckTask ____flightDeckTask)
        {
            Pass p = Pass.Of(____flightDeckTask); if (p?.Plane != null && !p.Plane.IsDestroyed && p._goingRound) p.Plane._flightDeckState = nameof(Circuit);
        }

        static void CoolDown(string iniRef, string squadronRef, string serialNumber, ref float coolDownDuration) { try { coolDownDuration = IntoBarrier.Repair(iniRef, squadronRef, serialNumber, coolDownDuration); } catch { } }
    }
}
