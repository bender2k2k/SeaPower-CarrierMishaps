using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>One approach to an arrested deck. How it ends is known some hundred metres before the deck; until then nothing differs from the game.</summary>
    internal class Pass
    {
        static readonly ConditionalWeakTable<FlightDeckTask, Pass> All = new ConditionalWeakTable<FlightDeckTask, Pass>();
        static readonly Dictionary<ObjectBase, int> Failed = new Dictionary<ObjectBase, int>();      // approaches failed so far
        static readonly AccessTools.FieldRef<StateMachine, Dictionary<IState, List<StateMachine.Transition>>> Ways = AccessTools.FieldRefAccess<StateMachine, Dictionary<IState, List<StateMachine.Transition>>>("_transitions");
        static readonly Dictionary<ObjectBase, int> Shown = new Dictionary<ObjectBase, int>();

        public RecoveryTask Task; public Approach Approach; public Aircraft Plane; public ObjectBase Ship; public RecoveryPoint Point;
        public bool Straight, Decided, Fouled, _goingRound; public Outcome End = Outcome.Trap; float _goAt; Vector3 _stern;

        public static void Reset() { Failed.Clear(); Shown.Clear(); }
        public static Pass Of(FlightDeckTask t) => t != null && All.TryGetValue(t, out Pass p) ? p : null;

        public static bool Wires(RecoveryPoint rp, out bool straight) { float turn = Mathf.Abs(Mathf.DeltaAngle(0f, rp._rotation)); straight = turn < 4f; return rp._allowedTypes.Contains(VehicleType.Plane) && (rp._isArrested || !straight); }

        public static void Begin(RecoveryTask t)
        {
            if (!(t._stateMachine?.CurrentState is Approach ap) || !(t.Vehicle is Aircraft a) || !(t._flightDeck?._baseObject is Vessel ship) || t._recoveryPoint == null) return;
            RecoveryPoint rp = t._recoveryPoint; if (!Wires(rp, out bool straight)) return;      // Harriers and decks without wires: as in the game
            var p = new Pass { Task = t, Approach = ap, Plane = a, Ship = ship, Point = rp, Straight = straight };
            All.Remove(t); All.Add(t, p); p.FindStern(); p.AddWays();
        }

        /// <summary>Where the path of the approach crosses the after end of the flight deck.</summary>
        void FindStern()
        {
            Vector3 dir = Quaternion.Euler(0f, Point._rotation, 0f) * Vector3.forward; float half = .485f * Mathf.Max(Ship._obp._length, 120f) / Data.M;
            float back = Mathf.Clamp((Point._position.z + half) / Mathf.Max(.5f, dir.z), 25f / Data.M, 110f / Data.M); _stern = Point._position - dir * back;
        }

        void AddWays()
        {
            var ways = Ways(Task._stateMachine); var from = ways[Approach]; Rollout roll = from.Select(x => x.To).OfType<Rollout>().First();
            var round = new GoAround(this); var crash = new Crash(this); var net = new IntoBarrier(this);
            IState finish = ways.Values.SelectMany(x => x).Select(x => x.To).OfType<FinishFlightDeckTask>().FirstOrDefault() ?? new FinishFlightDeckTask(Task, true);
            // before the game's own ways out of the approach
            from.Insert(0, new StateMachine.Transition(crash, () => Decided && (End == Outcome.RampStrike && AtStern || End == Outcome.DeckCrash && Approach.IsFinished)));
            from.Insert(1, new StateMachine.Transition(net, () => Decided && End == Outcome.Miss && Straight && Approach.IsFinished));
            from.Insert(2, new StateMachine.Transition(round, () => Decided && (End == Outcome.WaveOff && Distance < _goAt || End == Outcome.Miss && !Straight && Approach.IsFinished)));
            Task.At(round, finish, () => round.Done); Task.At(crash, finish, () => true);
            // nobody leaves the landing area before the barrier is flat
            if (Straight) ways[roll] = ways[roll].Select(x => new StateMachine.Transition(x.To, () => x.Condition() && Barrier.Down(this))).ToList();
            Elevator e = Task._elevator;
            foreach (IState to in ways[roll].Select(x => x.To).Distinct().ToList())
            {
                if (to is ClearRunway) Task.At(net, to, () => net.Finished && Barrier.Down(this) && !e._closeDoorsAfterTaxi && !e._startsLowered);
                else if (to is OpenHangarDoors) Task.At(net, to, () => net.Finished && Barrier.Down(this) && e._closeDoorsAfterTaxi);
                else if (to is RaiseElevator) Task.At(net, to, () => net.Finished && Barrier.Down(this) && !e._closeDoorsAfterTaxi && e._startsLowered);
            }
        }

        public Vector3 Wheels => Ship.transform.InverseTransformPoint(Plane.transform.TransformPoint(Plane._obp._onGroundPivot));
        /// <summary>Metres to the touchdown point, over the ground.</summary>
        float Distance { get { Vector3 v = Wheels - Point._position; v.y = 0f; return v.magnitude * Data.M; } }
        bool AtStern => Wheels.z + .4f * Mathf.Max(8f, Plane._obp._length) / Data.M >= _stern.z;

        /// <summary>Every fixed step of the approach.</summary>
        public void Tick()
        {
            if (Plane == null || Plane.IsDestroyed || Ship == null) return;
            float d = Distance;
            if (!Decided) { if (d < 700f && Plane.GetNumberOfWaypoints() < 2) Decide(); return; }
            if (End == Outcome.Miss && Straight && d > 150f && d < 400f && Barrier.Blocked(this)) { End = Outcome.WaveOff; Fouled = true; _goAt = 1e6f; }      // no barrier to stop her
            if (End == Outcome.Trap && Wreck.Fouls(Point) && d > 150f) { End = Outcome.WaveOff; Fouled = true; _goAt = 1e6f; }
        }

        void Decide()
        {
            Decided = true; Level level = Data.Now; string told = "";
            if (Wreck.Fouls(Point)) { End = Outcome.WaveOff; Fouled = true; _goAt = 600f; return; }
            if (Keys.Take(Plane, out Outcome forced)) { End = forced; _goAt = 250f; Plugin.Log($"{Data.NameOf(Plane)}: {End}, by the keys"); return; }
            if (level == Level.Off) return;
            if (level == Level.Showcase) { Outcome[] turn = { Outcome.WaveOff, Outcome.Miss, Outcome.Trap, Outcome.RampStrike, Outcome.DeckCrash, Outcome.RampStrike }; End = turn[Data.Turn(Shown, Ship) % turn.Length]; }
            else
            {
                Figures f = Data.Of(Plane); if (f == null) { Plugin.Once("No figures for " + Plane._obp._objectIniName + ": its landings always succeed"); return; }
                Scene c = Data.Round(Ship, Plane, Straight); End = Landing.Decide(f, c, level, Data.Rnd);
                told = $" ({f.V:0} kn, {f.LandingMass:0} kg, spare thrust {f.Spare:0.00}{(f.OneOut ? " on one engine" : "")}, year {f.Year}, sea {c.Sea}, {(c.Night ? "night" : "day")}, {(ObjectBase.CrewSkill)c.Skill}, {c.Length:0} m {(Straight ? "straight" : "angled")} deck)";
            }
            _goAt = 130f + 300f * (float)Data.Rnd.NextDouble();
            Plugin.Log($"{Plane._obp._objectIniName} {Data.NameOf(Plane)} -> {Data.NameOf(Ship)}: {End}{told}");
        }

        /// <summary>Too low: she flies at the edge of the deck instead of the wires.</summary>
        public void Steer()
        {
            if (!Decided || End != Outcome.RampStrike || Plane == null || Plane.IsDestroyed || Plane.Motioncontroller == null) return;
            Vector3 to = _stern - Vector3.up * (1.2f / Data.M) - Quaternion.Euler(0f, Point._rotation, 0f) * Plane._obp._onGroundPivot, w = Ship.transform.TransformPoint(to), at = Plane.transform.position;
            Plane.Motioncontroller.CommandPosition = 2f * (w - at) + at;
        }

        public static int Fail(ObjectBase o) { Failed.TryGetValue(o, out int n); return Failed[o] = n + 1; }
        public static bool Again(ObjectBase o) => o != null && Failed.ContainsKey(o);
        public static void Home(ObjectBase o) { if (o != null) Failed.Remove(o); }

        static void Free(ObjectBase a) { FlightDeck fd = a._homeBase?._obp?._flightDeck; if (fd != null) { foreach (var rp in fd._recoveryPoints) rp.ReleaseObject(a); foreach (var e in fd._elevators) e.ReleaseObject(a); } }

        /// <summary>The game never lets an aircraft fall that has a carrier to go to, even with dry tanks. After a failed approach the fuel counts.</summary>
        public static void TickAll()
        {
            if (Failed.Count == 0) return;
            foreach (ObjectBase o in Failed.Keys.ToList())
            {
                if (o == null || o.IsDestroyed) { Failed.Remove(o); continue; }
                GoAround.Settle(o); GoAround.Clean(o);
                if (o is Helicopter h) { if (!h._isInFlight && h._hp._currentFuelMass <= 0f && h._flightDeckState == nameof(Circuit)) { Failed.Remove(o); Free(h); Data.Say(h, $"{Data.NameOf(h)} is out of fuel after failing to land: she ditches", true); h.transform.SetParent(null, true); h.SetAircraftOrHelicopterDestroyed(); } continue; }
                if (!(o is Aircraft a) || a._isInFlight || a._obp._currentFuelMass > 0f || !(a._flightDeckState == nameof(Circuit) || a._flightDeckState == nameof(SeaPower.Approach))) continue;
                Failed.Remove(o); ObjectBase ship = a._homeBase; int crew = a.Ap._pilotPositions.Count;
                Data.Say(a, $"{Data.NameOf(a)} is out of fuel after failing to land{(ship != null ? " on " + Data.NameOf(ship) : "")}: {(crew > 0 ? "the crew ejects" : "she ditches")}", true);
                Free(a);
                a.transform.SetParent(null, true); a.SetAircraftOrHelicopterDestroyed(); a.SetNoFuelFallPysicsModel();
            }
        }
    }
}
