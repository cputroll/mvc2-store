using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace MvC2Setup
{
    internal static class Program
    {
        private const string SetupDir = @"C:\Games\MvC2";
        private const string SetupExeName = "MvC2-Setup.exe";
        private const string InstallDir = @"C:\Games\MvC2\Arcade-Native";
        private const string ReleaseUrl = "https://github.com/gibletto/mvc2-naomi-dc/releases/download/1.1.4/mvc2-windows-1.1.4.zip";
        private const string EmbeddedRomResourceName = "mvsc2_rom.zip";
        private const string ShortcutName = "Marvel vs Capcom 2.lnk";
        private const string MultiplayerShortcutName = "Marvel vs Capcom 2 - Multiplayer.lnk";

        private const string HostHintMessage =
            "Your game code appears on screen. Press Ctrl+C in the game to copy it and send it to your friend.";
        private const string LobbyHintMessage =
            "In the game press F1, then Tab to NETPLAY, choose Play online. First time it asks you to sign in by scanning a QR code or opening a web address.";

        private static readonly Regex HostCodeRegex = new Regex(
            @"^\d{5,8}-[A-Za-z0-9]{5,8}-[A-Za-z0-9]{5,8}$",
            RegexOptions.Compiled);

        private static readonly Regex Ipv4PortRegex = new Regex(
            @"^(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3}):(\d{1,5})$",
            RegexOptions.Compiled);

        private static readonly Regex Ipv6PortRegex = new Regex(
            @"^\[[0-9A-Fa-f:]+\]:(\d{1,5})$",
            RegexOptions.Compiled);

        private static readonly KeyValuePair<string, string>[] ConfigSettings = new KeyValuePair<string, string>[]
        {
            // Display settings (PLAYING.md / mvc2.cfg)
            new KeyValuePair<string, string>("fullscreen", "desktop"),
            new KeyValuePair<string, string>("fullscreen_kind", "desktop"),
            new KeyValuePair<string, string>("scale", "aspect"),
            new KeyValuePair<string, string>("renderer", "gpu"),
            new KeyValuePair<string, string>("sprites", "sharp"),

            // Netplay readiness (PLAYING.md / mvc2.cfg)
            // Built-in "Play online" lobby + relay needs no net_host/net_join/net_relay key.
            new KeyValuePair<string, string>("net_mode", "rollback"),
            new KeyValuePair<string, string>("net_delay", "auto"),
            new KeyValuePair<string, string>("net_prediction", "8"),
            new KeyValuePair<string, string>("net_stun", "stun.l.google.com:19302"),
            new KeyValuePair<string, string>("net_open", "off"),
            new KeyValuePair<string, string>("net_stats", "all")
        };

        internal enum PlayMode
        {
            None,
            Single,
            Host,
            JoinCode,
            Lan,
            Lobby
        }

        internal sealed class CliOptions
        {
            public string RomPath;
            public bool NoLaunch;
            public bool Multiplayer;
            public string ModeSpec;
        }

        internal sealed class LaunchPlan
        {
            public PlayMode Mode;
            public string Arguments;
            public string HintTitle;
            public string HintMessage;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            CliOptions options;
            LaunchPlan cliPlan = null;

            try
            {
                options = ParseArgs(args);
                if (!string.IsNullOrEmpty(options.ModeSpec))
                {
                    cliPlan = BuildLaunchPlanFromSpec(options.ModeSpec);
                }
            }
            catch (Exception ex)
            {
                bool quiet = HasNoLaunchArg(args);
                if (!quiet)
                {
                    ShowError(ex.Message);
                }
                else
                {
                    try { Console.Error.WriteLine(ex.Message); } catch { }
                }
                return 1;
            }

            // Enable TLS 1.2 for GitHub downloads on .NET Framework 4.x
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            }
            catch
            {
                // Ignore if OS enforces defaults
            }

            string mvc2Exe = Path.Combine(InstallDir, "mvc2.exe");
            bool runInstaller = !options.Multiplayer || !File.Exists(mvc2Exe);

            if (runInstaller)
            {
                using (var form = new SetupForm(options.RomPath, options.NoLaunch))
                {
                    Application.Run(form);
                    if (form.ExitCode != 0)
                    {
                        return form.ExitCode;
                    }
                }
            }

            if (!File.Exists(mvc2Exe))
            {
                string msg = "Could not find mvc2.exe in:\n" + InstallDir;
                if (!options.NoLaunch)
                {
                    ShowError(msg);
                }
                else
                {
                    try { Console.Error.WriteLine(msg); } catch { }
                }
                return 1;
            }

            if (options.NoLaunch)
            {
                // Automated/headless mode: setup (if needed) and mode validation already succeeded.
                return 0;
            }

            LaunchPlan plan = cliPlan;
            if (plan == null)
            {
                using (var chooser = new PlayChooserForm())
                {
                    if (chooser.ShowDialog() != DialogResult.OK || chooser.SelectedPlan == null)
                    {
                        return 0;
                    }
                    plan = chooser.SelectedPlan;
                }
            }

            try
            {
                if (!string.IsNullOrEmpty(plan.HintMessage))
                {
                    MessageBox.Show(
                        plan.HintMessage,
                        string.IsNullOrEmpty(plan.HintTitle) ? "Marvel vs. Capcom 2" : plan.HintTitle,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }

                LaunchGame(mvc2Exe, InstallDir, plan.Arguments);
                return 0;
            }
            catch (Exception ex)
            {
                ShowError("Could not launch Marvel vs. Capcom 2.\n\nDetails: " + ex.Message);
                return 1;
            }
        }

        private static bool HasNoLaunchArg(string[] args)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg)) continue;
                if (arg.Equals("/nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("--nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-nolaunch", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static CliOptions ParseArgs(string[] args)
        {
            var opts = new CliOptions();

            if (args == null)
            {
                return opts;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg))
                {
                    continue;
                }

                if (arg.Equals("/nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("--nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-nolaunch", StringComparison.OrdinalIgnoreCase))
                {
                    opts.NoLaunch = true;
                }
                else if (arg.Equals("/multiplayer", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--multiplayer", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-multiplayer", StringComparison.OrdinalIgnoreCase))
                {
                    opts.Multiplayer = true;
                }
                else if (arg.Equals("/rom", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--rom", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-rom", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Missing file path after /rom.");
                    }
                    opts.RomPath = args[++i];
                }
                else if (arg.StartsWith("/rom=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.RomPath = arg.Substring(5);
                }
                else if (arg.StartsWith("--rom=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.RomPath = arg.Substring(6);
                }
                else if (arg.Equals("/mode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--mode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-mode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("/choicemode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--choicemode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-choicemode", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Missing value after " + arg + ".");
                    }
                    opts.ModeSpec = args[++i];
                }
                else if (arg.StartsWith("/mode=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ModeSpec = arg.Substring(6);
                }
                else if (arg.StartsWith("--mode=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ModeSpec = arg.Substring(7);
                }
                else if (arg.StartsWith("/choicemode=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ModeSpec = arg.Substring(12);
                }
                else if (arg.StartsWith("--choicemode=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ModeSpec = arg.Substring(13);
                }
            }

            return opts;
        }

        internal static LaunchPlan BuildLaunchPlanFromSpec(string spec)
        {
            if (string.IsNullOrWhiteSpace(spec))
            {
                throw new ArgumentException("Empty /mode value. Use: single, host, join:<code>, lan, or lobby.");
            }

            string trimmed = spec.Trim();
            if (trimmed.Equals("single", StringComparison.OrdinalIgnoreCase))
            {
                return BuildLaunchPlan(PlayMode.Single, null);
            }
            if (trimmed.Equals("host", StringComparison.OrdinalIgnoreCase))
            {
                return BuildLaunchPlan(PlayMode.Host, null);
            }
            if (trimmed.Equals("lan", StringComparison.OrdinalIgnoreCase))
            {
                return BuildLaunchPlan(PlayMode.Lan, null);
            }
            if (trimmed.Equals("lobby", StringComparison.OrdinalIgnoreCase))
            {
                return BuildLaunchPlan(PlayMode.Lobby, null);
            }
            if (trimmed.StartsWith("join:", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("join=", StringComparison.OrdinalIgnoreCase))
            {
                string target = trimmed.Substring(5);
                return BuildLaunchPlan(PlayMode.JoinCode, target);
            }

            throw new ArgumentException(
                "Unknown /mode value: " + trimmed + "\nExpected: single, host, join:<code>, lan, or lobby.");
        }

        internal static LaunchPlan BuildLaunchPlan(PlayMode mode, string joinTarget)
        {
            switch (mode)
            {
                case PlayMode.Single:
                    return new LaunchPlan
                    {
                        Mode = PlayMode.Single,
                        Arguments = null,
                        HintTitle = null,
                        HintMessage = null
                    };

                case PlayMode.Host:
                    return new LaunchPlan
                    {
                        Mode = PlayMode.Host,
                        Arguments = "--host 7000",
                        HintTitle = "Hosting a Game",
                        HintMessage = HostHintMessage
                    };

                case PlayMode.JoinCode:
                    string clean = NormalizeJoinTarget(joinTarget);
                    if (string.IsNullOrEmpty(clean))
                    {
                        throw new ArgumentException("Please enter your friend's game code or IP:PORT.");
                    }
                    if (ContainsWhitespaceOrQuote(clean))
                    {
                        throw new ArgumentException("Game code cannot contain spaces or quotes.");
                    }
                    return new LaunchPlan
                    {
                        Mode = PlayMode.JoinCode,
                        Arguments = "--join " + clean,
                        HintTitle = null,
                        HintMessage = null
                    };

                case PlayMode.Lan:
                    return new LaunchPlan
                    {
                        Mode = PlayMode.Lan,
                        Arguments = "--join lan",
                        HintTitle = null,
                        HintMessage = null
                    };

                case PlayMode.Lobby:
                    return new LaunchPlan
                    {
                        Mode = PlayMode.Lobby,
                        Arguments = null,
                        HintTitle = "Online Lobby",
                        HintMessage = LobbyHintMessage
                    };

                default:
                    throw new ArgumentException("Unsupported play mode.");
            }
        }

        internal static string NormalizeJoinTarget(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            string text = raw.Trim();
            const string uriPrefix = "mvc2://join/";
            if (text.StartsWith(uriPrefix, StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(uriPrefix.Length).Trim();
            }
            return text;
        }

        internal static bool ContainsWhitespaceOrQuote(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c) || c == '"' || c == '\'')
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool LooksLikeJoinTarget(string text)
        {
            string clean = NormalizeJoinTarget(text);
            if (string.IsNullOrEmpty(clean) || clean.Length > 80)
            {
                return false;
            }

            if (HostCodeRegex.IsMatch(clean))
            {
                return true;
            }

            Match ipv4 = Ipv4PortRegex.Match(clean);
            if (ipv4.Success)
            {
                int a, b, c, d, port;
                if (int.TryParse(ipv4.Groups[1].Value, out a) && a <= 255 &&
                    int.TryParse(ipv4.Groups[2].Value, out b) && b <= 255 &&
                    int.TryParse(ipv4.Groups[3].Value, out c) && c <= 255 &&
                    int.TryParse(ipv4.Groups[4].Value, out d) && d <= 255 &&
                    int.TryParse(ipv4.Groups[5].Value, out port) && port >= 1 && port <= 65535)
                {
                    return true;
                }
                return false;
            }

            Match ipv6 = Ipv6PortRegex.Match(clean);
            if (ipv6.Success)
            {
                int port;
                if (int.TryParse(ipv6.Groups[1].Value, out port) && port >= 1 && port <= 65535)
                {
                    return true;
                }
            }

            return false;
        }

        internal static string TryGetJoinTargetFromClipboard()
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    return null;
                }
                string text = Clipboard.GetText();
                if (LooksLikeJoinTarget(text))
                {
                    return NormalizeJoinTarget(text);
                }
            }
            catch
            {
            }
            return null;
        }

        internal static void ShowError(string message)
        {
            MessageBox.Show(
                message,
                "Marvel vs. Capcom 2 Setup",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        internal sealed class ChoiceButton : Button
        {
            private readonly string _title;
            private readonly string _subtitle;
            private readonly Color _accentColor;
            private bool _hovered;
            private bool _pressed;

            public ChoiceButton(string title, string subtitle, Color accentColor)
            {
                _title = title;
                _subtitle = subtitle;
                _accentColor = accentColor;

                Text = title;
                AccessibleName = title;
                AccessibleDescription = subtitle;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                Cursor = Cursors.Hand;
                TabStop = true;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                _hovered = true;
                Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                _hovered = false;
                _pressed = false;
                Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                if (mevent.Button == MouseButtons.Left)
                {
                    _pressed = true;
                    Invalidate();
                }
                base.OnMouseDown(mevent);
            }

            protected override void OnMouseUp(MouseEventArgs mevent)
            {
                _pressed = false;
                Invalidate();
                base.OnMouseUp(mevent);
            }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                Graphics g = pevent.Graphics;
                Rectangle bounds = ClientRectangle;

                Color bg = Color.FromArgb(250, 251, 253);
                Color border = Color.FromArgb(214, 220, 230);
                if (_pressed)
                {
                    bg = Color.FromArgb(228, 238, 252);
                    border = _accentColor;
                }
                else if (_hovered || Focused)
                {
                    bg = Color.FromArgb(239, 245, 254);
                    border = _accentColor;
                }

                using (var bgBrush = new SolidBrush(bg))
                {
                    g.FillRectangle(bgBrush, bounds);
                }

                // Left accent bar
                using (var accentBrush = new SolidBrush(_accentColor))
                {
                    g.FillRectangle(accentBrush, new Rectangle(0, 0, 6, bounds.Height));
                }

                using (var borderPen = new Pen(border, 1))
                {
                    g.DrawRectangle(borderPen, new Rectangle(0, 0, bounds.Width - 1, bounds.Height - 1));
                }

                int textLeft = 18;
                int textWidth = Math.Max(40, bounds.Width - textLeft - 14);

                using (var titleFont = new Font("Segoe UI", 11.0f, FontStyle.Bold))
                using (var subFont = new Font("Segoe UI", 8.75f, FontStyle.Regular))
                {
                    Rectangle titleRect = new Rectangle(textLeft, 8, textWidth, 22);
                    Rectangle subRect = new Rectangle(textLeft, 31, textWidth, 18);

                    TextRenderer.DrawText(
                        g,
                        _title,
                        titleFont,
                        titleRect,
                        Color.FromArgb(24, 30, 42),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    TextRenderer.DrawText(
                        g,
                        _subtitle,
                        subFont,
                        subRect,
                        Color.FromArgb(92, 102, 118),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }

                if (Focused && ShowFocusCues)
                {
                    Rectangle focusRect = new Rectangle(8, 3, bounds.Width - 12, bounds.Height - 6);
                    ControlPaint.DrawFocusRectangle(g, focusRect);
                }
            }
        }

        internal sealed class PlayChooserForm : Form
        {
            public LaunchPlan SelectedPlan { get; private set; }

            public PlayChooserForm()
            {
                Text = "Marvel vs. Capcom 2";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                StartPosition = FormStartPosition.CenterScreen;
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
                BackColor = Color.White;
                ClientSize = new Size(476, 444);

                var headingLabel = new Label
                {
                    Text = "How do you want to play?",
                    Font = new Font("Segoe UI", 15.0f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(20, 26, 38),
                    Location = new Point(22, 18),
                    Size = new Size(432, 30)
                };

                var subLabel = new Label
                {
                    Text = "Pick an option below to start Marvel vs. Capcom 2.",
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                    ForeColor = Color.FromArgb(95, 105, 120),
                    Location = new Point(22, 50),
                    Size = new Size(432, 20)
                };

                string clipCode = TryGetJoinTargetFromClipboard();
                string joinSubtitle = string.IsNullOrEmpty(clipCode)
                    ? "Type or paste a friend's game code or IP address"
                    : "Game code found on clipboard (" + clipCode + ") — click to join";

                int y = 82;
                int btnW = 432;
                int btnH = 56;
                int gap = 10;

                var btnSingle = new ChoiceButton(
                    "Single player",
                    "Play on this PC by yourself or with local controllers",
                    Color.FromArgb(37, 99, 235))
                {
                    Location = new Point(22, y),
                    Size = new Size(btnW, btnH)
                };
                btnSingle.Click += (s, e) => ChooseAndClose(BuildLaunchPlan(PlayMode.Single, null));
                y += btnH + gap;

                var btnHost = new ChoiceButton(
                    "Host a game (online / LAN)",
                    "Start a match and get a code to share with your friend",
                    Color.FromArgb(16, 145, 92))
                {
                    Location = new Point(22, y),
                    Size = new Size(btnW, btnH)
                };
                btnHost.Click += (s, e) => ChooseAndClose(BuildLaunchPlan(PlayMode.Host, null));
                y += btnH + gap;

                var btnJoinCode = new ChoiceButton(
                    "Join with a code",
                    joinSubtitle,
                    Color.FromArgb(217, 119, 6))
                {
                    Location = new Point(22, y),
                    Size = new Size(btnW, btnH)
                };
                btnJoinCode.Click += OnJoinWithCodeClick;
                y += btnH + gap;

                var btnLan = new ChoiceButton(
                    "Join on this network (LAN)",
                    "Join a friend who is hosting on the same Wi-Fi or home network",
                    Color.FromArgb(14, 116, 144))
                {
                    Location = new Point(22, y),
                    Size = new Size(btnW, btnH)
                };
                btnLan.Click += (s, e) => ChooseAndClose(BuildLaunchPlan(PlayMode.Lan, null));
                y += btnH + gap;

                var btnLobby = new ChoiceButton(
                    "Online lobby (everyone)",
                    "Meet and challenge other players online in the built-in lobby",
                    Color.FromArgb(124, 58, 237))
                {
                    Location = new Point(22, y),
                    Size = new Size(btnW, btnH)
                };
                btnLobby.Click += (s, e) => ChooseAndClose(BuildLaunchPlan(PlayMode.Lobby, null));

                var btnClose = new Button
                {
                    Text = "Cancel",
                    DialogResult = DialogResult.Cancel,
                    Location = new Point(358, 404),
                    Size = new Size(96, 30)
                };

                CancelButton = btnClose;

                Controls.Add(headingLabel);
                Controls.Add(subLabel);
                Controls.Add(btnSingle);
                Controls.Add(btnHost);
                Controls.Add(btnJoinCode);
                Controls.Add(btnLan);
                Controls.Add(btnLobby);
                Controls.Add(btnClose);
            }

            private void ChooseAndClose(LaunchPlan plan)
            {
                SelectedPlan = plan;
                DialogResult = DialogResult.OK;
                Close();
            }

            private void OnJoinWithCodeClick(object sender, EventArgs e)
            {
                string detected = TryGetJoinTargetFromClipboard();
                using (var dlg = new JoinCodeDialog(detected))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        ChooseAndClose(BuildLaunchPlan(PlayMode.JoinCode, dlg.JoinCode));
                    }
                }
            }
        }

        internal sealed class JoinCodeDialog : Form
        {
            private readonly TextBox _codeBox;
            private readonly Label _feedbackLabel;

            public string JoinCode { get; private set; }

            public JoinCodeDialog(string prefilledCode)
            {
                Text = "Join with a code";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                StartPosition = FormStartPosition.CenterParent;
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
                BackColor = Color.White;
                ClientSize = new Size(440, 200);

                var titleLabel = new Label
                {
                    Text = "Enter your friend's game code",
                    Font = new Font("Segoe UI", 12.0f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(20, 26, 38),
                    Location = new Point(20, 16),
                    Size = new Size(400, 26)
                };

                var exampleLabel = new Label
                {
                    Text = "Example: 600010-302N4H-MASW94 or 192.168.1.10:7000",
                    ForeColor = Color.FromArgb(95, 105, 120),
                    Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                    Location = new Point(20, 44),
                    Size = new Size(400, 20)
                };

                _codeBox = new TextBox
                {
                    Font = new Font("Consolas", 12.0f, FontStyle.Regular),
                    Location = new Point(20, 72),
                    Size = new Size(318, 28)
                };

                var pasteBtn = new Button
                {
                    Text = "Paste",
                    Location = new Point(346, 71),
                    Size = new Size(74, 30)
                };
                pasteBtn.Click += (s, e) =>
                {
                    try
                    {
                        if (Clipboard.ContainsText())
                        {
                            string pasted = NormalizeJoinTarget(Clipboard.GetText());
                            if (!string.IsNullOrEmpty(pasted))
                            {
                                _codeBox.Text = pasted;
                                _codeBox.SelectionStart = _codeBox.Text.Length;
                                _feedbackLabel.ForeColor = Color.FromArgb(22, 128, 72);
                                _feedbackLabel.Text = "Pasted from clipboard.";
                            }
                        }
                    }
                    catch
                    {
                    }
                };

                _feedbackLabel = new Label
                {
                    Text = string.Empty,
                    Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                    ForeColor = Color.FromArgb(22, 128, 72),
                    Location = new Point(20, 108),
                    Size = new Size(400, 22),
                    AutoEllipsis = true
                };

                if (!string.IsNullOrEmpty(prefilledCode))
                {
                    _codeBox.Text = prefilledCode;
                    _feedbackLabel.Text = "Filled from your clipboard — click Continue to join.";
                }

                var backBtn = new Button
                {
                    Text = "Back",
                    DialogResult = DialogResult.Cancel,
                    Location = new Point(220, 152),
                    Size = new Size(94, 32)
                };

                var continueBtn = new Button
                {
                    Text = "Continue",
                    Location = new Point(322, 152),
                    Size = new Size(98, 32),
                    BackColor = Color.FromArgb(37, 99, 235),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                continueBtn.FlatAppearance.BorderSize = 0;
                continueBtn.Click += OnContinueClick;

                AcceptButton = continueBtn;
                CancelButton = backBtn;

                Controls.Add(titleLabel);
                Controls.Add(exampleLabel);
                Controls.Add(_codeBox);
                Controls.Add(pasteBtn);
                Controls.Add(_feedbackLabel);
                Controls.Add(backBtn);
                Controls.Add(continueBtn);
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                _codeBox.Focus();
                _codeBox.SelectAll();
            }

            private void OnContinueClick(object sender, EventArgs e)
            {
                string clean = NormalizeJoinTarget(_codeBox.Text);
                if (string.IsNullOrEmpty(clean))
                {
                    _feedbackLabel.ForeColor = Color.FromArgb(185, 28, 28);
                    _feedbackLabel.Text = "Please paste or type your friend's code first.";
                    _codeBox.Focus();
                    return;
                }

                if (ContainsWhitespaceOrQuote(clean))
                {
                    _feedbackLabel.ForeColor = Color.FromArgb(185, 28, 28);
                    _feedbackLabel.Text = "Remove spaces or quotes from the code and try again.";
                    _codeBox.Focus();
                    return;
                }

                JoinCode = clean;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        internal sealed class SetupForm : Form
        {
            private readonly string _cliRomPath;
            private readonly bool _noLaunch;
            private readonly Label _titleLabel;
            private readonly Label _statusLabel;
            private readonly Label _detailLabel;
            private readonly ProgressBar _progressBar;
            private bool _started;

            public int ExitCode { get; private set; }

            public SetupForm(string cliRomPath, bool noLaunch)
            {
                _cliRomPath = cliRomPath;
                _noLaunch = noLaunch;
                ExitCode = 0;

                Text = "Marvel vs. Capcom 2 Setup";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                StartPosition = FormStartPosition.CenterScreen;
                ClientSize = new Size(440, 145);
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
                BackColor = SystemColors.Window;

                _titleLabel = new Label
                {
                    Text = "Setting up Marvel vs. Capcom 2...",
                    Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                    Location = new Point(20, 16),
                    Size = new Size(400, 26),
                    AutoEllipsis = true
                };

                _statusLabel = new Label
                {
                    Text = "Starting setup...",
                    Location = new Point(20, 48),
                    Size = new Size(400, 22),
                    AutoEllipsis = true
                };

                _progressBar = new ProgressBar
                {
                    Location = new Point(20, 76),
                    Size = new Size(400, 22),
                    Minimum = 0,
                    Maximum = 100,
                    Value = 5,
                    Style = ProgressBarStyle.Continuous
                };

                _detailLabel = new Label
                {
                    Text = InstallDir,
                    ForeColor = SystemColors.GrayText,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                    Location = new Point(20, 106),
                    Size = new Size(400, 22),
                    AutoEllipsis = true
                };

                Controls.Add(_titleLabel);
                Controls.Add(_statusLabel);
                Controls.Add(_progressBar);
                Controls.Add(_detailLabel);
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                if (_started)
                {
                    return;
                }
                _started = true;

                Thread worker = new Thread(RunSetup);
                worker.IsBackground = true;
                worker.Start();
            }

            private void UpdateUi(string status, string detail, int progress, bool marquee)
            {
                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }

                try
                {
                    Invoke((Action)delegate
                    {
                        if (IsDisposed) return;
                        if (status != null) _statusLabel.Text = status;
                        if (detail != null) _detailLabel.Text = detail;
                        if (marquee)
                        {
                            _progressBar.Style = ProgressBarStyle.Marquee;
                        }
                        else
                        {
                            _progressBar.Style = ProgressBarStyle.Continuous;
                            int clamped = Math.Max(_progressBar.Minimum, Math.Min(_progressBar.Maximum, progress));
                            _progressBar.Value = clamped;
                        }
                    });
                }
                catch (ObjectDisposedException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }

            private string PromptForRomOnUiThread()
            {
                string selected = null;
                Invoke((Action)delegate
                {
                    using (var dlg = new OpenFileDialog())
                    {
                        dlg.Title = "Select your Marvel vs Capcom 2 arcade ROM (mvsc2.zip)";
                        dlg.Filter = "ZIP Archive (*.zip)|*.zip|All Files (*.*)|*.*";
                        dlg.FileName = "mvsc2.zip";
                        dlg.CheckFileExists = true;
                        dlg.Multiselect = false;
                        dlg.RestoreDirectory = true;

                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            selected = dlg.FileName;
                        }
                    }
                });
                return selected;
            }

            private void ShowErrorOnUiThread(string message)
            {
                if (_noLaunch)
                {
                    try { Console.Error.WriteLine(message); } catch { }
                    return;
                }

                if (IsDisposed || !IsHandleCreated)
                {
                    ShowError(message);
                    return;
                }

                Invoke((Action)delegate
                {
                    MessageBox.Show(
                        this,
                        message,
                        "Marvel vs. Capcom 2 Setup",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                });
            }

            private void CloseOnUiThread()
            {
                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }

                try
                {
                    Invoke((Action)delegate
                    {
                        if (!IsDisposed)
                        {
                            Close();
                        }
                    });
                }
                catch
                {
                }
            }

            private void RunSetup()
            {
                try
                {
                    // Step 1: Ensure game build is present
                    UpdateUi("Checking game files...", InstallDir, 10, false);
                    EnsureGameBuild();

                    // Step 2: Ensure mvsc2.zip arcade ROM is installed
                    UpdateUi(
                        HasEmbeddedRom() ? "Unpacking included ROM..." : "Checking for mvsc2.zip arcade ROM...",
                        Path.Combine(InstallDir, @"roms\mvsc2"),
                        35,
                        false);
                    bool romReady = EnsureRomInstalled();
                    if (!romReady)
                    {
                        ExitCode = 2;
                        CloseOnUiThread();
                        return;
                    }

                    // Step 3: Update mvc2.cfg safely
                    UpdateUi("Applying display and online settings...", Path.Combine(InstallDir, "mvc2.cfg"), 65, false);
                    UpdateConfig(Path.Combine(InstallDir, "mvc2.cfg"), ConfigSettings);

                    // Step 4: Create/update Desktop shortcuts (direct play + multiplayer chooser)
                    UpdateUi("Creating Desktop shortcuts...", ShortcutName, 85, false);
                    string mvc2Exe = Path.Combine(InstallDir, "mvc2.exe");
                    CreateDesktopShortcut(
                        mvc2Exe,
                        string.Empty,
                        InstallDir,
                        ShortcutName,
                        mvc2Exe + ",0",
                        "Marvel vs. Capcom 2 (Arcade Native)");

                    string setupExeTarget = EnsureSetupExeTarget();
                    CreateDesktopShortcut(
                        setupExeTarget,
                        "/multiplayer",
                        SetupDir,
                        MultiplayerShortcutName,
                        mvc2Exe + ",0",
                        "Marvel vs. Capcom 2 - Multiplayer & Quick Launch");

                    UpdateUi("Setup complete.", "Ready to play.", 100, false);
                    ExitCode = 0;
                    CloseOnUiThread();
                }
                catch (Exception ex)
                {
                    ExitCode = 1;
                    ShowErrorOnUiThread(ex.Message);
                    CloseOnUiThread();
                }
            }

            private void EnsureGameBuild()
            {
                string mvc2Exe = Path.Combine(InstallDir, "mvc2.exe");
                if (File.Exists(mvc2Exe))
                {
                    Directory.CreateDirectory(Path.Combine(InstallDir, @"roms\mvsc2"));
                    return;
                }

                Directory.CreateDirectory(InstallDir);

                string tempRoot = Path.Combine(Path.GetTempPath(), "mvc2-setup-" + Guid.NewGuid().ToString("N"));
                string tempZip = Path.Combine(tempRoot, "mvc2-windows-1.1.4.zip");
                string tempExtract = Path.Combine(tempRoot, "extract");

                try
                {
                    Directory.CreateDirectory(tempRoot);
                    UpdateUi("Downloading Marvel vs. Capcom 2 build (1.1.4)...", ReleaseUrl, 15, false);

                    using (var client = new WebClient())
                    {
                        client.Headers.Add(HttpRequestHeader.UserAgent, "MvC2-Setup/1.1.4");
                        var done = new ManualResetEventSlim(false);
                        Exception downloadError = null;

                        client.DownloadProgressChanged += (s, ev) =>
                        {
                            int pct = 15 + (int)(ev.ProgressPercentage * 0.15);
                            string detail = ev.TotalBytesToReceive > 0
                                ? string.Format("{0:0.0} MB / {1:0.0} MB", ev.BytesReceived / 1048576.0, ev.TotalBytesToReceive / 1048576.0)
                                : string.Format("{0:0.0} MB downloaded", ev.BytesReceived / 1048576.0);
                            UpdateUi("Downloading Marvel vs. Capcom 2 build (1.1.4)...", detail, pct, false);
                        };

                        client.DownloadFileCompleted += (s, ev) =>
                        {
                            if (ev.Error != null)
                            {
                                downloadError = ev.Error;
                            }
                            else if (ev.Cancelled)
                            {
                                downloadError = new OperationCanceledException("Download was cancelled.");
                            }
                            done.Set();
                        };

                        client.DownloadFileAsync(new Uri(ReleaseUrl), tempZip);
                        done.Wait();

                        if (downloadError != null)
                        {
                            throw new IOException(
                                "Could not download the game build from GitHub.\n\nDetails: " + downloadError.Message,
                                downloadError);
                        }
                    }

                    UpdateUi("Extracting game files...", InstallDir, 30, true);
                    ZipFile.ExtractToDirectory(tempZip, tempExtract);

                    string sourceDir = tempExtract;
                    string[] topDirs = Directory.GetDirectories(tempExtract);
                    string[] topFiles = Directory.GetFiles(tempExtract);
                    if (topFiles.Length == 0 && topDirs.Length == 1)
                    {
                        sourceDir = topDirs[0];
                    }

                    CopyDirectoryMerge(sourceDir, InstallDir);
                    Directory.CreateDirectory(Path.Combine(InstallDir, @"roms\mvsc2"));

                    if (!File.Exists(mvc2Exe))
                    {
                        throw new FileNotFoundException(
                            "The downloaded release archive did not contain mvc2.exe.",
                            mvc2Exe);
                    }
                }
                finally
                {
                    try
                    {
                        if (Directory.Exists(tempRoot))
                        {
                            Directory.Delete(tempRoot, true);
                        }
                    }
                    catch
                    {
                    }
                }
            }

            private bool EnsureRomInstalled()
            {
                string romDir = Path.Combine(InstallDir, @"roms\mvsc2");
                string destZip = Path.Combine(romDir, "mvsc2.zip");
                string unpackedBin = Path.Combine(romDir, "mvsc2.bin");
                Directory.CreateDirectory(romDir);

                string sourceZip = null;

                if (!string.IsNullOrWhiteSpace(_cliRomPath))
                {
                    sourceZip = Path.GetFullPath(_cliRomPath);
                    if (!File.Exists(sourceZip))
                    {
                        throw new FileNotFoundException(
                            "The ROM file specified with /rom was not found:\n" + sourceZip,
                            sourceZip);
                    }
                }
                else
                {
                    // Already installed in destination?
                    if (File.Exists(destZip) && IsValidZipFile(destZip))
                    {
                        return true;
                    }

                    // Check usual local places first (next to exe, Desktop, Downloads, Documents, drive:\roms)
                    sourceZip = FindRomAutomatically();

                    if (sourceZip == null)
                    {
                        // Prepacked default: unpack embedded ROM resource with no dialog
                        if (HasEmbeddedRom())
                        {
                            UpdateUi("Unpacking included ROM...", destZip, 38, false);
                            long lastReported = -1;
                            bool extracted = ExtractEmbeddedRom(destZip, (written, total) =>
                            {
                                if (total > 0 && (written == total || written - lastReported >= 4 * 1024 * 1024))
                                {
                                    lastReported = written;
                                    int pct = 38 + (int)((written * 22L) / total);
                                    string detail = string.Format(
                                        "{0:0.0} MB / {1:0.0} MB",
                                        written / 1048576.0,
                                        total / 1048576.0);
                                    UpdateUi("Unpacking included ROM...", detail, pct, false);
                                }
                            });
                            if (extracted)
                            {
                                return true;
                            }
                        }

                        // Only when no embedded ROM is present, accept an already-unpacked mvsc2.bin
                        if (File.Exists(unpackedBin) && new FileInfo(unpackedBin).Length > 0)
                        {
                            return true;
                        }

                        if (_noLaunch)
                        {
                            ShowErrorOnUiThread("No mvsc2.zip ROM found and /nolaunch prevented interactive selection.");
                            return false;
                        }

                        UpdateUi("Please select your mvsc2.zip ROM file...", "Waiting for file selection", 40, false);
                        sourceZip = PromptForRomOnUiThread();
                        if (string.IsNullOrWhiteSpace(sourceZip))
                        {
                            ShowErrorOnUiThread(
                                "No ROM file was selected.\n\n" +
                                "To play Marvel vs. Capcom 2, place your MAME arcade ROM (mvsc2.zip) in:\n" +
                                romDir + "\n\n" +
                                "Then run MvC2-Setup.exe again.");
                            return false;
                        }
                    }
                }

                ValidateRomZip(sourceZip);

                string fullSrc = Path.GetFullPath(sourceZip);
                string fullDst = Path.GetFullPath(destZip);
                if (!fullSrc.Equals(fullDst, StringComparison.OrdinalIgnoreCase))
                {
                    UpdateUi("Copying arcade ROM (mvsc2.zip)...", fullSrc, 50, false);
                    File.Copy(fullSrc, fullDst, true);
                }

                return true;
            }
        }

        private static string EnsureSetupExeTarget()
        {
            string canonicalExe = Path.Combine(SetupDir, SetupExeName);
            try
            {
                Directory.CreateDirectory(SetupDir);
                string currentExe = Application.ExecutablePath;
                if (!File.Exists(canonicalExe) && !string.IsNullOrEmpty(currentExe) && File.Exists(currentExe))
                {
                    File.Copy(currentExe, canonicalExe, false);
                }
            }
            catch
            {
            }

            if (File.Exists(canonicalExe))
            {
                return canonicalExe;
            }
            return Application.ExecutablePath;
        }

        private static bool HasEmbeddedRom()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedRomResourceName))
                {
                    return s != null && s.Length > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool ExtractEmbeddedRom(string destPath)
        {
            return ExtractEmbeddedRom(destPath, null);
        }

        private static bool ExtractEmbeddedRom(string destPath, Action<long, long> onProgress)
        {
            using (Stream resourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedRomResourceName))
            {
                if (resourceStream == null || resourceStream.Length <= 0)
                {
                    return false;
                }

                string dir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tempPath = Path.Combine(
                    string.IsNullOrEmpty(dir) ? "." : dir,
                    ".mvsc2.extract.zip");
                long totalBytes = resourceStream.Length;
                long writtenBytes = 0;

                try
                {
                    byte[] buffer = new byte[1024 * 1024];
                    using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, buffer.Length))
                    {
                        int read;
                        while ((read = resourceStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            fs.Write(buffer, 0, read);
                            writtenBytes += read;
                            if (onProgress != null)
                            {
                                onProgress(writtenBytes, totalBytes);
                            }
                        }
                    }

                    ValidateRomZip(tempPath);

                    if (File.Exists(destPath))
                    {
                        File.Delete(destPath);
                    }
                    File.Move(tempPath, destPath);
                    return true;
                }
                finally
                {
                    try
                    {
                        if (File.Exists(tempPath))
                        {
                            File.Delete(tempPath);
                        }
                    }
                    catch
                    {
                    }
                }
            }
        }

        private static string FindRomAutomatically()
        {
            var candidates = new List<string>();

            // 1. Next to the exe
            string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
            if (!string.IsNullOrEmpty(exeDir))
            {
                candidates.Add(Path.Combine(exeDir, "mvsc2.zip"));
            }

            // 2. Desktop
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!string.IsNullOrEmpty(desktop))
            {
                candidates.Add(Path.Combine(desktop, "mvsc2.zip"));
            }

            // 3. Downloads
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                candidates.Add(Path.Combine(userProfile, @"Downloads\mvsc2.zip"));
            }

            // 4. Documents
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (!string.IsNullOrEmpty(documents))
            {
                candidates.Add(Path.Combine(documents, "mvsc2.zip"));
            }

            // 5. Any drive root\roms (and root\roms\mvsc2)
            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (!drive.IsReady) continue;
                        if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable) continue;

                        string rootRoms = Path.Combine(drive.RootDirectory.FullName, "roms");
                        candidates.Add(Path.Combine(rootRoms, "mvsc2.zip"));
                        candidates.Add(Path.Combine(rootRoms, @"mvsc2\mvsc2.zip"));
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }

            foreach (string path in candidates)
            {
                try
                {
                    if (File.Exists(path) && IsValidZipFile(path))
                    {
                        return path;
                    }
                }
                catch
                {
                }
            }

            return null;
        }

        private static bool IsValidZipFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return false;
            }

            if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                using (ZipArchive archive = ZipFile.OpenRead(path))
                {
                    int _ = archive.Entries.Count;
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void ValidateRomZip(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The selected ROM file does not exist:\n" + path, path);
            }

            if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "The selected file must be a .zip archive (mvsc2.zip):\n" + path);
            }

            try
            {
                using (ZipArchive archive = ZipFile.OpenRead(path))
                {
                    int _ = archive.Entries.Count;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "The selected file is not a valid ZIP archive:\n" + path + "\n\nDetails: " + ex.Message,
                    ex);
            }
        }

        private static void CopyDirectoryMerge(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);

            foreach (string filePath in Directory.GetFiles(sourceDir))
            {
                string fileName = Path.GetFileName(filePath);
                string destPath = Path.Combine(targetDir, fileName);
                // Preserve an existing mvc2.cfg if present; overwrite binaries/docs so the build is complete
                if (fileName.Equals("mvc2.cfg", StringComparison.OrdinalIgnoreCase) && File.Exists(destPath))
                {
                    continue;
                }
                File.Copy(filePath, destPath, true);
            }

            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                string dirName = Path.GetFileName(subDir);
                CopyDirectoryMerge(subDir, Path.Combine(targetDir, dirName));
            }
        }

        private static void UpdateConfig(string cfgPath, KeyValuePair<string, string>[] desiredSettings)
        {
            var desiredMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var desiredOrder = new List<string>();
            foreach (var kv in desiredSettings)
            {
                if (!desiredMap.ContainsKey(kv.Key))
                {
                    desiredOrder.Add(kv.Key);
                }
                desiredMap[kv.Key] = kv.Value;
            }

            List<string> lines = new List<string>();
            string newline = "\r\n";

            if (File.Exists(cfgPath))
            {
                string raw = File.ReadAllText(cfgPath, Encoding.UTF8);
                if (!raw.Contains("\r\n") && raw.Contains("\n"))
                {
                    newline = "\n";
                }

                string normalized = raw.Replace("\r\n", "\n").Replace("\r", "\n");
                string[] split = normalized.Split('\n');
                int count = split.Length;
                if (count > 0 && split[count - 1].Length == 0)
                {
                    count--;
                }
                for (int i = 0; i < count; i++)
                {
                    lines.Add(split[i]);
                }
            }

            var activeKeyRegex = new Regex(@"^\s*([A-Za-z0-9_]+)\s*=", RegexOptions.Compiled);
            var seenDesiredKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var outputLines = new List<string>(lines.Count + desiredOrder.Count);

            foreach (string line in lines)
            {
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith("#") || trimmed.Length == 0)
                {
                    outputLines.Add(line);
                    continue;
                }

                Match m = activeKeyRegex.Match(line);
                if (m.Success)
                {
                    string key = m.Groups[1].Value;
                    string targetValue;
                    if (desiredMap.TryGetValue(key, out targetValue))
                    {
                        if (!seenDesiredKeys.Contains(key))
                        {
                            seenDesiredKeys.Add(key);
                            outputLines.Add(key + " = " + targetValue);
                        }
                        // Drop any duplicate active lines for the same managed key
                        continue;
                    }
                }

                outputLines.Add(line);
            }

            foreach (string key in desiredOrder)
            {
                if (!seenDesiredKeys.Contains(key))
                {
                    outputLines.Add(key + " = " + desiredMap[key]);
                }
            }

            string finalContent = string.Join(newline, outputLines.ToArray()) + newline;
            File.WriteAllText(cfgPath, finalContent, new UTF8Encoding(false));
        }

        private static void CreateDesktopShortcut(
            string targetExe,
            string arguments,
            string workingDir,
            string shortcutFileName,
            string iconLocation,
            string description)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string shortcutPath = Path.Combine(desktop, shortcutFileName);

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                throw new InvalidOperationException("Windows Script Host (WScript.Shell) is unavailable to create the Desktop shortcut.");
            }

            object shell = null;
            object shortcut = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { shortcutPath });

                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments ?? string.Empty });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { string.IsNullOrEmpty(iconLocation) ? (targetExe + ",0") : iconLocation });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description ?? string.Empty });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                if (shortcut != null && Marshal.IsComObject(shortcut))
                {
                    Marshal.ReleaseComObject(shortcut);
                }
                if (shell != null && Marshal.IsComObject(shell))
                {
                    Marshal.ReleaseComObject(shell);
                }
            }
        }

        private static void LaunchGame(string exePath, string workingDir, string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                WorkingDirectory = workingDir,
                UseShellExecute = true
            };
            if (!string.IsNullOrEmpty(arguments))
            {
                psi.Arguments = arguments;
            }
            Process.Start(psi);
        }
    }
}
