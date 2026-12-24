using System;

namespace CarrierMishaps
{
    public enum Outcome { Trap, WaveOff, Miss, RampStrike, DeckCrash }

    /// <summary>The figures of an aircraft that count in a carrier approach. No Unity in this file: the bench runs it without the game.</summary>
    public class Figures
    {
        public double EmptyMass, MaxFuel, Thrust, ThrustWet, Power, Stall, Span, PlanArea; public int Engines = 1, Year = 1965;
        // derived
        public double V, Spare, Back, Aoa, LandingMass; public bool Prop;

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
            LandingMass = m;
            double land = landing < 3 ? landing * 661 : landing;
            V = Clamp(land, 1.15 * vs, 1.25 * vs);
            double w = m * G, v = V * .5144, ar = Span * Span / s, cl = w / (.6125 * v * v * s), di = cl / (Math.PI * .8 * ar), d0 = .085 / cl;
            double t = (Prop ? .75 * Power * Engines / v : Thrust * Engines) / w;
            if (!Prop && ThrustWet > Thrust) t += .3 * (ThrustWet - Thrust) * Engines / w;      // the afterburner lights, but late
            Spare = t - di - d0; Back = di - d0;
            Aoa = cl / (2 * Math.PI * ar / (2 + Math.Sqrt(ar * ar + 4))) * 180 / Math.PI;
            return true;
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
        static readonly double[] Wave = { 0, .1, .3, .8, 1.5, 2.3, 3.2, 4.2, 5.6, 7.2, 9, 11.5, 14 };
        static readonly double[] Skill = { 1.45, 1.2, 1, .84, .72 };      // Green, Trained, Seasoned, Veterans, Ultra

        static double Table(double y, double[] x, double[] v)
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
            return x > (c.StraightDeck ? P[11] + 1.25 : P[11]) ? Outcome.Miss : Outcome.Trap;
        }

        static double N(Random r) => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble());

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

    public enum Level { Off, Rare, Realistic, Dramatic, Showcase }
}
