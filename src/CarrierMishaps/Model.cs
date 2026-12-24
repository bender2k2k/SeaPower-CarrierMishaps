using System;

namespace CarrierMishaps
{
    public enum Outcome { Trap, WaveOff, Miss, RampStrike, DeckCrash }

    /// <summary>The figures of an aircraft that count in a carrier approach. No Unity in this file: the bench runs it without the game.</summary>
    public class Figures
    {
        public double EmptyMass, MaxFuel, Thrust, ThrustWet, Power, Stall, Span, PlanArea; public int Engines = 1, Year = 1965, LastYear = 9999;
        // derived
        public double V, Spare, Back, Aoa, LandingMass, StallAtLanding; public bool Prop;
        /// <summary>An engine is out: she lands on the others.</summary>
        public bool OneOut;

        const double G = 9.81;

        /// <summary>The files give the stall sometimes at full load, sometimes at landing weight. If at landing weight the wing would be too poor, it was at full load.</summary>
        double LandingStall(double m, double s)
        {
            double c = m * G / (.6125 * Sq(Stall * .5144) * s), w = Clamp((1.28 - c) / .3, 0, 1);
            return Stall * (1 - w + w * Math.Sqrt(m / (EmptyMass + MaxFuel)));
        }

        /// <param name="mass">Mass at the moment of landing in kg; 0 = empty and a fifth of the fuel.</param>
        /// <param name="landing">SpeedAndRange_Landing of the file (Mach or knots), 0 if absent.</param>
        public bool Derive(double mass = 0, double landing = 0)
        {
            double m = EmptyMass + .2 * MaxFuel; if (m <= 0 || Stall <= 0 || Span <= 0) return false;
            if (Thrust > 1e6) { Power = Thrust; Thrust = 0; }      // a few turboprops have the power in the wrong place
            Prop = Thrust <= 0;
            double s = .75 * (PlanArea > 0 ? PlanArea : .0052 * m + 10), vs = LandingStall(m, s);
            if (mass > EmptyMass) { double heavy = Math.Min(mass, 1.35 * m); vs *= Math.Sqrt(heavy / m); m = heavy; }
            LandingMass = m; StallAtLanding = vs;
            double land = landing < 3 ? landing * 661 : landing;
            V = Clamp(land, 1.15 * vs, 1.25 * vs);
            double w = m * G, v = V * .5144, ar = Span * Span / s, cl = w / (.6125 * v * v * s), di = cl / (Math.PI * .8 * ar), d0 = .085 / cl;
            int n = OneOut && Engines > 1 ? Engines - 1 : Engines; double t = (Prop ? .75 * Power * n / v : Thrust * n) / w;
            if (!Prop && ThrustWet > Thrust) t += .3 * (ThrustWet - Thrust) * n / w;      // the afterburner lights, but late
            Spare = t - di - d0; Back = di - d0;
            Aoa = cl / (2 * Math.PI * ar / (2 + Math.Sqrt(ar * ar + 4))) * 180 / Math.PI;
            return true;
        }

        /// <summary>How much more than others of her time she breaks down. The navy that flew her has already judged: among the first jets,
        /// a type that was withdrawn after three or four years was a type with troubles. Later a short career has other reasons.</summary>
        public double Trouble
        {
            get
            {
                if (LastYear >= 9999 || LastYear < Year) return 1;
                double early = Clamp((1964 - Year) / 6.0, 0, 1), t = Clamp(Math.Pow(8.5 / Math.Max(3, LastYear - Year), 1.15), 1, 3); return 1 + (t - 1) * early;
            }
        }

        internal static double Clamp(double x, double a, double b) => x < a ? a : x > b ? b : x;
        static double Sq(double x) => x * x;
    }

    /// <summary>What is round the aircraft.</summary>
    public class Scene { public int Sea = 2, MissionYear = 1965, Skill = 2; public double Length = 300, WindOverDeck = 28; public bool Night, StraightDeck; }

    /// <summary>Flies the last twenty-odd seconds of an approach and tells how it ends. The calibration is in docs/MODEL.md.</summary>
    public static class Landing
    {
        static readonly double[] P = { 1.15783, 0.651491, 1.43527, 0.147133, 0.0278156, 1.05309, 0.401025, 0.892352, 2.20234, 4.91516, 0.485558, 1.22987, 0.266393, 0.207228, 0.00270303 };
        internal static readonly double[] Wave = { 0, .1, .3, .8, 1.5, 2.3, 3.2, 4.2, 5.6, 7.2, 9, 11.5, 14 };
        internal static readonly double[] Skill = { 1.45, 1.2, 1, .84, .72 };      // Green, Trained, Seasoned, Veterans, Ultra

