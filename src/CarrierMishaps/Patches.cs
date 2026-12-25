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
            Do(h, AccessTools.Method(typeof(PlaneTakeOff), "onEnter"), post: nameof(TakeOffEnter));
            Do(h, AccessTools.Method(typeof(PlaneTakeOff), "onFixedUpdate"), post: nameof(TakeOffFixed));
            Do(h, AccessTools.Method(typeof(PlaneTakeOff), "onExit"), post: nameof(TakeOffExit));
            Do(h, AccessTools.Method(typeof(HelicopterTakeOff), "onExit"), post: nameof(HeliOff));
            Do(h, AccessTools.Method(typeof(Trigger), "CreateAirStrike", new[] { typeof(System.Collections.Generic.List<ObjectBase>) }), pre: nameof(StrikePre), post: nameof(StrikePost));
            Do(h, AccessTools.Method(typeof(HandlePendingLaunchTask), "onUpdate"), pre: nameof(MayLaunch));
            Do(h, AccessTools.Constructor(typeof(CoolDownTask), new[] { typeof(FlightDeck), typeof(string), typeof(string), typeof(string), typeof(string), typeof(string), typeof(float), typeof(string) }), pre: nameof(CoolDown));
        }

        static void Do(Harmony h, System.Reflection.MethodBase m, string pre = null, string post = null)
        {
            try { h.Patch(m, pre == null ? null : new HarmonyMethod(typeof(Patches), pre), post == null ? null : new HarmonyMethod(typeof(Patches), post)); }
            catch (Exception e) { Plugin.Log($"Patch {pre ?? post}: {e.Message}"); }
        }

        static void TaskMade(RecoveryTask __instance) { try { Pass.Begin(__instance); HeliPass.Begin(__instance); } catch (Exception e) { Plugin.Once("Task: " + e); } }

        static void ApproachFixed(FlightDeckTask ____flightDeckTask)
        {
            Pass p = Pass.Of(____flightDeckTask); if (p == null) return;
            try { p.Tick(); Barrier.Want(p); } catch (Exception e) { Plugin.Once("Approach: " + e); }
        }

        static void ApproachUpdate(FlightDeckTask ____flightDeckTask) { try { Pass.Of(____flightDeckTask)?.Steer(); } catch (Exception e) { Plugin.Once("Steer: " + e); } }

        static void RolloutEnter(Rollout __instance) { if (__instance is IntoBarrier) return; Pass.Home(__instance._flightDeckTask.Vehicle); Motors.Down(__instance._flightDeckTask.Vehicle); }

        static void RolloutUpdate(Rollout __instance) { try { Pass p = Pass.Of(__instance._flightDeckTask); if (p == null) return; bool still = __instance is IntoBarrier net ? net.Freed : __instance.IsFinished; if (still) Barrier.Lower(p); else Barrier.Want(p); } catch (Exception e) { Plugin.Once("Rollout: " + e); } }

        static void CircuitEnter(Circuit __instance, FlightDeckTask ____flightDeckTask) { try { GoAround.Fly(__instance, ____flightDeckTask); } catch (Exception e) { Plugin.Once("Circuit: " + e); } }

        /// <summary>The old task ends after the new pattern has begun, and would erase its name.</summary>
        static void FinishEnter(FlightDeckTask ____flightDeckTask)
        {
            Pass p = Pass.Of(____flightDeckTask); if (p?.Plane != null && !p.Plane.IsDestroyed && p._goingRound) p.Plane._flightDeckState = nameof(Circuit);
            HeliPass q = HeliPass.Of(____flightDeckTask); if (q?.Heli != null && !q.Heli.IsDestroyed && q.Round) q.Heli._flightDeckState = nameof(Circuit);
        }

        static void TakeOffEnter(PlaneTakeOff __instance) { try { Takeoff.Begin(__instance); } catch (Exception e) { Plugin.Once("Launch: " + e); } }
        static void TakeOffFixed(PlaneTakeOff __instance) { try { Takeoff.Tick(__instance); } catch (Exception e) { Plugin.Once("Launching: " + e); } }
        static void TakeOffExit(PlaneTakeOff __instance) { try { Takeoff.Away(__instance); } catch (Exception e) { Plugin.Once("Launched: " + e); } }
        static void HeliOff(FlightDeckTask ____flightDeckTask) { try { Takeoff.HeliAway(____flightDeckTask); } catch (Exception e) { Plugin.Once("Helicopter off: " + e); } }

        static void StrikePre(System.Collections.Generic.List<ObjectBase> ____airStrikeSources, out int __state) { __state = ____airStrikeSources != null && ____airStrikeSources.Count > 0 ? ____airStrikeSources[0]?._taskforce?._airStrikes.Count ?? 0 : 0; }
        static void StrikePost(System.Collections.Generic.List<ObjectBase> ____airStrikeSources, int __state)
        {
            if (____airStrikeSources == null || ____airStrikeSources.Count == 0) return; var all = ____airStrikeSources[0]?._taskforce?._airStrikes; if (all == null) return;
            for (int i = __state; i < all.Count; i++) RoughSea.Order(all[i]);
        }

        static bool MayLaunch(PendingLaunchTask ____launchTask) { try { return !RoughSea.Holds(____launchTask); } catch (Exception e) { Plugin.Once("Rough sea: " + e); return true; } }

        static void CoolDown(string iniRef, string squadronRef, string serialNumber, ref float coolDownDuration) { try { coolDownDuration = IntoBarrier.Repair(iniRef, squadronRef, serialNumber, coolDownDuration); } catch { } }
    }
}
