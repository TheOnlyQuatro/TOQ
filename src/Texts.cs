// Every sentence the user sees. A messages.txt file next to the program can
// replace any of them, for company wording or another language.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NetCheck
{
    public class Texts
    {
        readonly Dictionary<string, string> values =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Texts()
        {
            Set("Window.Title", "Network check");
            Set("Window.Checking", "Checking your connection...");
            Set("Window.CheckAgain", "Check again");
            Set("Window.Copy", "Copy details for help desk");
            Set("Window.Copied", "Copied");
            Set("Window.HelpDesk", "Still stuck? Contact your help desk.");

            Set("Row.Connection", "Cable or Wi-Fi");
            Set("Row.Address", "Address on the network");
            Set("Row.Router", "Office router");
            Set("Row.Internet", "Internet");

            Problem(NetCheck.Problem.None, "Your connection is working",
                "If one website or program still fails, the problem is probably with that website or program.|"
                + "Try closing it and opening it again.");
            Problem(NetCheck.Problem.NoAdapter, "This computer can't find its network hardware",
                "Restart the computer.|If you use a USB network adapter, unplug it and plug it back in.|"
                + "If this message comes back, contact the help desk.");
            Problem(NetCheck.Problem.AdapterDisabled, "The network connection is switched off in Windows",
                "Contact the help desk and tell them \"the network adapter is disabled\".");
            Problem(NetCheck.Problem.CableUnplugged, "Your network cable looks unplugged",
                "Find the network cable at the back of the computer. It looks like a wide phone plug.|"
                + "Push it in until it clicks.|Check the other end too, at the wall or the desk phone.|"
                + "If you normally use Wi-Fi, check that it is turned on.");
            Problem(NetCheck.Problem.WifiDisconnected, "Wi-Fi is not connected",
                "Click the network icon next to the clock.|Make sure Wi-Fi is on and airplane mode is off.|"
                + "Choose your usual network and click Connect.");
            Problem(NetCheck.Problem.NoAddress, "You are plugged in, but the network isn't letting you on",
                "Unplug the network cable, wait 10 seconds and plug it back in. On Wi-Fi, disconnect and reconnect.|"
                + "If that doesn't help, restart the computer.");
            Problem(NetCheck.Problem.RouterUnreachable, "This computer can't reach the office router",
                "Unplug the network cable, wait 10 seconds and plug it back in. On Wi-Fi, disconnect and reconnect.|"
                + "Ask someone nearby if their internet works.|If theirs is down too, tell the help desk.");
            Problem(NetCheck.Problem.NoInternet, "The internet is down, but your computer looks fine",
                "You don't need to change anything on this computer.|"
                + "Ask someone nearby if theirs is down too, then tell the help desk.");
            Problem(NetCheck.Problem.NamesNotWorking, "Websites can't be found right now",
                "Restart the computer.|If it still happens, tell the help desk \"DNS is not working\".");
            Problem(NetCheck.Problem.LoginPage, "The network may want you to sign in",
                "Open your web browser and go to any website.|If a sign-in page appears, sign in there.|"
                + "Then click Check again.");
            Problem(NetCheck.Problem.WebBlocked, "Connected, but web pages aren't loading",
                "Restart the computer.|If it still happens, tell the help desk \"web traffic may be blocked\".");
        }

        void Problem(Problem p, string title, string steps)
        {
            Set(p + ".Title", title);
            Set(p + ".Steps", steps);
        }

        void Set(string key, string value) { values[key] = value; }

        public string Get(string key) { return values[key]; }
        public string Title(Problem p) { return values[p + ".Title"]; }
        public string[] Steps(Problem p) { return values[p + ".Steps"].Split('|'); }
        public IEnumerable<string> Keys { get { return values.Keys; } }

        // Lines look like "Key = text". Blank lines and # comments are skipped,
        // and so are unknown keys, so a typo can't stop the program from opening.
        public void Load(TextReader reader)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                int equals = line.IndexOf('=');
                if (line.StartsWith("#") || equals < 1) continue;
                string key = line.Substring(0, equals).Trim();
                string value = line.Substring(equals + 1).Trim();
                if (value != "" && values.ContainsKey(key)) values[key] = value;
            }
        }

        public static Texts FromFile(string path)
        {
            Texts texts = new Texts();
            try
            {
                if (File.Exists(path))
                    using (StreamReader reader = new StreamReader(path, Encoding.UTF8)) texts.Load(reader);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return texts;
        }
    }
}
