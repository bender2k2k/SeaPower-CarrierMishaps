using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.silvio.seapower.carriermishaps", Name = "Carrier Mishaps", Version = "0.3.0";
        internal static ConfigEntry<Level> Frequency; internal static ConfigEntry<bool> AllAlerts; internal static ConfigEntry<float> FoulMin, FoulMax; internal static ConfigEntry<bool> Launches, Helicopters, EnginesStop, AiWaits; internal static ConfigEntry<KeyboardShortcut> KeyNext, KeyEngine;
        static StreamWriter _file; static readonly HashSet<string> Said = new HashSet<string>();

        void Awake()
        {
            Frequency = Config.Bind("General", "Frequency", Level.Realistic, "Off, Rare, Realistic, Dramatic; Showcase makes every kind of landing happen in turn, to see them all. A mission can set its own with the variable CarrierMishaps.");
            AllAlerts = Config.Bind("Landings", "AlertEveryFailedPass", false, "True: a message also for wave-offs and missed wires. False: only for accidents and for the barrier. All of them are always in BepInEx/CarrierMishaps/CarrierMishaps.log.");
            Launches = Config.Bind("What", "Launches", true, "Weak catapults, aircraft that sink off the bow, engines that stop at the launch.");
            Helicopters = Config.Bind("What", "Helicopters", true, "Helicopters on moving decks: the pilot may go away and come back, topple or slide overboard.");
            EnginesStop = Config.Bind("What", "EnginesInFlight", true, "Engines of the aircraft of a ship can also stop in flight; far less often than at the launch.");
            AiWaits = Config.Bind("AI", "WaitsInRoughSea", true, "In a sea that would cost her too many aircraft, a ship of the AI launches only if she is under attack or if there is an important target. The aircraft wait on board, ready. Launches ordered by the mission always go.");
            KeyNext = Config.Bind("Keys", "ForceNext", new KeyboardShortcut(KeyCode.M, KeyCode.LeftControl), "For the selected aircraft: chooses how her next landing ends, or her launch if she is on deck. Press again for the next choice.");
            KeyEngine = Config.Bind("Keys", "StopEngine", new KeyboardShortcut(KeyCode.M, KeyCode.LeftControl, KeyCode.LeftShift), "For the selected aircraft in flight: an engine stops now.");
            FoulMin = Config.Bind("Deck", "FouledMinutesMin", 4f, "Least time to clear the deck after an accident or a barrier engagement.");
            FoulMax = Config.Bind("Deck", "FouledMinutesMax", 10f, "Longest time to clear the deck.");
            try { string d = System.IO.Path.Combine(Paths.BepInExRootPath, "CarrierMishaps"); Directory.CreateDirectory(d); _file = new StreamWriter(System.IO.Path.Combine(d, "CarrierMishaps.log"), false) { AutoFlush = true }; } catch { }
            Patches.Install(new Harmony(Guid));
            Log(Name + " " + Version + " loaded"); Logger.LogWarning(Name + " " + Version + " loaded");
            var go = new GameObject("CarrierMishaps_Runner"); DontDestroyOnLoad(go); go.hideFlags = HideFlags.HideAndDontSave; go.AddComponent<Runner>();
        }

        internal static void Log(string m) { try { _file?.WriteLine($"{DateTime.Now:HH:mm:ss} {m}"); } catch { } }
        internal static void Once(string m) { if (Said.Add(m.Length > 160 ? m.Substring(0, 160) : m)) Log(m); }
    }

    internal class Runner : MonoBehaviour
    {
        object _mission;

        void Update()
        {
            if (_mission != null) try { Keys.Tick(); } catch (Exception e) { Plugin.Once("Keys: " + e); }
            object now = Globals._playerTaskforce; if (ReferenceEquals(now, _mission)) return;
            _mission = now; Pass.Reset(); Wreck.Reset(); GoAround.Forget(); Barrier.Reset(); Data.Reset(); Motors.Reset(); Takeoff.Reset(); HeliPass.Reset(); Keys.Reset(); RoughSea.Reset(); if (now != null) Plugin.Log("Mission started");
        }

        void FixedUpdate()
        {
            if (_mission == null || GameTime.IsPaused()) return;
            float dt = GameTime.fixedDeltaTime;
            try { Wreck.TickAll(dt); } catch (Exception e) { Plugin.Once("Wreck: " + e); }
            try { Pass.TickAll(); } catch (Exception e) { Plugin.Once("Pass: " + e); }
            try { Motors.TickAll(); } catch (Exception e) { Plugin.Once("Engines: " + e); }
            try { Barrier.TickAll(dt); } catch (Exception e) { Plugin.Once("Barrier: " + e); }
        }
    }
}
