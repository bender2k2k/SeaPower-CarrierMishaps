using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>Accidents to order, for the selected aircraft.</summary>
    internal static class Keys
    {
        static readonly Dictionary<ObjectBase, object> Forced = new Dictionary<ObjectBase, object>();
        static readonly object[] Landing = { Outcome.WaveOff, Outcome.Miss, Outcome.RampStrike, Outcome.DeckCrash, null }, Launching = { Sortie.WeakCatapult, Sortie.Sinks, Sortie.EngineOut, Sortie.EngineOutFlies, null }, Heli = { Touch.NotNow, Touch.Topples, Touch.Overboard, null }, HeliUp = { Sortie.EngineOut, null };

        public static void Reset() => Forced.Clear();
        public static bool Peek<T>(ObjectBase o, out T end) { end = default; if (o == null || !Forced.TryGetValue(o, out object x) || !(x is T t)) return false; end = t; return true; }
        public static bool Take<T>(ObjectBase o, out T end) { if (!Peek(o, out end)) return false; Forced.Remove(o); return true; }

        static bool Pressed(KeyboardShortcut k)
        {
            if (k.MainKey == KeyCode.None || !Input.GetKeyDown(k.MainKey)) return false; bool c = false, s = false, a = false;
            foreach (KeyCode m in k.Modifiers)
                if (m == KeyCode.LeftControl || m == KeyCode.RightControl) c = true; else if (m == KeyCode.LeftShift || m == KeyCode.RightShift) s = true; else if (m == KeyCode.LeftAlt || m == KeyCode.RightAlt || m == KeyCode.AltGr) a = true; else if (!Input.GetKey(m)) return false;
            return (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) == c && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) == s && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) == a;
        }

        public static void Tick()
        {
            bool next = Pressed(Plugin.KeyNext.Value), engine = Pressed(Plugin.KeyEngine.Value); if (!next && !engine) return;
            ObjectBase o = Singleton<RenderPosition>.Instance.getSelectedObject(); if (!(o is Aircraft) && !(o is Helicopter)) { Tell(null, "Carrier Mishaps: select an aircraft or a helicopter first"); return; }
            if (o.IsDestroyed) return; bool heli = o is Helicopter, up = o is Aircraft a && a._isInFlight || o is Helicopter h && h._isInFlight;
            string st = o._flightDeckState; if (engine) { if (up || st == nameof(Circuit) || st == nameof(HoldingPattern)) { Plugin.Log($"{Data.NameOf(o)}: engine stopped by the keys"); Motors.Stop(o); } else Tell(o, "an engine can be stopped only in flight; on deck use " + Plugin.KeyNext.Value); return; }
            bool launch = o._homeBase?._obp?._flightDeck?.FlightDeckTasks.Any(t => t is LaunchTask && t.Vehicle == o) == true;
            object[] list = launch ? heli ? HeliUp : Launching : heli ? Heli : Landing; Forced.TryGetValue(o, out object now); int i = now == null ? -1 : Array.IndexOf(list, now); object to = list[(i + 1) % list.Length];
            if (Equals(to, Sortie.EngineOutFlies) && o is Aircraft p && p.Ap._engineCount < 2) to = null;
            if (to == null) Forced.Remove(o); else Forced[o] = to; Tell(o, (launch ? "launch: " : "next landing: ") + Words(to));
        }

        static string Words(object x) => x switch
        {
            Outcome.WaveOff => "waved off", Outcome.Miss => "misses the wires (barrier on a straight deck)", Outcome.RampStrike => "ramp strike", Outcome.DeckCrash => "crash on deck",
            Sortie.WeakCatapult => "weak catapult", Sortie.Sinks => "sinks off the bow", Sortie.EngineOut => "engine failure, lost", Sortie.EngineOutFlies => "engine failure, climbs on the other",
            Touch.NotNow => "goes round again", Touch.Topples => "topples on deck", Touch.Overboard => "slides overboard", _ => "left to chance"
        };

        static void Tell(ObjectBase o, string text)
        {
            text = o == null ? text : Data.NameOf(o) + " - " + text; Plugin.Log("Keys: " + text);
            try { o?.ShowOrderFeedback(text, 6f); } catch { }
            try { Globals._mainGameViewModel.RaiseAlert(text); } catch { }
        }
    }
}
