// Decides what is wrong from a set of facts about the PC. No network access in
// this file, so every rule can be tested without unplugging anything.
namespace NetCheck
{
    public enum Problem
    {
        None,
        NoAdapter,
        AdapterDisabled,
        CableUnplugged,
        WifiDisconnected,
        NoAddress,
        RouterUnreachable,
        NamesNotWorking,
        ServerUnreachable
    }

    public enum Light { Green, Red, Grey }

    // What the probes found.
    public class Facts
    {
        public bool HasWired;
        public bool HasWifi;
        public bool HasDisabledAdapter;
        public bool Connected;      // a cable or Wi-Fi link is up
        public bool HasAddress;     // a real address, not a 169.254.x.x fallback
        public bool RouterAnswers;
        public bool ServerAnswers;
        public bool NamesWork;      // the server's name was found

        // Empty on a network without a router, which can be normal.
        public string Router = "";
        // The internal server to check. Empty when none is set up.
        public string Server = "";

        // For the help desk only.
        public string AdapterName = "";
        public string Address = "";
    }

    public class Lights
    {
        public Light Connection = Light.Grey;
        public Light Address = Light.Grey;
        public Light Router = Light.Grey;
        public Light Server = Light.Grey;
    }

    public static class Diagnosis
    {
        public static Problem Find(Facts f)
        {
            if (!f.Connected)
            {
                if (f.HasWired) return Problem.CableUnplugged;
                if (f.HasWifi) return Problem.WifiDisconnected;
                if (f.HasDisabledAdapter) return Problem.AdapterDisabled;
                return Problem.NoAdapter;
            }

            // Reaching the server outranks the smaller checks. Firewalls often
            // ignore pings, and that is not a fault.
            if (f.ServerAnswers) return Problem.None;

            if (!f.HasAddress) return Problem.NoAddress;
            if (f.Router != "" && !f.RouterAnswers) return Problem.RouterUnreachable;
            if (f.Server == "") return Problem.None;
            return f.NamesWork ? Problem.ServerUnreachable : Problem.NamesNotWorking;
        }

        public static Lights LightsFor(Facts f)
        {
            Problem problem = Find(f);
            Lights l = new Lights();

            l.Connection = f.Connected ? Light.Green : Light.Red;
            if (!f.Connected) return l;

            l.Address = f.HasAddress || problem == Problem.None ? Light.Green : Light.Red;
            if (l.Address == Light.Red) return l;

            if (f.Router != "")
                l.Router = f.RouterAnswers || f.ServerAnswers ? Light.Green : Light.Red;
            if (l.Router == Light.Red || f.Server == "") return l;

            l.Server = f.ServerAnswers ? Light.Green : Light.Red;
            return l;
        }
    }
}
