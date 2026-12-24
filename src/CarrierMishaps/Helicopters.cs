using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>A helicopter that comes back to a ship.</summary>
    internal class HeliPass
    {
        static readonly AccessTools.FieldRef<StateMachine, Dictionary<IState, List<StateMachine.Transition>>> Ways = AccessTools.FieldRefAccess<StateMachine, Dictionary<IState, List<StateMachine.Transition>>>("_transitions");
        static readonly AccessTools.FieldRef<HelicopterLanding, bool> Landed = AccessTools.FieldRefAccess<HelicopterLanding, bool>("hasLanded");
        static readonly Dictionary<ObjectBase, int> Shown = new Dictionary<ObjectBase, int>();
        static readonly ConditionalWeakTable<FlightDeckTask, HeliPass> All = new ConditionalWeakTable<FlightDeckTask, HeliPass>();
        public RecoveryTask Task; public Helicopter Heli; public ObjectBase Ship; public RecoveryPoint Point; public Touch End; public bool Round, Fouled; bool _decided;

        public static void Reset() => Shown.Clear();
        public static HeliPass Of(FlightDeckTask t) => t != null && All.TryGetValue(t, out HeliPass p) ? p : null;

        public static void Begin(RecoveryTask t)
        {
            if (!Plugin.Helicopters.Value || !(t._stateMachine?.CurrentState is Approach ap) || !(t.Vehicle is Helicopter h) || !(t._flightDeck?._baseObject is Vessel ship) || t._recoveryPoint == null) return;
            var ways = Ways(t._stateMachine); var from = ways[ap]; HelicopterLanding down = from.Select(x => x.To).OfType<HelicopterLanding>().FirstOrDefault(); if (down == null) return;
            var p = new HeliPass { Task = t, Heli = h, Ship = ship, Point = t._recoveryPoint }; All.Remove(t); All.Add(t, p);
            var round = new NotNow(p); var over = new Toppled(p); IState finish = ways.Values.SelectMany(x => x).Select(x => x.To).OfType<FinishFlightDeckTask>().FirstOrDefault() ?? new FinishFlightDeckTask(t, true);
            from.Insert(0, new StateMachine.Transition(round, () => ap.IsFinished && p.Decide() == Touch.NotNow));
            ways[down].Insert(0, new StateMachine.Transition(over, () => p.End >= Touch.Topples && Landed(down)));
            t.At(round, finish, () => p.Round); t.At(over, finish, () => over.Done);
        }

        Touch Decide()
        {
            if (_decided) return End; _decided = true;
            if (Wreck.Fouls(Point)) { Fouled = true; return End = Touch.NotNow; }
            Level l = Data.Now; string told = "";
            if (Keys.Take(Heli, out Touch forced)) { End = forced; told = ", by the keys"; }
            else if (l == Level.Showcase) End = new[] { Touch.NotNow, Touch.Topples, Touch.Down, Touch.Overboard }[Data.Turn(Shown, Ship) % 4];
            else
            {
                FlightDeck fd = Task._flightDeck; bool haul = !string.IsNullOrWhiteSpace(fd._recoveryAssistSystem) && Heli._hp._assistedLandingSeaStates.ContainsKey(fd._recoveryAssistSystem); Scene c = Data.Round(Ship, Heli, false);
                End = Hover.Decide(Heli._hp.Mass, c, haul, l, Data.Rnd); told = $" ({Heli._hp.Mass:0} kg, sea {c.Sea}, {(c.Night ? "night" : "day")}, {(ObjectBase.CrewSkill)c.Skill}, ship of {c.Length:0} m{(haul ? ", haul-down" : "")})";
            }
            Plugin.Log($"{Heli._obp._objectIniName} {Data.NameOf(Heli)} -> {Data.NameOf(Ship)}: {End}{told}"); if (End != Touch.NotNow) Pass.Home(Heli); if (End == Touch.Down) Motors.Down(Heli);
            return End;
        }
    }

    /// <summary>The deck moves too much: round again.</summary>
    internal class NotNow : IState
    {
        readonly HeliPass _p; public int Priority { get; set; }
        public NotNow(HeliPass p) { _p = p; }
        public void onEnter()
        {
            Helicopter h = _p.Heli; int n = Pass.Fail(h); Data.Say(h, $"{Data.NameOf(h)} {(_p.Fouled ? "cannot land, the deck is fouled:" : "finds no quiet moment over the deck of")} {Data.NameOf(_p.Ship)}, she goes round again{(n > 1 ? $" (approach {n})" : "")}", false);
            h.transform.SetParent(null, true); h._isLanding = false; _p.Point._lastUsageStartTime = GameTime.missionElapsedTime; _p.Task._flightDeck.createCircuitTask(h, _p.Point, _p.Task._elevator); _p.Round = true;
        }
        public void onExit() { } public void onUpdate() { } public void onFixedUpdate() { }
    }

    /// <summary>Down, but not upright: she lies on the deck until she is pushed over the side, or slides overboard at once.</summary>
    internal class Toppled : IState
    {
        readonly HeliPass _p; public bool Done; public int Priority { get; set; } float _roll, _half; int _side; double _until; bool _over; Vector3 _base;
        public Toppled(HeliPass p) { _p = p; }

        public void onEnter()
        {
            Helicopter h = _p.Heli; ObjectBase ship = _p.Ship; h._flightDeckState = nameof(HelicopterLanding); _over = _p.End == Touch.Overboard; Vector3 at = h.transform.localPosition; _base = at; float l = ship._obp._length;
            _half = (l < 200f ? .055f : .1f) * l / Data.M; _side = Mathf.Abs(at.x) > .05f ? at.x < 0f ? -1 : 1 : Data.Rnd.NextDouble() < .5 ? -1 : 1; Motors.Down(h);
            float s = Wreck.FoulTime(); _until = GameTime.missionElapsedTime + s; Wreck.Hold(_p.Point, _until + 30);
            Data.Say(h, $"{Data.NameOf(h)} {(_over ? "touches down badly on" : "topples over on the deck of")} {Data.NameOf(ship)}{(_over ? " and slides overboard" : $": the deck is fouled for {Math.Max(1, Mathf.RoundToInt(s / 60f))} min")}", true);
        }

        public void onExit() { } public void onUpdate() { }

        public void onFixedUpdate()
        {
            Helicopter h = _p.Heli; if (Done || h == null || h.IsDestroyed) return; float dt = GameTime.fixedDeltaTime; Transform t = h.transform; Vector3 at = t.localPosition, e = t.localEulerAngles;
            float want = _over ? 35f : 78f; _roll = Mathf.MoveTowards(_roll, want, (_over ? 18f : 45f) * dt); e.z = -_side * _roll; at.y = _base.y + (_over ? 0f : .012f * Mathf.Sin(_roll * Mathf.Deg2Rad));      // on her side the body rests higher than on the wheels
            bool push = !_over && GameTime.missionElapsedTime > _until; if (_over || push) at.x += _side * (_over ? 3.5f : 1.2f) * dt / Data.M;
            t.localPosition = at; t.localEulerAngles = e; if (Mathf.Abs(at.x) < _half) return;
            Done = true; bool crew = _over; _p.Point.ReleaseObject(h); _p.Task._elevator?.ReleaseObject(h); h._spawnTime = double.MaxValue; h._velocityInKnots = _p.Ship._velocityInKnots; t.SetParent(null, true); h.SetAircraftOrHelicopterDestroyed();
            if (push) Data.Say(_p.Ship, $"The wreck of {Data.NameOf(h)} is pushed over the side: the deck of {Data.NameOf(_p.Ship)} is clear", true);
            if (crew && Data.Rnd.NextDouble() < .7) Wreck.Raft(t.position, _p.Ship);
        }
    }
}