        internal static double Table(double y, double[] x, double[] v)
        {
            if (y <= x[0]) return v[0];
            for (int i = 1; i < x.Length; i++) if (y <= x[i]) return v[i - 1] + (v[i] - v[i - 1]) * (y - x[i - 1]) / (x[i] - x[i - 1]);
            return v[v.Length - 1];
        }
        /// <summary>How late the engine answers: the year of the aircraft.</summary>
        public static double EngineLag(double y) => Table(y, new double[] { 1946, 1950, 1956, 1966, 1980, 2000 }, new[] { 2.0, 1.7, 1.35, 1, .8, .65 });
        /// <summary>Mirror, training, automatic aids: the year of the mission.</summary>
        public static double Aids(double y) => Table(y, new double[] { 1946, 1954, 1958, 1966, 1980, 2000, 2016 }, new[] { 1.6, 1.45, 1.22, 1, .9, .82, .68 });

        public static Outcome Fly(Figures f, Scene c, Random r)
        {
            const double dt = .15, g = 9.81;
            int sea = Math.Max(0, Math.Min(12, c.Sea)); double hs = Wave[sea], bf = sea, lam = 39 * hs;
            double A = hs > 0 ? hs / (1 + 1.2 * Math.Pow(c.Length / lam, 2)) : 0, Tp = Math.Max(7, 5 * Math.Sqrt(hs));
            double skill = Skill[Math.Max(0, Math.Min(4, c.Skill))] * Aids(Math.Max(c.MissionYear, 1946));
            double V = f.V * .5144, cl = V - Math.Min(c.WindOverDeck, .4 * f.V) * .5144, T = Math.Min(25, 1000 / cl); int M = (int)(T / dt);
            double lag = f.Prop ? P[6] : P[5] * EngineLag(f.Year), up = Math.Max(.02, f.Spare) * g * .9, dn = .12 * g;
            double a = Math.Min(16, f.Aoa), look = 1 + P[4] * Math.Max(0, a - 8), sb = P[0] * skill * look * (V / 62) * (c.Night ? P[2] : 1) * (c.StraightDeck ? 1.15 : 1);
            double tb = P[1] * (1 + P[14] * bf), sd = Math.Sqrt(dt), clear = 2.9 + Math.Min(1.3, Math.Max(-.6, (c.Length - 250) / 70));
            double s = sb * Math.Exp(P[7] * N(r) - P[7] * P[7] / 2), ph = 2 * Math.PI * r.NextDouble(), am = A * .8 * Math.Sqrt(-2 * Math.Log(1 - r.NextDouble()));
            double h = 1.2 * s * N(r), w = .4 * s * N(r), th = 0, e = 0, gu = 0; bool wave = false, dec = false;
            for (int i = 0; i < M; i++)
            {
                double t = T - i * dt, k = Math.Min(1, .25 + t / 14);
                e += -e / 2 * dt + s * k * sd * N(r); gu += -gu / 1.5 * dt + tb * sd * N(r);
                double see = h + e - P[13], cmd = wave ? up : -P[12] * see - 1.15 * w; cmd = Figures.Clamp(cmd, -dn, up);
                th += (cmd - th) * dt / lag; w += (th + .45 * gu - (t > 1.5 && t < 4 ? P[3] : 0) + f.Back * .2 * w) * dt; h += w * dt;
                if (dec || t >= 3.2) continue;
                dec = true; double dk0 = am * Math.Sin(ph + 2 * Math.PI * t / Tp), est = h + w * 1.8 - .6 * dk0 + P[10] * (c.Night ? 1.5 : 1) * N(r);
                if (est < -P[8] || est > P[9] || Math.Abs(dk0) > 2.6) wave = true;
            }
            double dk = am * Math.Sin(ph), vk = am * 2 * Math.PI / Tp * Math.Cos(ph), x = h - dk;
            if (x < -clear) return Outcome.RampStrike;
            if (wave) return Outcome.WaveOff;
            if (cl * .0612 - w + vk > 7.4) return Outcome.DeckCrash;
            if (r.NextDouble() < CarrierMishaps.Engines.GearFails(f)) return Outcome.DeckCrash;
            return x > (c.StraightDeck ? P[11] + 1.25 : P[11]) ? Outcome.Miss : Outcome.Trap;
        }

        internal static double N(Random r) => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble());

        static int Rank(Outcome o) => o == Outcome.Trap ? 0 : o == Outcome.WaveOff ? 1 : o == Outcome.Miss ? 2 : 3;

