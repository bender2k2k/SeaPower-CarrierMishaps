using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using SeaPower;
using UnityEngine;

namespace CarrierMishaps
{
    /// <summary>What the model needs to know, taken from the files of the game and of the mods: nothing has to be added to them.</summary>
    internal static class Data
    {
        static readonly Dictionary<string, Dictionary<string, string>> Files = new Dictionary<string, Dictionary<string, string>>();
        static readonly Dictionary<string, int> Years = new Dictionary<string, int>();
        internal static readonly System.Random Rnd = new System.Random();
        internal const float M = 67.200066f;      // metres in a unit of the game

        public static void Reset() { Files.Clear(); Years.Clear(); }

        static Dictionary<string, string> Flat(string ini)
        {
            if (Files.TryGetValue(ini, out var d)) return d;
            d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                IniHandler h = Utils.openIniFile("/aircraft", "/" + ini + ".ini", false);
                if (h != null) foreach (string s in h.getNamesOfAllSections()) foreach (var p in h.GetSectionKeyValues(s)) if (!d.ContainsKey(p.Key)) d[p.Key] = p.Value;
            }
            catch (Exception e) { Plugin.Once("File of " + ini + ": " + e.Message); }
            return Files[ini] = d;
        }

        static double Num(Dictionary<string, string> d, string k)
        {
            if (!d.TryGetValue(k, out string v) || v == null) return 0;
            Match m = Regex.Match(v, @"^\s*-?[0-9]*\.?[0-9]+"); return m.Success && double.TryParse(m.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double x) ? x : 0;
        }

        /// <summary>First year of service of the type, from the ServiceDate of its squadrons; the year of the mission if there is none.</summary>
        static int YearOf(string ini)
        {
            if (Years.TryGetValue(ini, out int y)) return y;
            y = 9999;
            try
            {
                IniHandler h = Utils.openIniFile("/aircraft", "/" + ini + "_squadrons.ini", false);
                if (h != null) foreach (string s in h.getNamesOfAllSections())
                {
                    if (!h.GetSectionKeyValues(s).TryGetValue("ServiceDate", out string v) || v == null) continue;
                    Match m = Regex.Match(v, @"(19|20)\d\d"); if (m.Success) y = Math.Min(y, int.Parse(m.Value));
                }
            }
            catch { }
            if (y == 9999) y = Singleton<SeaPower.Environment>.Instance.Year;
            return Years[ini] = y;
        }

        public static Figures Of(Aircraft a)
        {
            var d = Flat(a._obp._objectIniName);
            var f = new Figures
            {
                EmptyMass = Num(d, "EmptyMass"), MaxFuel = Num(d, "MaxFuel"), Thrust = Num(d, "PerEngineMaxThrust"), ThrustWet = Num(d, "PerEngineMaxAfterburnerThrust"), Power = Num(d, "PerEngineMaxPower"),
                Engines = Math.Max(1, (int)Num(d, "EngineCount")), Stall = Num(d, "StallSpeed"), Span = Num(d, "WingSpan"), PlanArea = Num(d, "BottomArea"), Year = YearOf(a._obp._objectIniName)
            };
            if (f.EmptyMass <= 0) f.EmptyMass = a.Ap._emptyMass; if (f.MaxFuel <= 0) f.MaxFuel = a.Ap._maxFuel; if (f.Stall <= 0) f.Stall = a.Ap._stallSpeed; if (f.Span <= 0) f.Span = a.Ap._wingSpan;
            if (f.Thrust <= 0 && f.Power <= 0) { f.Thrust = a.Ap._maxDryThrust; f.ThrustWet = a.Ap._maxWetThrust; f.Engines = Math.Max(1, a.Ap._engineCount); }
            return f.Derive(a.Ap.Mass, Num(d, "SpeedAndRange_Landing")) ? f : null;
        }

        public static Scene Round(ObjectBase ship, ObjectBase aircraft, bool straight)
        {
            var env = Singleton<SeaPower.Environment>.Instance; bool night = false; try { night = SensorUtils.IsNightOrWithinHoursOfNight(0f); } catch { }
            return new Scene
            {
                Sea = env.SeaState, MissionYear = env.Year, Night = night, StraightDeck = straight, Length = ship._obp._length > 60f ? ship._obp._length : 250,
                Skill = aircraft._crew != null ? (int)aircraft._crew.OverallSkill : 2, WindOverDeck = Mathf.Clamp(13f + ship._velocityInKnots, 13f, 30f)
            };
        }

        /// <summary>The mission prevails over the settings: CarrierMishaps=Off, Rare, Realistic, Dramatic or Showcase in its [CampaignVariables].</summary>
        public static Level Now
        {
            get
            {
                try
                {
                    if (Singleton<MissionManager>.InstanceExists() && Singleton<MissionManager>.Instance._campaignVariables.TryGetValue("CarrierMishaps", out var v) && Enum.TryParse(v._stringValue?.Trim(), true, out Level l)) return l;
                }
                catch { }
                return Plugin.Frequency.Value;
            }
        }

        public static string NameOf(ObjectBase o) { try { return o.Name.Value; } catch { return "?"; } }

        public static void Say(ObjectBase of, string text, bool accident)
        {
            Plugin.Log(text);
            if (of._taskforce != Globals._playerTaskforce || !accident && !Plugin.AllAlerts.Value && Now != Level.Showcase) return;
            try { Globals._mainGameViewModel.RaiseAlert(text); } catch (Exception e) { Plugin.Once("Alert: " + e.Message); }
        }
    }
}
