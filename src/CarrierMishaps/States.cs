using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>Waved off, or the hook missed the wires on an angled deck: over the deck, up again, and round for another approach.</summary>
    internal class GoAround : IState
    {
        static readonly Dictionary<ObjectBase, List<Vector3>> Routes = new Dictionary<ObjectBase, List<Vector3>>(); static readonly Dictionary<ObjectBase, int> Low = new Dictionary<ObjectBase, int>();
        static readonly Dictionary<ObjectBase, KeyValuePair<int, double>> Wheels = new Dictionary<ObjectBase, KeyValuePair<int, double>>();      // gear still down: waypoints left when it may come up, and since when
        static readonly HashSet<ObjectBase> Touched = new HashSet<ObjectBase>();
        readonly Pass _p; public bool Done; public int Priority { get; set; }
        public GoAround(Pass p) { _p = p; }

        public void onEnter()
        {
            Aircraft a = _p.Plane; RecoveryPoint rp = _p.Point; bool wires = _p.End == Outcome.Miss; int n = Pass.Fail(a);
            string again = n > 1 ? $" (approach {n})" : "";
            Data.Say(a, $"{Data.NameOf(a)} {(wires ? "misses the wires and goes round again" : _p.Fouled ? "waved off: the deck is fouled" : "waved off")} on {Data.NameOf(_p.Ship)}{again}", false);
            a.transform.SetParent(null, true); if (a.Motioncontroller != null) a.Motioncontroller.commandPositionOverride = false;
            // over the deck, wheels just touching after the wires, then climbing ahead; from there the usual pattern
            Vector3 ahead = Quaternion.Euler(0f, rp._rotation, 0f) * Vector3.forward, deck = rp._position - Vector3.up * a._obp._onGroundPivot.y;
            var way = new List<Vector3> { deck + ahead * 1.6f + Vector3.up * (wires ? .03f : .22f), deck + ahead * 13f + Vector3.up * 1.1f };
            List<Vector3> usual = a.Ap._isLarge ? rp._largeCircuitWaypoints : rp._circuitWaypoints; int k = usual.FindIndex(v => v.z > 20f);
            way.AddRange(usual.Skip(Math.Max(0, k))); Routes[a] = way; if (wires) Touched.Add(a); else Touched.Remove(a);
            rp._lastUsageStartTime = GameTime.missionElapsedTime;      // the next one keeps her distance
            _p.Task._flightDeck.createCircuitTask(a, rp, _p.Task._elevator); _p._goingRound = Done = true;
        }

        public void onExit() { } public void onUpdate() { } public void onFixedUpdate() { }

        /// <summary>The way round, in place of the whole pattern that the game would fly from the beginning.</summary>
        public static void Fly(Circuit c, FlightDeckTask t)
        {
            ObjectBase a = t.Vehicle; if (a == null || !Routes.TryGetValue(a, out var way)) return;
            Routes.Remove(a); a.RemoveWaypoints(); c._circuitWaypoints = way;
            for (int i = 0; i < way.Count; i++) a.SetRelativeWaypointTask(way[i], t._flightDeck._baseObject, "CircuitWaypoint_" + i, true, true);
            t.Info = "Going round again"; a._statusInfo = t.Info; Low[a] = way.Count - 2; Wheels[a] = new KeyValuePair<int, double>(Touched.Remove(a) ? way.Count - 1 : way.Count, -1);
        }

        /// <summary>Gear up once she climbs away; the next approach puts it down again, as every approach does.</summary>
        public static void Clean(ObjectBase o)
        {
            if (!Wheels.TryGetValue(o, out var w)) return; if (o._flightDeckState != nameof(Circuit)) { Wheels.Remove(o); return; }
            double now = GameTime.missionElapsedTime; if (w.Value < 0) { if (o.GetNumberOfWaypoints() <= w.Key) Wheels[o] = new KeyValuePair<int, double>(w.Key, now); return; }
            if (now - w.Value < 3) return; Wheels.Remove(o); o.PlayCodeAnim("Gear_Retract");
        }

        /// <summary>Straight at the points while she is over the deck; from there on as in every pattern.</summary>
        public static void Settle(ObjectBase o)
        {
            if (!Low.TryGetValue(o, out int left) || o.GetNumberOfWaypoints() > left) return;
            Low.Remove(o); if (o is Aircraft a && a.Motioncontroller != null && a._flightDeckState == nameof(Circuit)) a.Motioncontroller._directPoint = false;
        }
        public static void Forget() { Routes.Clear(); Low.Clear(); Wheels.Clear(); Touched.Clear(); }
    }

    /// <summary>She hits the edge of the deck, or the gear gives way. The task ends with the aircraft; the wreck lives on by itself.</summary>
    internal class Crash : IState
    {
        readonly Pass _p; public int Priority { get; set; }
        public Crash(Pass p) { _p = p; }
        public void onEnter() { try { Wreck.Start(_p); } catch (Exception e) { Plugin.Log("Crash: " + e); if (_p.Plane != null) _p.Plane.notifyOfExternalDestruction(); } }
        public void onExit() { } public void onUpdate() { } public void onFixedUpdate() { }
    }

    /// <summary>No bolter on a straight deck: past the wires stands the barrier.</summary>
    internal class IntoBarrier : Rollout
    {
        static readonly AccessTools.FieldRef<object, float> Brake = AccessTools.FieldRefAccess<float>(AccessTools.TypeByName("SeaPower.GroundTaxiPhysics"), "linearAccelerationLimit");
        static readonly HashSet<string> Damaged = new HashSet<string>();
        readonly Pass _p; double _clear = -1; bool _said, _back;
        public IntoBarrier(Pass p) : base(p.Task) { _p = p; }

        public bool Stopped => _motionController != null && Mathf.Abs(_motionController.Velocity) <= 1E-05f;
        /// <summary>She is being moved: the net comes down.</summary>
        public bool Freed => Stopped && _said && GameTime.missionElapsedTime >= _clear - 40;
        public bool Finished => Stopped && _clear > 0 && GameTime.missionElapsedTime > _clear && _back;

        public override void onEnter()
        {
            base.onEnter();
            float room = Mathf.Max(20f, (Barrier.Place(_p.Point) - _p.Point._position).magnitude * Data.M - .45f * Mathf.Max(8f, _p.Plane._obp._length)), v = _p.Plane._velocityInKnots * .514444f;
            if (_motionController != null) Brake(_motionController) = v * v / (2f * room * 9.81f);
            _p.Task.Info = "Into the barrier"; _p.Plane._statusInfo = _p.Task.Info;
        }

        public override void onUpdate()
        {
            base.onUpdate(); if (!Stopped) return; if (_said) { PullBack(); return; }
            _said = true; Pass.Home(_p.Plane); float s = Wreck.FoulTime(); _clear = GameTime.missionElapsedTime + s; Wreck.Hold(_p.Point, _clear);
            Damaged.Add(Key(_p.Plane._obp._objectIniName, _p.Plane._obp._objectVariantReference, _p.Plane._obp._objectSerialNumber));
            _p.Task.Info = "In the barrier"; _p.Plane._statusInfo = _p.Task.Info;
            Data.Say(_p.Plane, $"{Data.NameOf(_p.Plane)} misses the wires and stops in the barrier of {Data.NameOf(_p.Ship)}: aircraft damaged, deck fouled for {Math.Max(1, Mathf.RoundToInt(s / 60f))} min", true);
        }

        /// <summary>Drawn back out of the net to where the others stop: the way to the lift starts there.</summary>
        void PullBack()
        {
            if (_back || GameTime.missionElapsedTime < _clear - 40) return; Vector3 to = _p.Point._exitPosition, at = _p.Plane.transform.localPosition;
            if (to == Vector3.zero) { _back = true; return; }
            to.y = at.y; _p.Plane.transform.localPosition = Vector3.MoveTowards(at, to, 1f * GameTime.deltaTime / Data.M); _back = (_p.Plane.transform.localPosition - to).magnitude < .3f / Data.M;
        }

        static string Key(string a, string b, string c) => a + "|" + b + "|" + c;
        /// <summary>Hours of repairs below, not the usual minutes.</summary>
        public static float Repair(string ini, string squadron, string serial, float seconds) => Damaged.Remove(Key(ini, squadron, serial)) ? seconds + 3600f * (4f + 20f * (float)Data.Rnd.NextDouble()) : seconds;
        public static void Forget() => Damaged.Clear();
    }
}
