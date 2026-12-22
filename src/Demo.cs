// Made-up facts for each problem, so every screen can be shown without breaking
// a real network: NetCheck.exe --demo CableUnplugged
using System;

namespace NetCheck
{
    public static class Demo
    {
        public static Facts For(string name)
        {
            Problem problem;
            if (!Enum.TryParse(name, true, out problem) || !Enum.IsDefined(typeof(Problem), problem)) return null;

            Facts f = new Facts();
            switch (problem)
            {
                case Problem.NoAdapter: return f;
                case Problem.AdapterDisabled: f.HasDisabledAdapter = true; return f;
                case Problem.CableUnplugged: f.HasWired = true; return f;
                case Problem.WifiDisconnected: f.HasWifi = true; return f;
            }

            f.HasWired = f.Connected = true;
            f.AdapterName = "Ethernet (demo)";
            f.Address = "169.254.10.20";
            if (problem == Problem.NoAddress) return f;

            f.HasAddress = true;
            f.Address = "192.168.1.50";
            f.Router = "192.168.1.1";
            if (problem == Problem.RouterUnreachable) return f;

            f.RouterAnswers = true;
            if (problem == Problem.NoInternet) return f;
            if (problem == Problem.LoginPage) { f.Web = WebResult.DifferentPage; return f; }

            f.InternetAnswers = true;
            if (problem == Problem.NamesNotWorking) return f;

            f.NamesWork = true;
            if (problem == Problem.WebBlocked) return f;

            f.Web = WebResult.Ok;
            return f;
        }
    }
}
