// The text behind "Copy details for help desk". Always in English, so the help
// desk gets the same format whatever language the window is in.
using System;
using System.Text;

namespace NetCheck
{
    public static class Report
    {
        public static string Build(Facts f, DateTime when)
        {
            StringBuilder s = new StringBuilder();
            s.AppendLine("Network check, " + when.ToString("yyyy-MM-dd HH:mm"));
            s.AppendLine("Computer: " + Environment.MachineName);
            s.AppendLine("Result: " + Diagnosis.Find(f));
            s.AppendLine("Adapter: " + (f.AdapterName == "" ? "none connected" : f.AdapterName));
            if (f.Connected)
            {
                s.AppendLine("Address: " + (f.Address == "" ? "none" : f.Address));
                s.AppendLine("Router: " + (f.Router == "" ? "none"
                    : f.Router + (f.RouterAnswers ? " (answers)" : " (no answer)")));
                if (f.Server == "") s.AppendLine("Server: not set up");
                else
                {
                    s.AppendLine("Server: " + f.Server + (f.ServerAnswers ? " (answers)" : " (no answer)"));
                    s.AppendLine("Server name (DNS): " + (f.NamesWork ? "works" : "failed"));
                }
            }
            return s.ToString();
        }
    }
}
