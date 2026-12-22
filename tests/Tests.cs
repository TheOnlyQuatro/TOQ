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
        return l.Connection + " " + l.Address + " " + l.Router + " " + l.Server;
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
        Check("lights server", "Green Green Green Red", Show(Demo.For("ServerUnreachable")));
        Check("lights names", "Green Green Green Red", Show(Demo.For("NamesNotWorking")));

        // A firewall that ignores us must not be blamed when the server works.
        Facts quiet = Demo.For("None");
        quiet.RouterAnswers = false;
        Check("silent router", Problem.None, Diagnosis.Find(quiet));
        Check("silent router lights", "Green Green Green Green", Show(quiet));

        // No server set up: a working router is as far as we can see.
        Facts noServer = Demo.For("ServerUnreachable");
        noServer.Server = "";
        Check("no server set", Problem.None, Diagnosis.Find(noServer));
        Check("no server set lights", "Green Green Green Grey", Show(noServer));
        noServer.RouterAnswers = false;
        Check("no server set, router down", Problem.RouterUnreachable, Diagnosis.Find(noServer));

        // A closed network can work without a router.
        Facts flat = Demo.For("None");
        flat.Router = "";
        flat.RouterAnswers = false;
        Check("no router", Problem.None, Diagnosis.Find(flat));
        Check("no router lights", "Green Green Grey Green", Show(flat));
        flat.ServerAnswers = false;
        Check("no router, server down", Problem.ServerUnreachable, Diagnosis.Find(flat));
        flat.Server = "";
        Check("no router, no server set", Problem.None, Diagnosis.Find(flat));

        Check("no server by default", "", new Texts().Get("Check.Server"));
        Check("host", "files.local", Probes.HostOf("files.local:445"));
        Check("port", 445, Probes.PortOf("files.local:445"));
        Check("host alone", "10.0.0.5", Probes.HostOf("10.0.0.5"));
        Check("default port", 443, Probes.PortOf("10.0.0.5"));
        Check("bad port", 443, Probes.PortOf("files.local:abc"));

        // A laptop with both: Wi-Fi off and no cable. A disabled spare changes nothing.
        Facts laptop = new Facts();
        laptop.HasWired = laptop.HasWifi = laptop.HasDisabledAdapter = true;
        Check("laptop", Problem.CableUnplugged, Diagnosis.Find(laptop));

        texts.Load(new StringReader(
            "# comment = ignored\n\nWindow.HelpDesk = Call 1234 = Bob\n"
            + "cableunplugged.steps = One|Two\nNoSuch.Key = x\nWindow.Title =\nnot a setting\n"));
        Check("override", "Call 1234 = Bob", texts.Get("Window.HelpDesk"));
        Check("override steps", 2, texts.Steps(Problem.CableUnplugged).Length);
        Check("empty value keeps default", new Texts().Get("Window.Title"), texts.Get("Window.Title"));
        Check("missing file", new Texts().Get("Window.Title"), Texts.FromFile("no-such-file.txt").Get("Window.Title"));

        // Escaped on purpose: fails if the compiler misreads the letters in Texts.cs.
        Check("Lithuanian letters", "Tikrinti dar kart\u0105", new Texts().Get("Window.CheckAgain"));

        // The example file must list every message, so translators miss nothing,
        // and show the same wording as the app.
        if (args.Length == 1)
        {
            string example = "\n" + File.ReadAllText(args[0]).Replace("\r", "");
            foreach (string key in texts.Keys)
                Check("example has " + key, true, example.Contains("\n" + key + " = "));
            Texts builtIn = new Texts(), fromExample = Texts.FromFile(args[0]);
            foreach (string key in builtIn.Keys)
                Check("example matches " + key, builtIn.Get(key), fromExample.Get(key));
        }

        string report = Report.Build(Demo.For("ServerUnreachable"), new DateTime(2026, 1, 2, 3, 4, 0));
        Check("report result", true, report.Contains("Result: ServerUnreachable"));
        Check("report router", true, report.Contains("Router: 192.168.1.1 (answers)"));
        Check("report server", true, report.Contains("Server: server.demo (no answer)"));
        Check("report date", true, report.Contains("2026-01-02 03:04"));

        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
