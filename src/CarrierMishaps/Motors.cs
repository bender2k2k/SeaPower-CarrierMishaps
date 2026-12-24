using System;
using System.Collections.Generic;
using System.Linq;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>Engines that stop. How often: the technology of the aircraft, the history of the type, the maintenance on board her ship.</summary>
    internal static class Motors
    {
        static readonly HashSet<ObjectBase> OneOut = new HashSet<ObjectBase>(); static readonly List<(double at, ObjectBase o)> Soon = new List<(double, ObjectBase)>();
        const double Every = 10; static double _next;

        public static void Reset() { OneOut.Clear(); Soon.Clear(); _next = 0; }
        public static bool Limps(ObjectBase o) => OneOut.Contains(o);
        public static void After(double seconds, ObjectBase o) => Soon.Add((GameTime.missionElapsedTime + seconds, o));

        static Figures Of(ObjectBase o) => o is Aircraft a ? Data.Of(a) : o is Helicopter h ? Data.Of(h) : null;
        static bool Flies(ObjectBase o) => o != null && !o.IsDestroyed && !o._externalDestructionNotified && (o is Aircraft a && a._isInFlight || o is Helicopter h && h._isInFlight) && o._homeBase is Vessel;

        public static void TickAll()
        {
            double now = GameTime.missionElapsedTime;
            for (int i = Soon.Count - 1; i >= 0; i--) if (now >= Soon[i].at) { ObjectBase o = Soon[i].o; Soon.RemoveAt(i); if (o != null && !o.IsDestroyed) Stop(o); }
            if (_next <= 0 || _next > now + 2 * Every) _next = now + Every;
            if (now < _next) return; _next = now + Every;
            Level l = Data.Now; double often = l == Level.Realistic ? 1 : l == Level.Rare ? .33 : l == Level.Dramatic ? 4 : 0; if (often == 0 || !Plugin.EnginesStop.Value) return;
            foreach (ObjectBase o in Singleton<ObjectsManager>.Instance._listOfAllUnits.ToList())
            {
                if (!Flies(o)) continue; Figures f = Of(o); if (f == null) continue;
                if (Data.Rnd.NextDouble() < often * f.Engines * Engines.PerHour(f, Data.SkillOf(o._homeBase)) * Every / 3600) Stop(o);
            }
        }

        /// <summary>One engine stops now.</summary>
        public static void Stop(ObjectBase o)
        {
            Figures f = Of(o); int n = f?.Engines ?? 1;
            if (n > 1 && !Limps(o) && Data.Rnd.NextDouble() >= Engines.Burns(f)) { Limp(o, "has lost an engine and turns back"); return; }
            Data.Say(o, $"{Data.NameOf(o)}: {(n > 1 && !Limps(o) ? "an engine catches fire" : n > 1 ? "the last engine stops" : "the engine stops")}{(o is Aircraft ? ", the crew ejects" : ", she goes down")}", true);
            OneOut.Remove(o); if (o.Formation != null) o.Formation.DetachUnit(o);
            if (o is Aircraft a) { a.SetAircraftOrHelicopterDestroyed(); a.SetNoFuelFallPysicsModel(); } else if (o is Helicopter h) h.SetAircraftOrHelicopterDestroyed();
        }

        /// <summary>She flies on the other engines: home at once, and the landing will be harder.</summary>
        public static void Limp(ObjectBase o, string what)
        {
            OneOut.Add(o); ObjectBase home = o._homeBase; Data.Say(o, $"{Data.NameOf(o)} {what}{(home != null ? " to " + Data.NameOf(home) : "")}", true);
            if (home == null) return; if (o.Formation != null) o.Formation.DetachUnit(o); o.setOrder(Order.Type.ReturnToBase, home, false);
        }

        public static void Down(ObjectBase o) => OneOut.Remove(o);
    }
}
