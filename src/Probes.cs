// Looks at the real PC. Nothing here changes any setting.
using System;
using System.IO;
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

        // The same page Windows itself uses to decide whether it is online.
        const string TestPage = "http://www.msftconnecttest.com/connecttest.txt";
        const string TestPageText = "Microsoft Connect Test";
        const string TestName = "www.msftconnecttest.com";

        // Public DNS servers, reached by number so this works when names don't.
        static readonly string[] InternetServers = { "1.1.1.1", "8.8.8.8" };

        static readonly string[] VirtualAdapterWords =
        {
            "virtual", "hyper-v", "vmware", "virtualbox", "tap-", "wintun", "wireguard",
            "vpn", "fortinet", "bluetooth", "loopback", "pseudo", "npcap", "kernel debug"
        };

        public static Facts Run()
        {
            Facts f = new Facts();
            NetworkInterface active = FindAdapter(f);

            if (!f.Connected)
            {
                if (!f.HasWired && !f.HasWifi) f.HasDisabledAdapter = AnyAdapterDisabled();
                return f;
            }

            IPAddress router = ReadAddresses(active, f);

            // Run the slow checks side by side so a broken network takes about
            // as long as one timeout, not four.
            RunTogether(
                delegate { f.RouterAnswers = router != null && RouterAnswers(router); },
                delegate { f.InternetAnswers = AnyServerAnswers(); },
                delegate { f.NamesWork = NamesWork(); },
                delegate { f.Web = CheckWeb(); });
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

        static bool AnyServerAnswers()
        {
            foreach (string server in InternetServers)
            {
                try
                {
                    using (TcpClient client = new TcpClient())
                    {
                        IAsyncResult attempt = client.BeginConnect(server, 443, null, null);
                        if (!attempt.AsyncWaitHandle.WaitOne(TimeoutMs)) continue;
                        client.EndConnect(attempt);
                        return true;
                    }
                }
                catch (Exception) { }
            }
            return false;
        }

        static bool NamesWork()
        {
            try { return Dns.GetHostAddresses(TestName).Length > 0; }
            catch (Exception) { return false; }
        }

        static WebResult CheckWeb()
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(TestPage);
                request.Timeout = TimeoutMs * 2;
                request.ReadWriteTimeout = TimeoutMs;
                request.AllowAutoRedirect = false;
                request.CachePolicy = new System.Net.Cache.RequestCachePolicy(
                    System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                using (WebResponse response = request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                {
                    char[] start = new char[256];
                    int count = reader.ReadBlock(start, 0, start.Length);
                    return new string(start, 0, count).Contains(TestPageText)
                        ? WebResult.Ok : WebResult.DifferentPage;
                }
            }
            catch (Exception) { return WebResult.Failed; }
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
