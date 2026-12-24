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
        static readonly Dictionary<string, (int, int)> Years = new Dictionary<string, (int, int)>();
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

        /// <summary>First and last year of service of the type, from the ServiceDate of its squadrons; the year of the mission if there is none.</summary>
        static (int, int) YearsOf(string ini)
        {
            if (Years.TryGetValue(ini, out var both)) return both;
            int y = 9999, last = 0;
            try
            {
                IniHandler h = Utils.openIniFile("/aircraft", "/" + ini + "_squadrons.ini", false);
                if (h != null) foreach (string s in h.getNamesOfAllSections())
                {
                    if (!h.GetSectionKeyValues(s).TryGetValue("ServiceDate", out string v) || v == null) continue;
                    MatchCollection m = Regex.Matches(v, @"(19|20)\d\d"); if (m.Count > 0) y = Math.Min(y, int.Parse(m[0].Value)); if (m.Count > 1) last = Math.Max(last, int.Parse(m[1].Value));
                }
            }
            catch { }
            if (y == 9999) y = Singleton<SeaPower.Environment>.Instance.Year;
            return Years[ini] = (y, last > 0 ? last : 9999);
        }

        static Figures Raw(string ini)
        {
            var d = Flat(ini); var (first, last) = YearsOf(ini);
            return new Figures
            {
                EmptyMass = Num(d, "EmptyMass"), MaxFuel = Num(d, "MaxFuel"), Thrust = Num(d, "PerEngineMaxThrust"), ThrustWet = Num(d, "PerEngineMaxAfterburnerThrust"), Power = Num(d, "PerEngineMaxPower"),
                Engines = Math.Max(1, (int)Num(d, "EngineCount")), Stall = Num(d, "StallSpeed"), Span = Num(d, "WingSpan"), PlanArea = Num(d, "BottomArea"), Year = first, LastYear = last
            };
        }

        /// <summary>The type, not one aircraft: light, as she comes home.</summary>
        public static Figures OfType(string ini) { Figures f = Raw(ini); return (f.Thrust > 0 || f.Power > 0) && f.Derive(0, Num(Flat(ini), "SpeedAndRange_Landing")) ? f : null; }
        public static double EmptyOf(string ini) => Num(Flat(ini), "EmptyMass");

        public static Figures Of(Aircraft a)
        {
            var d = Flat(a._obp._objectIniName); Figures f = Raw(a._obp._objectIniName); f.OneOut = Motors.Limps(a);
            if (f.EmptyMass <= 0) f.EmptyMass = a.Ap._emptyMass; if (f.MaxFuel <= 0) f.MaxFuel = a.Ap._maxFuel; if (f.Stall <= 0) f.Stall = a.Ap._stallSpeed; if (f.Span <= 0) f.Span = a.Ap._wingSpan;
            if (f.Thrust <= 0 && f.Power <= 0) { f.Thrust = a.Ap._maxDryThrust; f.ThrustWet = a.Ap._maxWetThrust; f.Engines = Math.Max(1, a.Ap._engineCount); }
            return f.Derive(a.Ap.Mass, Num(d, "SpeedAndRange_Landing")) ? f : null;
        }

        /// <summary>Only what its engines need: the files of the helicopters say little else.</summary>
        public static Figures Of(Helicopter h)
        {
            var d = Flat(h._obp._objectIniName); var (first, last) = YearsOf(h._obp._objectIniName); int n = (int)Num(d, "EngineCount");
            return new Figures { EmptyMass = h._hp._emptyMass, Year = first, LastYear = last, Engines = n > 0 ? n : h._hp._emptyMass < 3000 || first < 1961 ? 1 : 2 };
        }

        public static int SkillOf(ObjectBase o) => o?._crew != null ? (int)o._crew.OverallSkill : 2;

        public static Scene Round(ObjectBase ship, ObjectBase aircraft, bool straight) => Round(ship, SkillOf(aircraft), straight);
        public static Scene Round(ObjectBase ship, int skill, bool straight)
        {
            var env = Singleton<SeaPower.Environment>.Instance; bool night = false; try { night = SensorUtils.IsNightOrWithinHoursOfNight(0f); } catch { }
            return new Scene
            {
                Sea = env.SeaState, MissionYear = env.Year, Night = night, StraightDeck = straight, Length = ship._obp._length > 60f ? ship._obp._length : 250,
                Skill = skill, WindOverDeck = Mathf.Clamp(13f + ship._velocityInKnots, 13f, 30f)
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

        /// <summary>For the turns of the showcase, each carrier by itself.</summary>
        public static int Turn(Dictionary<ObjectBase, int> seen, ObjectBase ship) { seen.TryGetValue(ship, out int n); seen[ship] = n + 1; return n; }

        public static string NameOf(ObjectBase o) { try { return o.Name.Value; } catch { return "?"; } }

        public static void Say(ObjectBase of, string text, bool accident)
        {
            Plugin.Log(text);
            if (of._taskforce != Globals._playerTaskforce || !accident && !Plugin.AllAlerts.Value && Now != Level.Showcase) return;
            try { Globals._mainGameViewModel.RaiseAlert(text); } catch (Exception e) { Plugin.Once("Alert: " + e.Message); }
        }
    }
}
