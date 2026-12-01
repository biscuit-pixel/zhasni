using System;
using System.Text.RegularExpressions;

namespace Zhasni
{
    public enum TickResult { None, Warn, Fire, Missed }

    /// <summary>
    /// Odpočet bez UI a bez vedľajších účinkov. Čas dostáva zvonku, takže sa dá testovať.
    /// </summary>
    public sealed class Countdown
    {
        public static readonly TimeSpan WarnAt = TimeSpan.FromSeconds(60);
        static readonly TimeSpan SleepTolerance = TimeSpan.FromSeconds(10);

        DateTime lastUtc;
        TimeSpan lastAwake;
        bool warned;

        public bool Armed { get; private set; }
        public DateTime DeadlineUtc { get; private set; }
        public TimeSpan Total { get; private set; }

        /// <param name="awake">Čas, počas ktorého počítač naozaj bežal (bez spánku).</param>
        public void Arm(DateTime nowUtc, TimeSpan awake, DateTime deadlineUtc)
        {
            DeadlineUtc = deadlineUtc;
            Total = deadlineUtc - nowUtc;
            lastUtc = nowUtc;
            lastAwake = awake;
            warned = false;
            Armed = true;
        }

        public void Cancel() { Armed = false; }

        public void Add(DateTime nowUtc, TimeSpan extra)
        {
            if (!Armed) return;
            DeadlineUtc += extra;
            Total += extra;
            if (Remaining(nowUtc) > WarnAt) warned = false;
        }

        public TimeSpan Remaining(DateTime nowUtc)
        {
            TimeSpan r = DeadlineUtc - nowUtc;
            return r < TimeSpan.Zero ? TimeSpan.Zero : r;
        }

        public TickResult Tick(DateTime nowUtc, TimeSpan awake)
        {
            if (!Armed) return TickResult.None;

            // Hodiny ušli viac, než počítač bežal = medzitým spal. Samotné zaseknutie
            // (napr. pri renderi) sem nespadne, vtedy rastie aj čas bdenia.
            bool slept = (nowUtc - lastUtc) - (awake - lastAwake) > SleepTolerance;
            lastUtc = nowUtc;
            lastAwake = awake;

            if (slept)
            {
                if (nowUtc >= DeadlineUtc) { Armed = false; return TickResult.Missed; }
                if (Remaining(nowUtc) < WarnAt)
                {
                    // Práve sa zobudil: vždy nechaj celú minútu na zrušenie.
                    DeadlineUtc = nowUtc + WarnAt;
                    warned = false;
                }
            }

            if (nowUtc >= DeadlineUtc) { Armed = false; return TickResult.Fire; }
            if (!warned && Remaining(nowUtc) <= WarnAt) { warned = true; return TickResult.Warn; }
            return TickResult.None;
        }
    }

    public static class Clock
    {
        /// <summary>Berie 23:30, 23.30, 2330, 730 aj 7.</summary>
        public static bool TryParse(string text, out TimeSpan time)
        {
            time = TimeSpan.Zero;
            if (text == null) return false;
            string s = text.Trim();
            int h, m = 0;
            Match split = Regex.Match(s, @"^([0-9]{1,2})[:., ]([0-9]{2})$");
            if (split.Success)
            {
                h = int.Parse(split.Groups[1].Value);
                m = int.Parse(split.Groups[2].Value);
            }
            else if (Regex.IsMatch(s, @"^[0-9]{1,2}$")) h = int.Parse(s);
            else if (Regex.IsMatch(s, @"^[0-9]{3,4}$"))
            {
                h = int.Parse(s.Substring(0, s.Length - 2));
                m = int.Parse(s.Substring(s.Length - 2));
            }
            else return false;

            if (h > 23 || m > 59) return false;
            time = new TimeSpan(h, m, 0);
            return true;
        }

        /// <summary>Najbližší výskyt daného času: dnes, alebo ak už bol, zajtra.</summary>
        public static DateTime Next(DateTime nowLocal, TimeSpan time)
        {
            DateTime t = nowLocal.Date + time;
            return t > nowLocal ? t : t.AddDays(1);
        }
    }

    /// <summary>31 bodiek dráhy: po piatich minútach do hodiny, potom stále hrubšie až do 10 h.</summary>
    public static class Scale
    {
        public static readonly int[] Stops =
        {
            1, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60,
            70, 80, 90, 100, 110, 120, 135, 150, 165, 180,
            210, 240, 270, 300, 360, 420, 480, 600
        };

        public static int Min { get { return Stops[0]; } }
        public static int Max { get { return Stops[Stops.Length - 1]; } }

        public static double ToPosition(double minutes)
        {
            if (minutes <= Min) return 0;
            for (int i = 1; i < Stops.Length; i++)
                if (minutes <= Stops[i])
                    return (i - 1 + (minutes - Stops[i - 1]) / (Stops[i] - Stops[i - 1])) / (Stops.Length - 1);
            return 1;
        }

        public static int FromPosition(double pos)
        {
            int i = (int)Math.Round(Math.Max(0, Math.Min(1, pos)) * (Stops.Length - 1));
            return Stops[i];
        }
    }
}