        /// <summary>Realistic: as flown. Dramatic: the worst of four approaches. Rare: two accidents out of three become a wave-off.</summary>
        public static Outcome Decide(Figures f, Scene c, Level level, Random r)
        {
            if (level == Level.Off) return Outcome.Trap;
            Outcome o = Fly(f, c, r);
            if (level == Level.Dramatic) for (int i = 0; i < 3; i++) { Outcome p = Fly(f, c, r); if (Rank(p) == 3 || Rank(o) < 3 && i == 0 && Rank(p) > Rank(o)) o = p; }
            if (level == Level.Rare)
            {
                if (Rank(o) == 3 && r.NextDouble() < .67) o = Outcome.WaveOff;
                if (o == Outcome.Miss && c.StraightDeck && r.NextDouble() < .67 || Rank(o) is 1 or 2 && r.NextDouble() < .5) o = Outcome.Trap;
            }
            return o;
        }
    }

    public enum Sortie { Fine, WeakCatapult, Sinks, EngineOut, EngineOutFlies }

    /// <summary>Engines that stop: the technology of the aircraft and the maintenance on board. The worst moment is full power on the catapult.</summary>
    public static class Engines
    {
        static readonly double[] Upkeep = { 1.8, 1.3, 1, .8, .65 };
        /// <summary>For one engine and one launch.</summary>
        static double PerLaunch(double year) => Math.Exp(Landing.Table(year, new double[] { 1946, 1954, 1960, 1970, 1985, 2005 }, new[] { Math.Log(1.6e-4), Math.Log(7e-5), Math.Log(3.5e-5), Math.Log(1.3e-5), Math.Log(4e-6), Math.Log(1.5e-6) }));
        public static double AtLaunch(Figures f, int skill) => PerLaunch(f.Year) * f.Trouble * Upkeep[Math.Max(0, Math.Min(4, skill))];
        /// <summary>For one engine and one hour in the air.</summary>
        public static double PerHour(Figures f, int skill) => 1.7 * AtLaunch(f, skill);
        /// <summary>One engine of several stops: how often it takes the aircraft with it, by fire or by breaking up.</summary>
        public static double Burns(Figures f) => Landing.Table(f.Year, new double[] { 1950, 1960, 1975, 2000 }, new[] { .3, .22, .1, .04 });
        /// <summary>Landing gear, hydraulics: rare, but not for the troubled types.</summary>
        public static double GearFails(Figures f) => f.Trouble <= 1 ? 0 : 4e-4 * (f.Trouble - 1);
    }

    /// <summary>From the catapult, or from the end of the deck run, until she climbs.</summary>
    public static class Launch
    {
        const double G = 9.81;

        public static Sortie Fly(Figures f, Scene c, double mass, int shipSkill, bool catapult, Random r)
        {
            double full = Math.Max(mass, f.EmptyMass * 1.05), vs = f.StallAtLanding * Math.Sqrt(full / f.LandingMass), V0 = vs * .5144, s = .75 * (f.PlanArea > 0 ? f.PlanArea : .0052 * f.EmptyMass + 10), ar = f.Span * f.Span / s;
            double cl = full * G / (.6125 * V0 * V0 * s), all = (f.Prop ? .75 * f.Power * f.Engines / V0 : Math.Max(f.Thrust, f.ThrustWet) * f.Engines) / (full * G);
            double old = Landing.Table(c.MissionYear, new double[] { 1950, 1956, 1965, 1980, 2000 }, new[] { 1.2, 1.1, 1, .85, .7 }), sk = (1 + .5 * (Landing.Skill[Math.Max(0, Math.Min(4, c.Skill))] - 1)) * Landing.Aids(Math.Max(1946, c.MissionYear)) * (c.Night ? 1.18 : 1);
            bool weak = catapult && r.NextDouble() < Landing.Table(c.MissionYear, new double[] { 1950, 1956, 1965, 1980, 2000 }, new[] { 3e-4, 1.5e-4, 5e-5, 1.5e-5, 4e-6 }) * (.6 + .4 * Landing.Skill[Math.Max(0, Math.Min(4, shipSkill))]);
            bool stop = r.NextDouble() < f.Engines * Engines.AtLaunch(f, shipSkill); double tw = stop ? all * (f.Engines - 1) / f.Engines : all;
            double marg = .15 + .035 * old * Landing.N(r) - (weak ? Math.Abs(.12 + .09 * Landing.N(r)) : 0);
            bool sinks = Sinks(f, c, tw, cl, ar, V0, marg, sk, r);
            if (stop) return sinks || tw <= 0 || r.NextDouble() < Engines.Burns(f) ? Sortie.EngineOut : Sortie.EngineOutFlies;
            return !sinks ? Sortie.Fine : weak ? Sortie.WeakCatapult : Sortie.Sinks;
        }

        static bool Sinks(Figures f, Scene c, double tw, double cl, double ar, double V0, double marg, double sk, Random r)
        {
            const double dt = .1; int sea = Math.Max(0, Math.Min(12, c.Sea)); double hs = Landing.Wave[sea], lam = 39 * hs, A = hs > 0 ? hs / (1 + 1.2 * Math.Pow(c.Length / lam, 2)) : 0, Tp = Math.Max(7, 5 * Math.Sqrt(hs));
            double h = 14 + 5 * Figures.Clamp((c.Length - 230) / 90, 0, 1), V = V0 * (1 + marg), w = r.NextDouble() < .25 * sk ? -A * .8 * 2 * Math.PI / Tp * Math.Abs(Landing.N(r)) : 0, late = .35 * sk * Math.Exp(.35 * Landing.N(r)), peak = 1.04 + .02 * Landing.N(r);
            for (int i = 0; i < 130; i++)
            {
                double t = i * dt, q = V / V0 * (V / V0), lift = Math.Min(q * Figures.Clamp(.55 + .5 * (t - late) / .9, .55, 1) * .98, 1.12 * peak); if (q < .72) lift *= .8;
                V += (tw - cl * lift / Math.Max(q, .3) * lift / (Math.PI * .8 * ar) - .085 / cl * q) * G * dt; if (V < .4 * V0) return true;
                w = Math.Min(4, w + (lift - 1) * G * dt); h += w * dt; if (h < 0) return true; if (h > 40 && t > 5) return false;
            }
            return false;
        }

        public static Sortie Decide(Figures f, Scene c, double mass, int shipSkill, bool catapult, Level level, Random r)
        {
            if (level == Level.Off) return Sortie.Fine;
            Sortie s = Fly(f, c, mass, shipSkill, catapult, r); if (level == Level.Dramatic) for (int i = 0; i < 3 && s == Sortie.Fine; i++) s = Fly(f, c, mass, shipSkill, catapult, r);
            return level == Level.Rare && s != Sortie.Fine && r.NextDouble() < .67 ? Sortie.Fine : s;
        }
    }

    public enum Touch { Down, NotNow, Topples, Overboard }

    /// <summary>A helicopter over a moving deck: the pilot waits for a quiet moment; if there is none, he goes away and comes back.</summary>
    public static class Hover
    {
        public static Touch Fly(double mass, Scene c, bool haulDown, Random r)
        {
            int sea = Math.Max(0, Math.Min(12, c.Sea)); double hs = Landing.Wave[sea], k = 126 / Math.Max(60, c.Length), T = 7 + .02 * c.Length, az = .78 * hs * k / 4, vz = az * 2 * Math.PI / T, sr = 4.2 * hs * k / 4;
            double sk = (1 + .4 * (Landing.Skill[Math.Max(0, Math.Min(4, c.Skill))] - 1)) * (c.Night ? 1.22 : 1), v = 0, a = 0; bool quiet = false;
            for (int i = 0; i < 3 && !quiet; i++)
            {
                v = vz * Landing.N(r); a = sr * Landing.N(r); quiet = Math.Abs(v + .25 * sk * vz * Landing.N(r)) < .42 && Math.Abs(a + .2 * sk * sr * Landing.N(r)) < 2.6;
            }
            if (!quiet) return Touch.NotNow;
            double late = .22 + .08 * sk; v += late * vz * Landing.N(r); a += late * sr * Landing.N(r);
            double gust = (1 + .1 * sea) * Math.Pow(5000 / Math.Max(1200, mass), .25) * sk * Math.Exp(.13 * 1.9 * Landing.N(r)), sink = 1.1 + v + .3 * gust * Landing.N(r), x = Landing.N(r), z = Landing.N(r);
            double aside = .4 * gust * (haulDown ? .7 : 1) * Math.Sqrt(x * x + z * z) * (1 + .04 * Math.Abs(a)), room = 3.6 * (c.Length < 200 ? .9 + Math.Max(0, c.Length - 110) * .005 : 3);
            if (aside > room) return Touch.Overboard;
            return sink > 4.6 || Math.Abs(a) > (haulDown ? 10 : 8.5) ? Touch.Topples : Touch.Down;
        }

        public static Touch Decide(double mass, Scene c, bool haulDown, Level level, Random r)
        {
            if (level == Level.Off) return Touch.Down;
            Touch t = Fly(mass, c, haulDown, r); if (level == Level.Dramatic) for (int i = 0; i < 3 && t < Touch.Topples; i++) { Touch u = Fly(mass, c, haulDown, r); if (u >= Touch.Topples) t = u; }
            return level == Level.Rare && t >= Touch.Topples && r.NextDouble() < .67 ? Touch.NotNow : t;
        }
    }

    public enum Level { Off, Rare, Realistic, Dramatic, Showcase }
}
