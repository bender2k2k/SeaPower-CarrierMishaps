using System;
using System.Collections.Generic;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>Launches from ships: how one ends is known when she takes her place on the catapult, and seen when she leaves the deck.</summary>
    internal static class Takeoff
    {
        static readonly Dictionary<ObjectBase, Sortie> Ends = new Dictionary<ObjectBase, Sortie>(); static readonly Dictionary<ObjectBase, int> Shown = new Dictionary<ObjectBase, int>();
        static readonly Type Cat = AccessTools.TypeByName("SeaPower.CatapultTakeoffPhysics"); static readonly System.Reflection.FieldInfo Speed = AccessTools.Field(Cat, "targetVelocity");
        static readonly Sortie[] Turns = { Sortie.WeakCatapult, Sortie.EngineOutFlies, Sortie.Fine, Sortie.EngineOut, Sortie.Sinks };

        public static void Reset() { Ends.Clear(); Shown.Clear(); }
        static bool Ours(FlightDeckTask t, out Aircraft a, out Vessel ship) { a = t?.Vehicle as Aircraft; ship = t?._flightDeck?._baseObject as Vessel; return a != null && ship != null && t._launchPoint != null; }

        public static void Begin(PlaneTakeOff s)
        {
            FlightDeckTask t = s._flightDeckTask; if (!Ours(t, out Aircraft a, out Vessel ship)) return;
            Motors.Down(a); Level l = Data.Now; Sortie end = Sortie.Fine; string told = ""; bool cat = t._launchPoint._hasCatapult;
            if (!Keys.Peek(a, out Sortie forced))
            {
                if (l == Level.Off || !Plugin.Launches.Value) return;
                if (l == Level.Showcase) end = Turns[Data.Turn(Shown, ship) % Turns.Length];
                else
                {
                    Figures f = Data.Of(a); if (f == null) return; Scene c = Data.Round(ship, a, false);
                    end = Launch.Decide(f, c, a.Ap.Mass, Data.SkillOf(ship), cat, l, Data.Rnd); told = $" ({a.Ap.Mass:0} kg, sea {c.Sea}, {(c.Night ? "night" : "day")}, trouble {f.Trouble:0.0}, year {f.Year}, crew of the ship {(ObjectBase.CrewSkill)Data.SkillOf(ship)})";
                }
                if (end == Sortie.EngineOutFlies && a.Ap._engineCount < 2) end = Sortie.EngineOut; if (end == Sortie.WeakCatapult && !cat) end = Sortie.Sinks;
            }
            else end = forced;
            Plugin.Log($"{a._obp._objectIniName} {Data.NameOf(a)} from {Data.NameOf(ship)}: {end}{told}"); if (end == Sortie.Fine) return;
            Ends[a] = end; if (end == Sortie.WeakCatapult) Weaken(s);
        }

        static void Weaken(PlaneTakeOff s) { object m = s._motionController; if (m != null && Cat.IsInstanceOfType(m)) Speed.SetValue(m, (float)Speed.GetValue(m) * .72f); }

        public static void Tick(PlaneTakeOff s)
        {
            FlightDeckTask t = s._flightDeckTask; if (!Ours(t, out Aircraft a, out Vessel ship) || a.IsDestroyed) return;
            if (Keys.Take(a, out Sortie forced)) { bool was = Ends.TryGetValue(a, out Sortie old) && old == Sortie.WeakCatapult; Ends[a] = forced; if (forced == Sortie.WeakCatapult && !was) Weaken(s); }
            if (!Ends.TryGetValue(a, out Sortie end) || end == Sortie.EngineOutFlies || end == Sortie.Fine) return;
            bool off = s.OffGround || ship.transform.InverseTransformPoint(a.transform.position).z * Data.M > .5f * ship._obp._length; if (!off) return;
            Ends.Remove(a); Wreck.Splash(a, ship, t._flightDeck, end);
        }

        public static void Away(PlaneTakeOff s)
        {
            if (!Ours(s._flightDeckTask, out Aircraft a, out _) || !Ends.TryGetValue(a, out Sortie end)) return;
            Ends.Remove(a); if (!a.IsDestroyed && end == Sortie.EngineOutFlies) Motors.Limp(a, "loses an engine at the launch, climbs on the other and turns back");
        }

        /// <summary>Helicopters have no catapult to fear, only their engines.</summary>
        public static void HeliAway(FlightDeckTask t)
        {
            if (!(t?.Vehicle is Helicopter h) || h.IsDestroyed || !(t._flightDeck?._baseObject is Vessel ship)) return;
            Motors.Down(h); bool stop; if (Keys.Take(h, out Sortie _)) stop = true;
            else
            {
                Level l = Data.Now; double often = l == Level.Realistic ? 1 : l == Level.Rare ? .33 : l == Level.Dramatic ? 4 : 0; if (often == 0 || !Plugin.Launches.Value) return;
                Figures f = Data.Of(h); stop = Data.Rnd.NextDouble() < often * f.Engines * Engines.AtLaunch(f, Data.SkillOf(ship));
            }
            if (stop) { Plugin.Log($"{Data.NameOf(h)} from {Data.NameOf(ship)}: engine trouble"); Motors.After(5 + 8 * Data.Rnd.NextDouble(), h); }
        }
    }
}
