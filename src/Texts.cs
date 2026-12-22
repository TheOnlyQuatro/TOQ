// Every sentence the user sees, in Lithuanian. Keep this file UTF-8 with a BOM:
// without it the compiler in Windows garbles the Lithuanian letters. A messages.txt file next to the program can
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
            Set("Window.Title", "Tinklo patikra");
            Set("Window.Checking", "Tikrinamas ryšys...");
            Set("Window.CheckAgain", "Tikrinti dar kartą");
            Set("Window.Copy", "Kopijuoti informaciją IT pagalbai");
            Set("Window.Copied", "Nukopijuota");
            Set("Window.HelpDesk", "Vis tiek neveikia? Kreipkitės į IT pagalbą.");

            Set("Row.Connection", "Laidas arba „Wi-Fi“");
            Set("Row.Address", "Adresas tinkle");
            Set("Row.Router", "Tinklo maršrutizatorius");
            Set("Row.Server", "Vidinis serveris");

            // A setting, not a sentence: the internal server to check, if any.
            Set("Check.Server", "");

            Problem(NetCheck.Problem.None, "Jūsų ryšys veikia",
                "Jei neveikia tik viena programa ar svetainė, greičiausiai problema yra joje.|"
                + "Pabandykite ją uždaryti ir atidaryti iš naujo.");
            Problem(NetCheck.Problem.NoAdapter, "Kompiuteris neranda savo tinklo įrangos",
                "Paleiskite kompiuterį iš naujo.|"
                + "Jei naudojate USB tinklo adapterį, ištraukite jį ir vėl įkiškite.|"
                + "Jei šis pranešimas pasirodo vėl, kreipkitės į IT pagalbą.");
            Problem(NetCheck.Problem.AdapterDisabled, "Tinklo ryšys išjungtas „Windows“ sistemoje",
                "Kreipkitės į IT pagalbą ir pasakykite: „išjungtas tinklo adapteris“.");
            Problem(NetCheck.Problem.CableUnplugged, "Panašu, kad atjungtas tinklo laidas",
                "Kompiuterio gale raskite tinklo laidą. Jo kištukas panašus į platų telefono kištuką.|"
                + "Stumkite jį, kol spragtelės.|"
                + "Patikrinkite ir kitą laido galą: prie sienos arba stalinio telefono.|"
                + "Jei paprastai naudojate „Wi-Fi“, patikrinkite, ar jis įjungtas.");
            Problem(NetCheck.Problem.WifiDisconnected, "Neprisijungta prie „Wi-Fi“",
                "Spustelėkite tinklo piktogramą šalia laikrodžio.|"
                + "Patikrinkite, ar „Wi-Fi“ įjungtas, o lėktuvo režimas išjungtas.|"
                + "Pasirinkite įprastą tinklą ir prisijunkite.");
            Problem(NetCheck.Problem.NoAddress, "Kompiuteris prijungtas, bet tinklas jo neįleidžia",
                "Ištraukite tinklo laidą, palaukite 10 sekundžių ir vėl įkiškite. Jei naudojate „Wi-Fi“, atsijunkite ir vėl prisijunkite.|"
                + "Jei nepadeda, paleiskite kompiuterį iš naujo.");
            Problem(NetCheck.Problem.RouterUnreachable, "Kompiuteris nepasiekia tinklo maršrutizatoriaus",
                "Ištraukite tinklo laidą, palaukite 10 sekundžių ir vėl įkiškite. Jei naudojate „Wi-Fi“, atsijunkite ir vėl prisijunkite.|"
                + "Paklauskite šalia esančių kolegų, ar jiems veikia tinklas.|"
                + "Jei neveikia ir jiems, praneškite IT pagalbai.");
            Problem(NetCheck.Problem.NamesNotWorking, "Tinkle nepavyksta rasti serverio",
                "Jei naudojate VPN, patikrinkite, ar jis prijungtas.|"
                + "Paleiskite kompiuterį iš naujo.|"
                + "Jei vis tiek neveikia, pasakykite IT pagalbai: „neveikia DNS“.");
            Problem(NetCheck.Problem.ServerUnreachable, "Tinklas veikia, bet serveris neatsako",
                "Jei naudojate VPN, patikrinkite, ar jis prijungtas.|"
                + "Paklauskite šalia esančių kolegų, ar jiems irgi neveikia, tada praneškite IT pagalbai.");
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
