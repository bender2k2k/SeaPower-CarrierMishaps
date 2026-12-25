using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>An aircraft that crashed on a deck: it slides, burns, falls into the sea or lies there until it is pushed over the side.</summary>
    internal class Wreck
    {
        static readonly List<Wreck> All = new List<Wreck>(); static readonly Dictionary<RecoveryPoint, double> Held = new Dictionary<RecoveryPoint, double>();
        static readonly System.Reflection.MethodInfo Pilot = AccessTools.Method(typeof(ObjectBase), "SpawnPilot");
        static readonly Type Taxi = AccessTools.TypeByName("SeaPower.GroundTaxiPhysics"); static readonly System.Reflection.FieldInfo Move = AccessTools.Field(Taxi, "_allowMovement");
        static int _ramps;
        enum Phase { Slide, Lie, Push, Fall, Sink }

        Aircraft _a; ObjectBase _ship; MotionController _mc; RecoveryPoint _rp; Phase _phase; Vector3 _dir, _v; float _speed, _brake, _drop, _tilt, _spin, _half, _bow; double _until; int _side; Vector3 _last; bool _inside, _onDeck, _net;
        readonly List<(double at, Vector3 pos, Vector3 rot)> _seats = new List<(double, Vector3, Vector3)>();

        public static void Reset() { All.Clear(); Held.Clear(); IntoBarrier.Forget(); _ramps = 0; }
        public static void Hold(RecoveryPoint rp, double until) => Held[rp] = Math.Max(until, Held.TryGetValue(rp, out double u) ? u : 0);
        public static bool Fouls(RecoveryPoint rp) => Held.TryGetValue(rp, out double u) && u > GameTime.missionElapsedTime;
        public static float FoulTime() => Data.Now == Level.Showcase ? 75f : 60f * Mathf.Lerp(Plugin.FoulMin.Value, Mathf.Max(Plugin.FoulMin.Value, Plugin.FoulMax.Value), (float)Data.Rnd.NextDouble());
        static double R => Data.Rnd.NextDouble();

        public static void Start(Pass p)
        {
            Aircraft a = p.Plane; ObjectBase ship = p.Ship; bool ramp = p.End == Outcome.RampStrike, show = Data.Now == Level.Showcase; Pass.Home(a);
            bool back = ramp && (show ? _ramps++ % 2 == 0 : R < .55);      // breaks up and falls astern; otherwise what is left slides up the deck
            var w = new Wreck { _a = a, _ship = ship, _rp = p.Point, _half = (p.Straight ? .088f : .118f) * ship._obp._length / Data.M, _bow = .485f * ship._obp._length / Data.M, _side = R < .5 ? -1 : 1 };
            float v = Mathf.Max(30f, (a._velocityInKnots - ship._velocityInKnots) * .514444f);
            // the crew: ejection seats that work at deck level came in the sixties
            double year = Singleton<SeaPower.Environment>.Instance.Year, seat = Figures.Clamp((year - 1954) / 16, .15, 1) * Math.Max(.5, a.Ap._pilotEjectChance), eject = ramp ? .75 * seat : .25 * seat; bool out_ = show || R < eject;
            int crew = string.IsNullOrEmpty(a.Ap._pilotIniName) ? 0 : a.Ap._pilotPositions.Count;
            if (out_) for (int i = 0; i < crew; i++) w._seats.Add((GameTime.missionElapsedTime + .15 + .45 * i, a.Ap._pilotPositions[i], a.Ap._pilotRotations.Count > 0 ? a.Ap._pilotRotations[Math.Min(i, a.Ap._pilotRotations.Count - 1)] : Vector3.zero));
            else w._inside = true;
            a._spawnTime = double.MaxValue;      // the crew is ours, not the game's
            a.SetAircraftOrHelicopterDestroyed(); p.Task._elevator?.ReleaseObject(a);
            w._mc = a.SetTaxiPhysicsModel(p.Task._flightDeck, false, false); Move.SetValue(w._mc, false);
            if (ramp) Burst(a);
            Vector3 ahead = Quaternion.Euler(0f, p.Point._rotation, 0f) * Vector3.forward; w._dir = Quaternion.Euler(0f, (float)(R * 10 - 5), 0f) * ahead;
            if (back) { Hold(p.Point, GameTime.missionElapsedTime + 60); w.Fall(ShipSpeed(ship) * .3f + Vector3.up * 2f); w._tilt = 35f * w._side; w._spin = -40f; }
            else
            {
                a.transform.SetParent(ship.transform, true); w._onDeck = true; w._speed = v * (ramp ? .75f : 1f); w._drop = ramp ? 1.6f : 1.1f; w._tilt = w._side * (6f + 8f * (float)R);
                float room = (p.Straight ? 90f : 110f) + 60f * (float)R;
                // on a straight deck the barrier is up: no wreck gets past it
                if (p.Straight) { float net = Vector3.Dot(Barrier.Place(p.Point) - a.transform.localPosition, ahead) * Data.M - .5f * Mathf.Max(8f, a._obp._length); if (net > 5f && room > net) { room = net; w._net = true; } }
                w._brake = w._speed * w._speed / (2f * room); w._spin = w._side * (6f + 16f * (float)R); Hold(p.Point, GameTime.missionElapsedTime + 120);
            }
            All.Add(w);
            string what = back ? "hits the edge of the deck of {0} and falls into the sea" : ramp ? "hits the edge of the deck of {0} and burns on it" : "breaks her landing gear on the deck of {0}";
            Data.Say(a, $"{Data.NameOf(a)} {string.Format(what, Data.NameOf(ship))}{(crew == 0 ? "" : out_ ? ": the crew ejects" : ramp ? ": no parachutes" : "")}", true);
        }

        /// <summary>Lost at the launch: into the sea ahead of the ship.</summary>
        public static void Splash(Aircraft a, ObjectBase ship, FlightDeck deck, Sortie how)
        {
            bool fire = how == Sortie.EngineOut; int crew = string.IsNullOrEmpty(a.Ap._pilotIniName) ? 0 : a.Ap._pilotPositions.Count;
            var w = new Wreck { _a = a, _ship = ship, _phase = Phase.Sink, _side = R < .5 ? -1 : 1 }; float v = Mathf.Max(35f, a._velocityInKnots * .514444f);
            double year = Singleton<SeaPower.Environment>.Instance.Year, seat = Figures.Clamp((year - 1952) / 13, .2, 1) * Math.Max(.5, a.Ap._pilotEjectChance); bool out_ = Data.Now == Level.Showcase || R < .85 * seat;
            if (out_) for (int i = 0; i < crew; i++) w._seats.Add((GameTime.missionElapsedTime + .5 + .45 * i, a.Ap._pilotPositions[i], a.Ap._pilotRotations.Count > 0 ? a.Ap._pilotRotations[Math.Min(i, a.Ap._pilotRotations.Count - 1)] : Vector3.zero)); else w._inside = true;
            a._spawnTime = double.MaxValue; Vector3 ahead = a.transform.forward; a.transform.SetParent(null, true);
            if (fire) a.SetAircraftOrHelicopterDestroyed(); else { a.setDestroyedFlag(); a.HasControl = false; }
            w._mc = a.SetTaxiPhysicsModel(deck, false, false); Move.SetValue(w._mc, false);
            w._v = Vector3.ProjectOnPlane(ahead, Vector3.up).normalized * v + ShipSpeed(ship) + Vector3.up * (how == Sortie.WeakCatapult ? -1f : .5f); w._brake = how == Sortie.WeakCatapult ? 6.5f : 3.5f; w._spin = -2.5f; w._tilt = w._side * (4f + 10f * (float)R); All.Add(w);
            string what = how == Sortie.WeakCatapult ? "is launched too slowly by the catapult of {0} and falls into the sea ahead of her" : how == Sortie.EngineOut ? "loses " + (a.Ap._engineCount > 1 ? "an engine" : "the engine") + " as she leaves {0} and falls into the sea" : "sinks off the bow of {0} into the sea";
            Data.Say(a, $"{Data.NameOf(a)} {string.Format(what, Data.NameOf(ship))}{(crew == 0 ? "" : out_ ? ": the crew ejects" : ": no parachutes")}", true);
        }

        static Vector3 ShipSpeed(ObjectBase s) => s.transform.forward * (s._velocityInKnots * .514444f);

        static void Burst(ObjectBase a)
        {
            try
            {
                GameObject g = Singleton<EffectsManager>.Instance.spawnEffect(new EffectParameters(a._obp._hitGroundEffect, a.transform.position, Quaternion.Euler(0f, a.transform.eulerAngles.y, 0f), true));
                if (g != null) { g.GetComponent<ParticleSystem>()?.Play(); g.GetComponent<ParticleAutoDestroy>()?.setTimer(25f); }
            }
            catch (Exception e) { Plugin.Once("Burst: " + e.Message); }
        }

        void Fall(Vector3 v) { _phase = Phase.Fall; _onDeck = false; _v = v; _a.transform.SetParent(null, true); }

        public static void TickAll(float dt)
        {
            double now = GameTime.missionElapsedTime;
            for (int i = All.Count - 1; i >= 0; i--) { Wreck w = All[i]; bool keep; try { keep = w.Tick(dt, now); } catch (Exception e) { Plugin.Log("Wreck: " + e); keep = false; try { if (w._a != null) w._a.destroyObject(); } catch { } } if (!keep) { All.RemoveAt(i); w.End(); } }
            foreach (RecoveryPoint rp in Held.Keys.ToList())
                if (Held[rp] <= now) Held.Remove(rp); else rp._lastUsageStartTime = Math.Max(rp._lastUsageStartTime, now - Math.Max(0, rp._landingInterval - 5));      // nobody is cleared to land
        }

        void End()
        {
            if (!_onDeck) { if (_inside && _last.y < .05f && R < .35) Raft(_last, _ship); }
            if (_rp != null) { RecoveryPoint rp = _rp; rp._incomingObjects.RemoveAll(o => o == null || o == _a); rp.CleanUp(); }
        }

        bool Tick(float dt, double now)
        {
            if (_a == null || _ship == null) return false;
            for (int i = _seats.Count - 1; i >= 0; i--) if (now >= _seats[i].at) { var s = _seats[i]; _seats.RemoveAt(i); Pilot.Invoke(_a, new object[] { _a.Ap._pilotIniName, s.pos, s.rot }); }
            Transform t = _a.transform; _last = t.position;
            if (_phase == Phase.Sink)
            {
                // off the bow without enough lift: she mushes down, nose up, one wing dropping
                _v += Vector3.down * _brake * dt; _v = new Vector3(_v.x * (1f - .06f * dt), _v.y, _v.z * (1f - .06f * dt)); t.position += _v * dt / Data.M; t.Rotate(new Vector3(_spin * dt, 0f, _tilt * dt), Space.Self); return true;
            }
            if (_phase == Phase.Fall)
            {
                _v += Vector3.down * 9.81f * dt; t.position += _v * dt / Data.M; t.Rotate(new Vector3(-_spin * dt, 0f, _tilt * dt), Space.Self);
                return true;      // the game itself makes the splash and removes her
            }
            Hold(_rp, now + 20); Vector3 at = t.localPosition; float deck = _rp._position.y - _a._obp._onGroundPivot.y;
            at.y = Mathf.MoveTowards(at.y, deck - _drop / Data.M, 4f * dt / Data.M);
            Vector3 e = t.localEulerAngles; e.x = Mathf.MoveTowardsAngle(e.x, 0f, 20f * dt); e.z = Mathf.MoveTowardsAngle(e.z, _tilt, 40f * dt);
            if (_phase == Phase.Slide || _phase == Phase.Lie && _net) Barrier.Keep(_rp);
            if (_phase == Phase.Slide)
            {
                at += _dir * (_speed * dt / Data.M); e.y += _spin * dt * Mathf.Clamp01(_speed / 25f); _speed -= _brake * dt; _mc?.SetVelocity(Mathf.Max(0f, _speed));
                if (Mathf.Abs(at.x) > _half || at.z > _bow) { t.localPosition = at; t.localEulerAngles = e; Over(_speed); return true; }
                if (_speed <= 0f) { _phase = Phase.Lie; _until = now + FoulTime(); Hold(_rp, _until + 30); }
            }
            else if (_phase == Phase.Lie) { if (now > _until) { _phase = Phase.Push; _side = at.x < 0f ? -1 : 1; } }
            else
            {
                at.x += _side * 1.4f * dt / Data.M;
                if (Mathf.Abs(at.x) > _half) { t.localPosition = at; t.localEulerAngles = e; _inside = false; _dir = new Vector3(_side, 0f, 0f); Over(2f); _tilt = -25f * _side; Data.Say(_a, $"The wreck of {Data.NameOf(_a)} is pushed over the side of {Data.NameOf(_ship)}: the deck is clear", true); return true; }
            }
            t.localPosition = at; t.localEulerAngles = e; _a.setGeoPosition(Utils.worldPositionFromUnityToLongLat(t.position, Globals._currentCenterTile));
            return true;
        }

        void Over(float v) { Held.Remove(_rp); Fall(_ship.transform.TransformDirection(_dir) * Mathf.Max(2f, v) + ShipSpeed(_ship)); _spin = -20f; }

        /// <summary>Someone got out of the sinking aircraft: the same raft as after a parachute.</summary>
        public static void Raft(Vector3 near, ObjectBase ship)
        {
            try
            {
                Vector3 p = near + new Vector3((float)(R - .5) * .6f, 0f, (float)(R - .5) * .6f); p.y = 0f; GeoPosition g = Utils.worldPositionFromUnityToLongLat(p, Globals._currentCenterTile);
                Vessel raft = Singleton<ObjectsManager>.Instance.createShip("Default", "Default", "all_life_raft_single", Singleton<ObjectsManager>.Instance._listOfAllObjects.Count + 1, Singleton<SceneCreator>.Instance.GeoCenterPosition, g, 0, new Vector3(0f, (float)R * 360f, 0f), ship._taskforce, "", true, ship.Nation.Value);
                if (raft != null) { raft.transform.position = p; raft._geoPosition = g; Data.Say(ship, "Somebody got out of the sinking aircraft: there is a raft near " + Data.NameOf(ship), true); }
            }
            catch (Exception e) { Plugin.Once("Raft: " + e); }
        }
    }
}
