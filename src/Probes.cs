// Looks at the real PC. Nothing here changes any setting, and nothing outside the
// local network is contacted except the server the owner chose, if any.
using System;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;

namespace NetCheck
{
    public static class Probes
    {
        const int TimeoutMs = 3000;

        const int DefaultPort = 443;

        static readonly string[] VirtualAdapterWords =
        {
            "virtual", "hyper-v", "vmware", "virtualbox", "tap-", "wintun", "wireguard",
            "vpn", "fortinet", "bluetooth", "loopback", "pseudo", "npcap", "kernel debug"
        };

        // "server" is a name or number, with an optional port: files.local:445
        public static Facts Run(string server)
        {
            Facts f = new Facts();
            f.Server = server;
            NetworkInterface active = FindAdapter(f);

            if (!f.Connected)
            {
                if (!f.HasWired && !f.HasWifi) f.HasDisabledAdapter = AnyAdapterDisabled();
                return f;
            }

            IPAddress router = ReadAddresses(active, f);

            // Run the slow checks side by side so a broken network takes about
            // as long as one timeout, not three.
            RunTogether(
                delegate { f.RouterAnswers = router != null && RouterAnswers(router); },
                delegate { f.NamesWork = server != "" && NameFound(HostOf(server)); },
                delegate { f.ServerAnswers = server != "" && ServerAnswers(HostOf(server), PortOf(server)); });
            return f;
        }

        static NetworkInterface FindAdapter(Facts f)
        {
            NetworkInterface best = null;
            foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                bool wifi = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
                bool wired = nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet
                          || nic.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet
                          || nic.NetworkInterfaceType == NetworkInterfaceType.FastEthernetT;
                if (!(wifi || wired) || IsVirtual(nic)) continue;

                if (wifi) f.HasWifi = true; else f.HasWired = true;
                if (nic.OperationalStatus != OperationalStatus.Up) continue;

                f.Connected = true;
                // Prefer the adapter that knows the way out of the building.
                if (best == null || (RouterOf(best) == null && RouterOf(nic) != null)) best = nic;
            }
            if (best != null) f.AdapterName = best.Name + " (" + best.Description + ")";
            return best;
        }

        static bool IsVirtual(NetworkInterface nic)
        {
            string text = (nic.Name + " " + nic.Description).ToLowerInvariant();
            foreach (string word in VirtualAdapterWords)
                if (text.Contains(word)) return true;
            return false;
        }

        static IPAddress RouterOf(NetworkInterface nic)
        {
            foreach (GatewayIPAddressInformation g in nic.GetIPProperties().GatewayAddresses)
                if (g.Address.AddressFamily == AddressFamily.InterNetwork
                    && !g.Address.Equals(IPAddress.Any)) return g.Address;
            return null;
        }

        static IPAddress ReadAddresses(NetworkInterface nic, Facts f)
        {
            foreach (UnicastIPAddressInformation a in nic.GetIPProperties().UnicastAddresses)
            {
                if (a.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                string text = a.Address.ToString();
                bool real = !text.StartsWith("169.254.");
                if (real || f.Address == "") f.Address = text;
                if (real) { f.HasAddress = true; break; }
            }
            IPAddress router = RouterOf(nic);
            if (router != null) f.Router = router.ToString();
            return router;
        }

        // Windows leaves disabled adapters out of the normal list, so ask WMI.
        static bool AnyAdapterDisabled()
        {
            const int DisabledByUser = 22;
            try
            {
                using (ManagementObjectSearcher search = new ManagementObjectSearcher(
                    "SELECT Name FROM Win32_NetworkAdapter WHERE PhysicalAdapter = TRUE"
                    + " AND ConfigManagerErrorCode = " + DisabledByUser))
                using (ManagementObjectCollection found = search.Get())
                    return found.Count > 0;
            }
            catch (Exception) { return false; }
        }

        [DllImport("iphlpapi.dll", ExactSpelling = true)]
        static extern int SendARP(uint destination, uint source, byte[] mac, ref int macLength);

        static bool RouterAnswers(IPAddress router)
        {
            try
            {
                using (Ping ping = new Ping())
                    if (ping.Send(router, TimeoutMs).Status == IPStatus.Success) return true;
            }
            catch (Exception) { }

            // Many firewalls ignore pings, but every device on the local network
            // has to answer ARP.
            try
            {
                byte[] mac = new byte[6];
                int length = mac.Length;
                return SendARP(BitConverter.ToUInt32(router.GetAddressBytes(), 0), 0, mac, ref length) == 0;
            }
            catch (Exception) { return false; }
        }

        public static string HostOf(string server)
        {
            int colon = server.LastIndexOf(':');
            return (colon < 0 ? server : server.Substring(0, colon)).Trim();
        }

        public static int PortOf(string server)
        {
            int port, colon = server.LastIndexOf(':');
            bool ok = int.TryParse(server.Substring(colon + 1), out port) && port > 0 && port < 65536;
            return colon >= 0 && ok ? port : DefaultPort;
        }

        static bool ServerAnswers(string host, int port)
        {
            try
            {
                using (TcpClient client = new TcpClient())
                {
                    IAsyncResult attempt = client.BeginConnect(host, port, null, null);
                    if (!attempt.AsyncWaitHandle.WaitOne(TimeoutMs)) return false;
                    client.EndConnect(attempt);
                    return true;
                }
            }
            catch (Exception) { return false; }
        }

        static bool NameFound(string host)
        {
            // A plain number needs no lookup.
            IPAddress number;
            if (IPAddress.TryParse(host, out number)) return true;
            try { return Dns.GetHostAddresses(host).Length > 0; }
            catch (Exception) { return false; }
        }

        delegate void Check();

        static void RunTogether(params Check[] checks)
        {
            Thread[] threads = new Thread[checks.Length];
            for (int i = 0; i < checks.Length; i++)
            {
                Check check = checks[i];
                threads[i] = new Thread(delegate() { check(); }, 256 * 1024);
                threads[i].IsBackground = true;
                threads[i].Start();
            }
            // DNS has no timeout setting of its own, so stop waiting eventually.
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(TimeoutMs * 4);
            foreach (Thread t in threads)
            {
                int left = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
                t.Join(Math.Max(left, 0));
            }
        }
    }
}
