using System;
using System.Collections.Generic;
using System.Linq;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>The barrier of the straight decks: two stanchions and a net across the deck, up when and while an aircraft lands, down once she has stopped or, if she is in the net, when she is moved.</summary>
    internal class Barrier
    {
        static readonly Dictionary<RecoveryPoint, Barrier> All = new Dictionary<RecoveryPoint, Barrier>(); static Material _mat;
        const float U = 1f / Data.M, High = 3.6f; readonly ObjectBase _ship; readonly GameObject _go; readonly RecoveryPoint _rp; float _up; double _seen = -1e9, _low = -1e9;

        public static void Reset() { foreach (Barrier b in All.Values) if (b._go != null) UnityEngine.Object.Destroy(b._go); All.Clear(); }

        /// <summary>A little ahead of where those that take a wire stop.</summary>
        public static Vector3 Place(RecoveryPoint rp)
        {
            Vector3 ahead = Quaternion.Euler(0f, rp._rotation, 0f) * Vector3.forward; float run = rp._exitPosition == Vector3.zero ? 90f * U : Vector3.Dot(rp._exitPosition - rp._position, ahead);
            return rp._position + ahead * (Mathf.Clamp(run, 50f * U, 130f * U) + 16f * U);
        }

        public static void Want(Pass p)
        {
            if (!p.Straight || p.Ship == null) return;
            if (!All.TryGetValue(p.Point, out Barrier b)) { try { All[p.Point] = b = new Barrier(p); } catch (Exception e) { Plugin.Once("Barrier: " + e); All[p.Point] = null; } }
            if (b != null) b._seen = GameTime.missionElapsedTime;
        }

        static Barrier Get(Pass p) => p != null && p.Straight && All.TryGetValue(p.Point, out Barrier b) ? b : null;

        /// <summary>She has stopped in the wires, or she is being drawn out of the net: down with it, also if another is already on approach.</summary>
        public static void Lower(Pass p) { Barrier b = Get(p); if (b == null) return; b._low = GameTime.missionElapsedTime; }

        /// <summary>A wreck slides towards it, or lies in it: it stays up.</summary>
        public static void Keep(RecoveryPoint rp) { if (rp != null && All.TryGetValue(rp, out Barrier b)) b._seen = GameTime.missionElapsedTime; }

        /// <summary>Flat on the deck: she may taxi over it.</summary>
        public static bool Down(Pass p) { Barrier b = Get(p); return b == null || b._go == null || b._up < .03f; }

        /// <summary>Somebody on deck is about to cross it, or stands on it.</summary>
        public static bool Blocked(Pass p) { Barrier b = Get(p); return b != null && b.Traffic(); }

        bool Traffic()
        {
            FlightDeck deck = _ship._obp?._flightDeck; if (deck?.FlightDeckTasks == null) return false;
            Vector3 at = Place(_rp); Quaternion back = Quaternion.Euler(0f, -_rp._rotation, 0f);
            foreach (FlightDeckTask t in deck.FlightDeckTasks)
            {
                ObjectBase o = t?.Vehicle; IState s = t?._stateMachine?.CurrentState; if (o == null || o.IsDestroyed || s == null || s is Rollout || s is SeaPower.Approach || s is Circuit || s is FinishFlightDeckTask) continue;
                Vector3 v = back * (_ship.transform.InverseTransformPoint(o.transform.position) - at) * Data.M; float half = .5f * Mathf.Max(8f, o._obp._length);
                if (Mathf.Abs(v.y) > 5f || Mathf.Abs(v.x) > 12.5f + half) continue;           // in the hangar, in the air, over the side
                if (Mathf.Abs(v.z) < half + 3f || (s is Taxi || s is OpenHangarDoors || s is RaiseElevator) && v.z < 0f && v.z > -70f) return true;     // on her way, or waiting for the lift
            }
            return false;
        }

        Barrier(Pass p)
        {
            _rp = p.Point; _ship = p.Ship; float half = Mathf.Min(12.5f, .05f * _ship._obp._length); _go = new GameObject("CarrierMishaps_Barrier"); _go.transform.SetParent(_ship.transform, false);
            _go.transform.localPosition = Place(p.Point); _go.transform.localEulerAngles = new Vector3(90f, p.Point._rotation, 0f); _go.layer = _ship.gameObject.layer;
            var v = new List<Vector3>(); var tri = new List<int>();
            void Bar(Vector3 a, Vector3 b, float r)
            {
                Vector3 d = (b - a).normalized, s = Vector3.Cross(d, Mathf.Abs(d.z) > .9f ? Vector3.up : Vector3.forward).normalized * r, t = Vector3.Cross(d, s).normalized * r; int n = v.Count;
                foreach (Vector3 e in new[] { a, b }) { v.Add(e + s); v.Add(e + t); v.Add(e - s); v.Add(e - t); }
                for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; tri.AddRange(new[] { n + i, n + j, n + 4 + j, n + i, n + 4 + j, n + 4 + i, n + i, n + 4 + j, n + j, n + i, n + 4 + i, n + 4 + j }); }
            }
            foreach (int x in new[] { -1, 1 }) Bar(new Vector3(x * half, 0f, 0f), new Vector3(x * half, High, 0f), .16f);
            foreach (float y in new[] { .35f, High - .1f }) Bar(new Vector3(-half, y, 0f), new Vector3(half, y, 0f), .05f);
            for (float x = -half + .8f; x < half; x += .9f) Bar(new Vector3(x, .35f, 0f), new Vector3(x, High - .1f, 0f), .035f);
            var m = new Mesh { name = "CM_barrier", vertices = v.Select(q => q * U).ToArray(), triangles = tri.ToArray(), uv = v.Select(q => new Vector2(.5f, .5f)).ToArray() }; m.RecalculateNormals(); m.RecalculateBounds();
            _go.AddComponent<MeshFilter>().sharedMesh = m; _go.AddComponent<MeshRenderer>().sharedMaterial = Paint(_ship);
        }

        static Material Paint(ObjectBase ship)
        {
            if (_mat != null) return _mat;
            Material src = null; foreach (var r in ship.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MainTex")) { src = r.sharedMaterial; break; }
            _mat = src != null ? new Material(src) : new Material(Shader.Find("Standard")); var t = new Texture2D(4, 4, TextureFormat.RGBA32, false); t.SetPixels(Enumerable.Repeat(new Color(.80f, .78f, .70f), 16).ToArray()); t.Apply();
            _mat.mainTexture = t; if (_mat.HasProperty("_SpecTex")) _mat.SetTexture("_SpecTex", null); return _mat;
        }

        public static void TickAll(float dt)
        {
            foreach (var p in All.ToList())
            {
                Barrier b = p.Value; if (b == null) continue; if (b._go == null || b._ship == null) { All.Remove(p.Key); continue; }
                double now = GameTime.missionElapsedTime; float to = now - b._low > 1.5 && now - b._seen < 1.5 && !b.Traffic() ? 1f : 0f; if (Mathf.Approximately(b._up, to)) continue;
                b._up = Mathf.MoveTowards(b._up, to, dt / 2.5f); Vector3 e = b._go.transform.localEulerAngles; b._go.transform.localEulerAngles = new Vector3(90f * (1f - b._up), e.y, 0f);
            }
        }
    }
}
