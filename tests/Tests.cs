using System;
using Zhasni;

static class Tests
{
    static int failed, passed;
    static readonly DateTime T0 = new DateTime(2026, 1, 1, 22, 0, 0, DateTimeKind.Utc);

    static void Is(string name, object expected, object actual)
    {
        if (Equals(expected, actual)) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL " + name + ": expected " + expected + ", got " + actual);
    }

    static TimeSpan S(double s) { return TimeSpan.FromSeconds(s); }

    static Countdown Armed(double seconds)
    {
        Countdown c = new Countdown();
        c.Arm(T0, S(0), T0 + S(seconds));
        return c;
    }

    // Tick, kde počítač celý čas bežal.
    static TickResult Run(Countdown c, double s) { return c.Tick(T0 + S(s), S(s)); }

    static void Parse(string text, int h, int m)
    {
        TimeSpan t;
        Is("parse ok " + text, true, Clock.TryParse(text, out t));
        Is("parse " + text, new TimeSpan(h, m, 0), t);
    }

    static int Main()
    {
        Countdown c = Armed(300);
        Is("quiet", TickResult.None, Run(c, 100));
        Is("warn", TickResult.Warn, Run(c, 240));
        Is("warn once", TickResult.None, Run(c, 241));
        Is("fire", TickResult.Fire, Run(c, 300));
        Is("fire once", TickResult.None, Run(c, 301));
        Is("disarmed", false, c.Armed);

        c = Armed(300);
        c.Cancel();
        Is("cancelled never fires", TickResult.None, Run(c, 400));

        c = Armed(300);
        Run(c, 250);
        c.Add(T0 + S(250), S(600));
        Is("extended does not fire", TickResult.None, Run(c, 300));
        Is("extended warns again", TickResult.Warn, Run(c, 840));
        Is("extended fires", TickResult.Fire, Run(c, 900));

        c = Armed(300);
        Is("stall during render still fires", TickResult.Fire, Run(c, 330));

        c = Armed(300);
        Run(c, 10);
        Is("slept through deadline", TickResult.Missed, c.Tick(T0 + S(5000), S(12)));
        Is("missed disarms", false, c.Armed);

        c = Armed(300);
        Run(c, 10);
        Is("woke 5 s before deadline", TickResult.Warn, c.Tick(T0 + S(295), S(12)));
        Is("gets a full minute", S(60), c.Remaining(T0 + S(295)));

        c = Armed(300);
        Run(c, 10);
        Is("woke well before deadline", TickResult.None, c.Tick(T0 + S(120), S(12)));
        Is("deadline unchanged", T0 + S(300), c.DeadlineUtc);

        Parse("23:30", 23, 30); Parse("23.30", 23, 30); Parse("2330", 23, 30);
        Parse("730", 7, 30); Parse("7", 7, 0); Parse(" 0:05 ", 0, 5);
        TimeSpan x;
        foreach (string bad in new[] { "", "24:00", "12:60", "ahoj", "1:2", "-1", "12345", null })
            Is("reject " + bad, false, Clock.TryParse(bad, out x));

        DateTime now = new DateTime(2026, 1, 1, 22, 0, 0);
        Is("later today", new DateTime(2026, 1, 1, 23, 0, 0), Clock.Next(now, new TimeSpan(23, 0, 0)));
        Is("3 am is tomorrow", new DateTime(2026, 1, 2, 3, 0, 0), Clock.Next(now, new TimeSpan(3, 0, 0)));
        Is("right now is tomorrow", new DateTime(2026, 1, 2, 22, 0, 0), Clock.Next(now, new TimeSpan(22, 0, 0)));

        Is("31 dots", 31, Scale.Stops.Length);
        foreach (int m in Scale.Stops) Is("scale " + m, m, Scale.FromPosition(Scale.ToPosition(m)));

        // Len čítanie stavu a získanie práva. Nič sa neuspí ani nevypne.
        // Dostupnosť závisí od počítača, preto sa len vypíše.
        Console.WriteLine("sleep: " + Power.IsAvailable(PowerAction.Sleep)
            + ", hibernate: " + Power.IsAvailable(PowerAction.Hibernate));
        try { Power.EnableShutdownPrivilege(); passed++; }
        catch (Exception e) { failed++; Console.WriteLine("FAIL privilege: " + e.Message); }
        Is("awake clock runs", true, Power.AwakeTime() > TimeSpan.Zero);

        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
