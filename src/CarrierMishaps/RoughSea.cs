using System;
using System.Collections.Generic;
using System.Linq;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>What a captain would do: no routine flying in a sea that breaks aircraft. The AI launches all the same when she is attacked or when the prize is worth it.</summary>
    internal static class RoughSea
    {
        class Ship { public double Next, Attacked = -1e9; public float Whole = -1f; public string Reason; }
        static readonly Dictionary<ObjectBase, Ship> Ships = new Dictionary<ObjectBase, Ship>(); static readonly Dictionary<string, bool> Judged = new Dictionary<string, bool>();
        const float Nm = 27.559496f; const double Remember = 900, Most = .015;      // more than 1.5 aircraft lost in a hundred landings, or half of the approaches in vain

        public static void Reset() { Ships.Clear(); Judged.Clear(); Ordered.Clear(); }

        static readonly HashSet<AirStrike> Ordered = new HashSet<AirStrike>();
        /// <summary>A strike that the mission itself sends, not one that the AI has thought of.</summary>
        public static void Order(AirStrike s) => Ordered.Add(s);
        static bool ByMission(AirStrike s) => s != null && (s._loadedFromSave || Ordered.Contains(s) || s._parentAirStrike != null && Ordered.Contains(s._parentAirStrike));

        public static bool Holds(PendingLaunchTask t)
        {
            if (!Plugin.AiWaits.Value || t?.VehicleType == null || !(t._flightDeck?._baseObject is Vessel v) || v.AcceptsOrdersFromPlayer || v._taskforce == Globals._playerTaskforce || t._ltp != null && (t._ltp._fromScript || t._ltp._civRoute != null || ByMission(t._ltp._airStrike))) return false;
            Level l = Data.Now; if (l == Level.Off || l == Level.Showcase || Singleton<SeaPower.Environment>.Instance.SeaState < 4 || !TooRough(t, v)) return false;
            if (!Ships.TryGetValue(v, out Ship s)) Ships[v] = s = new Ship();
            double now = GameTime.missionElapsedTime; if (now >= s.Next) { s.Next = now + 15; string why = Why(v, s, now); if (why != s.Reason && why != null) Plugin.Log($"{Data.NameOf(v)} launches in spite of the sea: {why}"); s.Reason = why; }
            AirStrike a = t._ltp?._airStrike; bool important = a != null && (a._initialTargets.Any(Important) || a._parentAirStrike?._initialTargets.Any(Important) == true); bool wait = s.Reason == null && !important;
            if (wait) Plugin.Once($"{Data.NameOf(v)}: the sea is too rough for {t.VehicleType._fileName}, her aircraft wait on board"); return wait;
        }

        /// <summary>The same model that decides the landings, asked beforehand; the answer is kept.</summary>
        static bool TooRough(PendingLaunchTask t, Vessel v)
        {
            string ini = t.VehicleType._fileName; bool heli = t.VehicleType._type == VehicleType.Helicopter; if (!heli && t.VehicleType._type != VehicleType.Plane) return false;
            bool straight = false; if (!heli) { bool any = false; foreach (RecoveryPoint rp in t._flightDeck._recoveryPoints) if (Pass.Wires(rp, out straight)) { any = true; break; } if (!any) return false; }
            Scene c = Data.Round(v, (int)t.CrewSkill, straight); c.WindOverDeck = 28; string key = $"{ini}|{c.Length:0}|{c.Sea}|{c.Night}|{c.Skill}|{straight}"; if (Judged.TryGetValue(key, out bool b)) return b;
            int n = heli ? 3000 : 1000, lost = 0, vain = 0; var r = new System.Random(12345);
            if (heli) { double m = 1.2 * Data.EmptyOf(ini); if (m <= 0 || !Plugin.Helicopters.Value) return Judged[key] = false; for (int i = 0; i < n; i++) { Touch x = Hover.Fly(m, c, false, r); if (x == Touch.NotNow) vain++; else if (x != Touch.Down) lost++; } }
            else { Figures f = Data.OfType(ini); if (f == null) return Judged[key] = false; for (int i = 0; i < n; i++) { Outcome x = Landing.Fly(f, c, r); if (x >= Outcome.RampStrike) lost++; else if (x != Outcome.Trap) vain++; } }
            b = lost > Most * n || vain > .5 * n; Plugin.Log($"Sea {c.Sea} for {ini} on {Data.NameOf(v)}: {100.0 * lost / n:0.0}% lost, {100.0 * vain / n:0}% in vain -> {(b ? "too rough" : "flying")}"); return Judged[key] = b;
        }

        static bool Important(ObjectBase o) => o is Vessel && !o.IsDestroyed && !o._obp._isCivilian && (o._obp._length >= 170f || o._obp._flightDeck != null && o._obp._flightDeck._vehiclesOnBoard.Any(x => x._type != VehicleType.Helicopter));

        static string Why(Vessel v, Ship s, double now)
        {
            string attack = null; float whole = v.Compartments != null ? v.Compartments.IntegrityPercentage : -1f; if (s.Whole >= 0 && whole < s.Whole - .5f) attack = "she has been hit"; s.Whole = whole;
            if (v._incomingWeapons.Any(w => w != null && !w.IsDestroyed && w._taskforce != v._taskforce)) attack = "weapons are coming at her";
            string prize = null; var known = v._taskforce?.PlottingTable?.LocalVehicles;
            if (known != null) foreach (var k in known)
            {
                ObjectBase o = k.Key; if (o == null || o.IsDestroyed || k.Value.IsDormant.Value || v._taskforce.RelationshipTo(o._taskforce) != RelationsState.Hostile) continue;
                float d = (o.transform.position - v.transform.position).magnitude / Nm;
                if (o is Missile m) { if (d < 60f && (m._ap._targetType == Ammunition.Target.ASuW || m._ap._secondaryTargetType == Ammunition.Target.ASuW)) attack = "missiles in the air"; }
                else if (o.IsAirUnit) { if (d < 90f) attack = "enemy aircraft within 90 miles"; }
                else if (o is Vessel && !o._obp._isCivilian) { if (d < 35f) attack = "enemy ships within 35 miles"; if (d < 300f && k.Value.IsClassified && Important(o)) prize = "an important target, " + Data.NameOf(o); }
            }
            if (attack != null) s.Attacked = now; return attack ?? (now - s.Attacked < Remember ? "attacked a short while ago" : prize);
        }
    }
}
