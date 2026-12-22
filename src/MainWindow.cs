using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("NetCheck")]
[assembly: AssemblyVersion("0.1.0.0")]

namespace NetCheck
{
    public static class Palette
    {
        public static readonly Color Green = Color.FromArgb(16, 124, 16);
        public static readonly Color Red = Color.FromArgb(196, 43, 28);
        public static readonly Color Grey = Color.FromArgb(160, 160, 160);
    }

    // A tick, cross or dash. Drawn by hand because not every font has these
    // symbols, and shaped differently for people who can't tell red from green.
    public class Mark : Control
    {
        Light light = Light.Grey;

        public Mark()
        {
            Size = new Size(18, 18);
            DoubleBuffered = true;
            TabStop = false;
        }

        public Light Light
        {
            set { light = value; AccessibleName = value.ToString(); Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(Width / 18f, Height / 18f);
            Color color = light == Light.Green ? Palette.Green : light == Light.Red ? Palette.Red : Palette.Grey;
            using (Pen pen = new Pen(color, 2.5f))
            {
                if (light == Light.Green)
                    g.DrawLines(pen, new Point[] { new Point(3, 9), new Point(7, 13), new Point(15, 4) });
                else if (light == Light.Red)
                {
                    g.DrawLine(pen, 4, 4, 14, 14);
                    g.DrawLine(pen, 14, 4, 4, 14);
                }
                else g.DrawLine(pen, 4, 9, 14, 9);
            }
        }
    }

    public class MainWindow : Form
    {
        static readonly string[] Rows = { "Connection", "Address", "Router", "Server" };

        readonly Texts texts;
        readonly Facts demo;
        readonly Label title = new Label();
        readonly Label steps = new Label();
        readonly Mark[] marks = new Mark[Rows.Length];
        readonly Button again = new Button();
        readonly Button copy = new Button();
        readonly BackgroundWorker worker = new BackgroundWorker();
        Facts facts;

        public MainWindow(Texts texts, Facts demo)
        {
            this.texts = texts;
            this.demo = demo;

            Text = texts.Get("Window.Title");
            Font = new Font("Segoe UI", 11f);
            BackColor = Color.White;
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel page = new TableLayoutPanel();
            page.AutoSize = true;
            page.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            page.ColumnCount = 1;
            page.Padding = new Padding(24, 20, 24, 20);
            Controls.Add(page);

            title.Font = new Font("Segoe UI", 17f, FontStyle.Bold);
            AddText(page, title, 14);
            AddText(page, steps, 18);
            page.Controls.Add(BuildRows());
            page.Controls.Add(BuildButtons());

            Label help = new Label();
            help.Text = texts.Get("Window.HelpDesk");
            help.ForeColor = Color.FromArgb(80, 80, 80);
            AddText(page, help, 0);

            worker.DoWork += delegate(object s, DoWorkEventArgs e) { e.Result = this.demo ?? Probes.Run(texts.Get("Check.Server")); };
            worker.RunWorkerCompleted += Finished;
            Shown += delegate { StartCheck(); };
        }

        static void AddText(TableLayoutPanel page, Label label, int gapBelow)
        {
            label.AutoSize = true;
            label.MinimumSize = new Size(500, 0);
            label.MaximumSize = new Size(500, 0);
            label.Margin = new Padding(0, 0, 0, gapBelow);
            page.Controls.Add(label);
        }

        Control BuildRows()
        {
            TableLayoutPanel table = new TableLayoutPanel();
            table.AutoSize = true;
            table.ColumnCount = 2;
            table.Margin = new Padding(0, 0, 0, 16);
            for (int i = 0; i < Rows.Length; i++)
            {
                marks[i] = new Mark();
                marks[i].Margin = new Padding(0, 3, 6, 2);
                Label name = new Label();
                name.AutoSize = true;
                name.Text = texts.Get("Row." + Rows[i]);
                name.Margin = new Padding(0, 2, 0, 2);
                table.Controls.Add(marks[i], 0, i);
                table.Controls.Add(name, 1, i);
            }
            return table;
        }

        Control BuildButtons()
        {
            FlowLayoutPanel panel = new FlowLayoutPanel();
            panel.AutoSize = true;
            panel.WrapContents = false;
            panel.Margin = new Padding(0, 0, 0, 16);
            SetUpButton(panel, again, texts.Get("Window.CheckAgain"), delegate { StartCheck(); });
            SetUpButton(panel, copy, texts.Get("Window.Copy"), delegate { CopyReport(); });
            AcceptButton = again;
            return panel;
        }

        static void SetUpButton(Control parent, Button button, string text, EventHandler onClick)
        {
            button.Text = text;
            button.AutoSize = true;
            button.Padding = new Padding(10, 4, 10, 4);
            button.Margin = new Padding(0, 0, 10, 0);
            button.Click += onClick;
            parent.Controls.Add(button);
        }

        void StartCheck()
        {
            if (worker.IsBusy) return;
            again.Enabled = copy.Enabled = false;
            copy.Text = texts.Get("Window.Copy");
            title.ForeColor = Color.Black;
            title.Text = texts.Get("Window.Checking");
            steps.Text = "";
            ShowLights(new Lights());
            worker.RunWorkerAsync();
        }

        void Finished(object sender, RunWorkerCompletedEventArgs e)
        {
            again.Enabled = true;
            if (e.Error != null)
            {
                title.Text = e.Error.Message;
                return;
            }
            facts = (Facts)e.Result;
            Problem problem = Diagnosis.Find(facts);
            title.ForeColor = problem == Problem.None ? Palette.Green : Palette.Red;
            title.Text = texts.Title(problem);
            steps.Text = StepsText(problem);
            ShowLights(Diagnosis.LightsFor(facts));
            copy.Enabled = true;
            again.Focus();
        }

        string StepsText(Problem problem)
        {
            string[] lines = texts.Steps(problem);
            StringBuilder s = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) s.Append('\n');
                if (lines.Length > 1 && problem != Problem.None) s.Append(i + 1).Append(". ");
                s.Append(lines[i].Trim());
            }
            return s.ToString();
        }

        void ShowLights(Lights l)
        {
            Light[] values = { l.Connection, l.Address, l.Router, l.Server };
            for (int i = 0; i < values.Length; i++) marks[i].Light = values[i];
        }

        void CopyReport()
        {
            try
            {
                Clipboard.SetText(Report.Build(facts, DateTime.Now));
                copy.Text = texts.Get("Window.Copied");
            }
            catch (ExternalException) { } // another program is holding the clipboard
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string folder = Path.GetDirectoryName(Application.ExecutablePath);
            Texts texts = Texts.FromFile(Path.Combine(folder, "messages.txt"));

            Facts demo = null;
            if (args.Length == 2 && args[0] == "--demo")
            {
                demo = Demo.For(args[1]);
                if (demo == null)
                {
                    MessageBox.Show("Choose one of: " + string.Join(", ", Enum.GetNames(typeof(Problem))));
                    return;
                }
            }
            Application.Run(new MainWindow(texts, demo));
        }
    }
}
