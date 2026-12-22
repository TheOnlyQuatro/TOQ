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
        NoInternet,
        NamesNotWorking,
        LoginPage,
        WebBlocked
    }

    public enum WebResult
    {
        Failed,
        Ok,
        // Something answered, but not the page we asked for: usually a guest
        // Wi-Fi login page or a firewall notice.
        DifferentPage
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
        public bool InternetAnswers;
        public bool NamesWork;
        public WebResult Web;

        // For the help desk only.
        public string AdapterName = "";
        public string Address = "";
        public string Router = "";
    }

    public class Lights
    {
        public Light Connection = Light.Grey;
        public Light Address = Light.Grey;
        public Light Router = Light.Grey;
        public Light Internet = Light.Grey;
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

            // A working web page outranks the smaller checks. Office firewalls
            // often ignore pings or only allow web traffic through a proxy, and
            // neither of those is a fault.
            if (f.Web == WebResult.Ok) return Problem.None;

            if (!f.HasAddress) return Problem.NoAddress;
            if (f.Web == WebResult.DifferentPage) return Problem.LoginPage;

            if (f.InternetAnswers)
                return f.NamesWork ? Problem.WebBlocked : Problem.NamesNotWorking;

            return f.RouterAnswers ? Problem.NoInternet : Problem.RouterUnreachable;
        }

        public static Lights LightsFor(Facts f)
        {
            Problem problem = Find(f);
            Lights l = new Lights();

            l.Connection = f.Connected ? Light.Green : Light.Red;
            if (!f.Connected) return l;

            l.Address = f.HasAddress || problem == Problem.None ? Light.Green : Light.Red;
            if (l.Address == Light.Red) return l;

            bool pastRouter = f.InternetAnswers || f.Web != WebResult.Failed;
            l.Router = f.RouterAnswers || pastRouter ? Light.Green : Light.Red;
            if (l.Router == Light.Red) return l;

            l.Internet = problem == Problem.None ? Light.Green : Light.Red;
            return l;
        }
    }
}
