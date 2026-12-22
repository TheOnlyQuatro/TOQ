// A plain console program, so it needs no test framework. Exit code 1 on failure.
using System;
using System.IO;
using NetCheck;

static class Tests
{
    static int failed, passed;

    static void Check(string name, object expected, object actual)
    {
        if (Equals(expected, actual)) { passed++; return; }
        failed++;
        Console.WriteLine("FAILED " + name + ": expected " + expected + ", got " + actual);
    }

    static string Show(Facts f)
    {
        Lights l = Diagnosis.LightsFor(f);
        return l.Connection + " " + l.Address + " " + l.Router + " " + l.Internet;
    }

    static int Main(string[] args)
    {
        Texts texts = new Texts();
        foreach (Problem p in Enum.GetValues(typeof(Problem)))
        {
            Check("demo " + p, p, Diagnosis.Find(Demo.For(p.ToString())));
            Check("title " + p, true, texts.Title(p).Length > 0);
            Check("steps " + p, true, texts.Steps(p).Length > 0);
        }
        Check("demo unknown", null, Demo.For("nonsense"));
        Check("demo number", null, Demo.For("99"));

        Check("lights ok", "Green Green Green Green", Show(Demo.For("None")));
        Check("lights cable", "Red Grey Grey Grey", Show(Demo.For("CableUnplugged")));
        Check("lights address", "Green Red Grey Grey", Show(Demo.For("NoAddress")));
        Check("lights router", "Green Green Red Grey", Show(Demo.For("RouterUnreachable")));
        Check("lights internet", "Green Green Green Red", Show(Demo.For("NoInternet")));
        Check("lights login", "Green Green Green Red", Show(Demo.For("LoginPage")));

        // A firewall that ignores us must not be blamed when the web works.
        Facts quiet = Demo.For("None");
        quiet.RouterAnswers = false;
        Check("silent router", Problem.None, Diagnosis.Find(quiet));
        Check("silent router lights", "Green Green Green Green", Show(quiet));

        // Office proxy: direct connections and DNS fail, the web still works.
        Facts proxy = Demo.For("NoInternet");
        proxy.Web = WebResult.Ok;
        Check("proxy", Problem.None, Diagnosis.Find(proxy));

        // Silent router and DNS down: the internet answering proves the router is fine.
        Facts dns = Demo.For("NamesNotWorking");
        dns.RouterAnswers = false;
        Check("dns, silent router", Problem.NamesNotWorking, Diagnosis.Find(dns));
        Check("dns, silent router lights", "Green Green Green Red", Show(dns));

        // A laptop with both: Wi-Fi off and no cable. A disabled spare changes nothing.
        Facts laptop = new Facts();
        laptop.HasWired = laptop.HasWifi = laptop.HasDisabledAdapter = true;
        Check("laptop", Problem.CableUnplugged, Diagnosis.Find(laptop));

        texts.Load(new StringReader(
            "# comment = ignored\n\nWindow.HelpDesk = Call 1234 = Bob\n"
            + "cableunplugged.steps = One|Two\nNoSuch.Key = x\nWindow.Title =\nnot a setting\n"));
        Check("override", "Call 1234 = Bob", texts.Get("Window.HelpDesk"));
        Check("override steps", 2, texts.Steps(Problem.CableUnplugged).Length);
        Check("empty value keeps default", "Network check", texts.Get("Window.Title"));
        Check("missing file", "Network check", Texts.FromFile("no-such-file.txt").Get("Window.Title"));

        // The example file must list every message, so translators miss nothing.
        if (args.Length == 1)
        {
            string example = "\n" + File.ReadAllText(args[0]).Replace("\r", "");
            foreach (string key in texts.Keys)
                Check("example has " + key, true, example.Contains("\n" + key + " = "));
        }

        string report = Report.Build(Demo.For("NoInternet"), new DateTime(2026, 1, 2, 3, 4, 0));
        Check("report result", true, report.Contains("Result: NoInternet"));
        Check("report router", true, report.Contains("Router: 192.168.1.1 (answers)"));
        Check("report date", true, report.Contains("2026-01-02 03:04"));

        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
