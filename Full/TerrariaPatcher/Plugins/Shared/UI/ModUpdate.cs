using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using Newtonsoft.Json.Linq;
using Terraria;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Keeps everyone on the newest Zênite: the latest release on GitHub is looked up when the game starts and every
    /// half hour. An older one switches its functions off and shows only the window to update, which downloads the
    /// same edition, saves and closes the game, and runs the package's own installer, which opens the game again.
    /// Without internet, or with GitHub out of reach, nothing is held back.
    /// </summary>
    public static class ModUpdate
    {
        /// <summary>
        /// This version. It must be the release's tag, without the "v", and the newest heading of CHANGELOG.md.
        /// </summary>
        public const string Version = "2.9.18";

#if LIGHT
        public const string Edition = "Light";
#else
        public const string Edition = "Full";
#endif

        public const string Releases = "https://github.com/ferpgshy/terraria-zenite-menu/releases/latest";

        private const string Latest = "https://api.github.com/repos/ferpgshy/terraria-zenite-menu/releases/latest";
        /// <summary>
        /// How often a game left open looks again. The release page's redirect is read, which GitHub does not count like
        /// its API (60 a hour for everyone behind the same internet), so it can be this often.
        /// </summary>
        private const int CheckEveryMinutes = 2;

        private static readonly object gate = new object();
        private static Thread checker;
        private static volatile string newest;

        /// <summary>
        /// The update in progress: 0 none, 1 downloading, 2 installing (the game is closing), 3 failed.
        /// </summary>
        private static volatile int step;

        private static volatile int percent;
        private static volatile string problem;
        private static volatile bool quitWhenOut, leave;

        static ModUpdate()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType) 3072;
            }
            catch (Exception)
            {
                // The download says why.
            }
        }

        /// <summary>
        /// The newest version, once known.
        /// </summary>
        public static string Newest
        {
            get { return newest; }
        }

        public static bool IsOutdated
        {
            get
            {
                var found = newest;
                return found != null && Compare(found, Version) > 0;
            }
        }

        public static bool Downloading
        {
            get { return step == 1; }
        }

        public static bool Installing
        {
            get { return step == 2; }
        }

        public static int Percent
        {
            get { return percent; }
        }

        public static string Problem
        {
            get { return step == 3 ? problem : null; }
        }

        /// <summary>
        /// Starts looking, once. Called on every update.
        /// </summary>
        public static void Update()
        {
            lock (gate)
            {
                if (checker == null)
                {
                    checker = new Thread(Checking) { IsBackground = true, Name = "Zenite versao" };
                    checker.Start();
                }
            }

            // Leaving the world is done from the game's own thread.
            if (leave)
            {
                leave = false;

                // The game saves on a thread of its own, and says when it is done.
                if (Main.gameMenu) quitWhenOut = true;
                else WorldGen.SaveAndQuit(() => quitWhenOut = true);
            }

            // Saved and out of the world: the installer is waiting for the game to close.
            if (quitWhenOut && Main.gameMenu)
            {
                quitWhenOut = false;
                Main.instance.Exit();
            }
        }

        private static void Checking()
        {
            while (true)
            {
                try
                {
                    var tag = FromRedirect() ?? FromApi();
                    if (Parse(tag) != null) newest = tag;
                }
                catch (Exception)
                {
                    // No internet, or GitHub is out of reach: tried again later.
                }

                Thread.Sleep(TimeSpan.FromMinutes(CheckEveryMinutes));
            }
        }

        /// <summary>
        /// The newest version from where the release page sends to (…/releases/tag/v2.9.11), without following it.
        /// </summary>
        private static string FromRedirect()
        {
            try
            {
                var request = (HttpWebRequest) WebRequest.Create(Releases);
                request.Method = "HEAD";
                request.AllowAutoRedirect = false;
                request.UserAgent = "Zenite-mod/" + Version;
                request.Timeout = 15000;
                using (var response = (HttpWebResponse) request.GetResponse())
                {
                    var where = response.Headers["Location"] ?? "";
                    var at = where.LastIndexOf("/tag/", StringComparison.Ordinal);
                    return at < 0 ? null : Uri.UnescapeDataString(where.Substring(at + 5)).TrimStart('v', 'V');
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// The same from GitHub's API, if the page did not say.
        /// </summary>
        private static string FromApi()
        {
            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent] = "Zenite-mod/" + Version;
                client.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                var release = JObject.Parse(client.DownloadString(Latest));
                return ((string) release["tag_name"] ?? "").TrimStart('v', 'V');
            }
        }

        /// <summary>
        /// Compares two versions like 2.4.10 and 2.4.9, part by part.
        /// </summary>
        public static int Compare(string left, string right)
        {
            var a = Parse(left) ?? new int[0];
            var b = Parse(right) ?? new int[0];

            for (var i = 0; i < Math.Max(a.Length, b.Length); i++)
            {
                var x = i < a.Length ? a[i] : 0;
                var y = i < b.Length ? b[i] : 0;
                if (x != y) return x.CompareTo(y);
            }

            return 0;
        }

        private static int[] Parse(string version)
        {
            if (string.IsNullOrEmpty(version)) return null;

            var parts = version.Split('.');
            var numbers = new int[parts.Length];
            for (var i = 0; i < parts.Length; i++)
                if (!int.TryParse(parts[i], out numbers[i]) || numbers[i] < 0) return null;

            return numbers;
        }

        /// <summary>
        /// Opens the newest release's page in the browser.
        /// </summary>
        public static bool OpenPage()
        {
            try
            {
                Process.Start(new ProcessStartInfo(Releases) { UseShellExecute = true });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        #region Updating

        /// <summary>
        /// Downloads the newest package of this edition, then hands over to its installer and closes the game.
        /// </summary>
        public static void Start()
        {
            if (step == 1 || step == 2 || newest == null) return;

            // The launcher, when it is there, does the rest in its own window: it waits for the game to close,
            // installs without any console, and opens the game again.
            var launcher = Path.Combine(Path.GetDirectoryName(typeof(Main).Assembly.Location), @"Mod menu\Zenite.exe");
            if (File.Exists(launcher))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(launcher, "--atualizar") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(launcher) });
                    step = 2;
                    LeaveAndQuit();
                    return;
                }
                catch (Exception)
                {
                    // The download below.
                }
            }

            step = 1;
            percent = 0;
            problem = null;

            var version = newest;
            var thread = new Thread(() => Download(version)) { IsBackground = true, Name = "Zenite atualizacao" };
            thread.Start();
        }

        private static void Download(string version)
        {
            try
            {
                var folder = Path.Combine(Path.GetTempPath(), "Zenite atualizacao", version);
                Directory.CreateDirectory(folder);

                var zip = Path.Combine(folder, "pacote.zip");
                // The release has only the launcher: the editions come from the code of that version, whose Light
                // and Full folders are the packages themselves.
                var url = "https://github.com/ferpgshy/terraria-zenite-menu/archive/refs/tags/v" + version + ".zip";

                using (var client = new WebClient())
                using (var finished = new ManualResetEvent(false))
                {
                    Exception failure = null;
                    client.Headers[HttpRequestHeader.UserAgent] = "Zenite-mod/" + Version;
                    client.DownloadProgressChanged += (sender, e) =>
                        percent = e.TotalBytesToReceive > 0 ? e.ProgressPercentage : (int) Math.Min(99, e.BytesReceived / 30000);
                    client.DownloadFileCompleted += (sender, e) =>
                    {
                        failure = e.Error;
                        finished.Set();
                    };
                    client.DownloadFileAsync(new Uri(url), zip);
                    finished.WaitOne();

                    if (failure != null) throw failure;
                }

                if (new FileInfo(zip).Length < 100 * 1024) throw new Exception("o pacote baixado veio incompleto");

                RunInstaller(folder, zip);

                step = 2;
                LeaveAndQuit();
            }
            catch (Exception ex)
            {
                problem = Explain(ex);
                step = 3;
            }
        }

        /// <summary>
        /// A small script, beside the package, that unpacks it, clears the "downloaded from the internet" mark the
        /// installer cannot run with, and starts the installer, which waits for the game to close and opens it again.
        /// </summary>
        private static void RunInstaller(string folder, string zip)
        {
            var game = Path.GetDirectoryName(typeof(Main).Assembly.Location);
            var unpacked = Path.Combine(folder, "pacote");
            var script = Path.Combine(folder, "atualizar-zenite.ps1");

            var text =
                "$ErrorActionPreference = 'Stop'\r\n" +
                "try {\r\n" +
                "    $pasta = " + Quote(unpacked) + "\r\n" +
                "    if (Test-Path -LiteralPath $pasta) { Remove-Item -LiteralPath $pasta -Recurse -Force }\r\n" +
                "    Expand-Archive -LiteralPath " + Quote(zip) + " -DestinationPath $pasta -Force\r\n" +
                "    Get-ChildItem -LiteralPath $pasta -Recurse | Unblock-File\r\n" +
                "    $instalador = Get-ChildItem -LiteralPath $pasta -Recurse -Filter 'atualizar.ps1' | Where-Object { $_.Directory.Name -eq '" + Edition + "' } | Select-Object -First 1\r\n" +
                "    & $instalador.FullName -Jogo " + Quote(game) + " -EsperarJogo\r\n" +
                "} catch {\r\n" +
                "    Add-Type -AssemblyName System.Windows.Forms\r\n" +
                "    [System.Windows.Forms.MessageBox]::Show('A atualização do Zênite falhou: ' + $_.Exception.Message + " +
                "\"`r`n`r`nBaixe a versão nova em " + Releases + "\", 'Zênite') | Out-Null\r\n" +
                "}\r\n";

            File.WriteAllText(script, text, new System.Text.UTF8Encoding(true));

            var powershell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                @"SysWOW64\WindowsPowerShell\v1.0\powershell.exe");
            if (!File.Exists(powershell))
                powershell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    @"System32\WindowsPowerShell\v1.0\powershell.exe");

            Process.Start(new ProcessStartInfo
            {
                FileName = powershell,
                Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\"",
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        /// <summary>
        /// Saves the character, and the world when it is one's own, and closes the game once back at the title.
        /// </summary>
        private static void LeaveAndQuit()
        {
            leave = true;
        }

        private static string Quote(string text)
        {
            return "'" + text.Replace("'", "''") + "'";
        }

        private static string Explain(Exception ex)
        {
            var web = ex as WebException;
            if (web != null && web.Response is HttpWebResponse && ((HttpWebResponse) web.Response).StatusCode == HttpStatusCode.NotFound)
                return "o pacote dessa versão não está no GitHub";

            var message = ex.Message ?? "erro";
            return message.Length > 140 ? message.Substring(0, 140) : message;
        }

        #endregion
    }
}
