// Flame : fenêtre Windows autour de index.html (WebView2).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using Microsoft.Web.WebView2.WinForms;
using Windows.Media;
using Windows.Media.Control;
using AsyncStatus = Windows.Foundation.AsyncStatus;
using Windows.Storage.Streams;

[assembly: AssemblyTitle("Flame")]
[assembly: AssemblyProduct("Flame")]
[assembly: AssemblyDescription("Flame")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Program
{
    const string Pipe = "Flame.ouvrir";
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);

    [STAThread]
    static void Main(string[] args)
    {
        bool reduit = args.Length > 0 && args[0] == "--reduit";
        string file = args.Length > 0 && File.Exists(args[0]) ? Path.GetFullPath(args[0]) : "";
        bool first;
        using (var mutex = new Mutex(true, @"Local\Flame.instance", out first))
        {
            if (!first && reduit) return;
            if (!first)
            {
                // Déjà ouvert : on confie le fichier à la fenêtre existante.
                try
                {
                    AllowSetForegroundWindow(-1);
                    using (var c = new NamedPipeClientStream(".", Pipe, PipeDirection.Out))
                    {
                        c.Connect(4000);
                        var b = Encoding.UTF8.GetBytes(file);
                        c.Write(b, 0, b.Length);
                    }
                }
                catch (Exception) { }
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var w = new Fenetre(file, reduit);
            var t = new Thread(() => Ecouter(w)) { IsBackground = true };
            t.Start();
            Application.Run(w);
        }
    }

    static void Ecouter(Fenetre w)
    {
        while (true)
        {
            try
            {
                using (var s = new NamedPipeServerStream(Pipe, PipeDirection.In, 1))
                {
                    s.WaitForConnection();
                    string f = new StreamReader(s, Encoding.UTF8).ReadToEnd();
                    if (w.IsHandleCreated) w.BeginInvoke(new Action(() => w.Recevoir(f)));
                }
            }
            catch (Exception) { Thread.Sleep(300); }
        }
    }
}

class Fenetre : Form
{
    const string Hote = "feuillet.example", Cle = "Flame";
    const string Origine = "https://" + Hote + "/";
    static readonly string Dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Flame");
    static readonly string Autorises = Path.Combine(Dossier, "fichiers.txt");
    static readonly string CopiesDefaut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Sauvegardes Flame");
    static readonly string CopiesChoix = Path.Combine(Dossier, "sauvegardes.txt");
    static readonly string Position = Path.Combine(Dossier, "fenetre.txt");
    static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    readonly WebView2 web = new WebView2();
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    // Seuls les fichiers choisis par l'utilisateur peuvent être lus ou écrits par la page.
    readonly HashSet<string> permis = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    string attente;
    bool pret, fermer, grande, demarre;
    readonly Veille veille;
    readonly Lecteur lecteur;

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);

    public Fenetre(string fichier, bool reduit)
    {
        attente = fichier;
        Directory.CreateDirectory(Dossier);
        try { if (File.Exists(Autorises)) foreach (var l in File.ReadAllLines(Autorises)) if (l != "") permis.Add(l); } catch (IOException) { }
        Text = "Accueil";
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = Color.FromArgb(0x4b, 0x46, 0x45);
        MinimumSize = new Size(420, 480);
        StartPosition = FormStartPosition.Manual;
        Placer();
        grande = WindowState == FormWindowState.Maximized;
        if (reduit) WindowState = FormWindowState.Minimized;
        else demarre = true;
        Resize += (s, e) => { if (WindowState == FormWindowState.Minimized) return; if (!demarre) { demarre = true; if (grande) WindowState = FormWindowState.Maximized; } grande = WindowState == FormWindowState.Maximized; };
        Action<object> vers = o => { if (IsHandleCreated) try { BeginInvoke(new Action(() => { if (pret) Envoyer(o); })); } catch (InvalidOperationException) { } };
        lecteur = new Lecteur(vers);
        veille = new Veille(vers, lecteur);
        web.Dock = DockStyle.Fill;
        web.DefaultBackgroundColor = BackColor;
        Controls.Add(web);
        Load += async (s, e) => await Demarrer();
        FormClosing += Fermeture;
    }

    void Placer()
    {
        var z = Screen.PrimaryScreen.WorkingArea;
        var r = new Rectangle(z.X + z.Width / 10, z.Y + z.Height / 12, z.Width * 8 / 10, z.Height * 10 / 12);
        try
        {
            if (File.Exists(Position))
            {
                var p = File.ReadAllText(Position).Split(',');
                var q = new Rectangle(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]));
                foreach (var sc in Screen.AllScreens)
                    if (sc.WorkingArea.IntersectsWith(new Rectangle(q.X + 60, q.Y + 5, Math.Max(1, q.Width - 120), 30))) r = q;
                if (p[4] == "1") WindowState = FormWindowState.Maximized;
            }
        }
        catch (Exception) { }
        Bounds = r;
    }

    async Task Demarrer()
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Dossier, "Donnees"), new CoreWebView2EnvironmentOptions { Language = "fr-FR" });
            await web.EnsureCoreWebView2Async(env);
        }
        catch (Exception e)
        {
            MessageBox.Show("Flame a besoin de Microsoft Edge WebView2, fourni avec Windows 11.\n\n" + e.Message, "Flame", MessageBoxButtons.OK, MessageBoxIcon.Error);
            fermer = true; Close(); return;
        }
        var c = web.CoreWebView2;
        c.Settings.AreDevToolsEnabled = false;
        c.Settings.IsStatusBarEnabled = false;
        c.Settings.IsZoomControlEnabled = true;
        c.Settings.IsSwipeNavigationEnabled = false;
        c.Settings.IsPasswordAutosaveEnabled = false;
        c.Settings.IsGeneralAutofillEnabled = false;
        c.SetVirtualHostNameToFolderMapping(Hote, Path.Combine(Application.StartupPath, "app"), CoreWebView2HostResourceAccessKind.Deny);
        c.DocumentTitleChanged += (s, e) => Text = c.DocumentTitle;
        c.NavigationStarting += (s, e) => { if (!e.Uri.StartsWith(Origine, StringComparison.OrdinalIgnoreCase)) { e.Cancel = true; Lien(e.Uri); } };
        c.NewWindowRequested += (s, e) => { e.Handled = true; Lien(e.Uri); };
        c.ProcessFailed += (s, e) => { if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) { pret = false; c.Reload(); } };
        c.WebMessageReceived += Message;
        c.Navigate(Origine + "index.html?v=" + File.GetLastWriteTimeUtc(Path.Combine(Application.StartupPath, "app", "index.html")).Ticks);
    }

    static void Lien(string u)
    {
        Uri x;
        if (Uri.TryCreate(u, UriKind.Absolute, out x) && (x.Scheme == "http" || x.Scheme == "https" || x.Scheme == "mailto"))
            try { Process.Start(new ProcessStartInfo(x.AbsoluteUri) { UseShellExecute = true }); } catch (Exception) { }
    }

    public void Recevoir(string f)
    {
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
        if (f != "" && File.Exists(f)) { attente = f; Ouvrir(); }
    }

    void Ouvrir()
    {
        if (!pret || attente == "") return;
        Autoriser(attente);
        Envoyer(new { ev = "open", path = attente });
        attente = "";
    }

    void Autoriser(string p) { if (permis.Add(p)) try { File.AppendAllLines(Autorises, new[] { p }); } catch (IOException) { } }
    void Envoyer(object o) { web.CoreWebView2.PostWebMessageAsJson(json.Serialize(o)); }
    static double Date(string p) { return Math.Floor((File.GetLastWriteTimeUtc(p) - Epoch).TotalMilliseconds); }

    void Message(object s, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(Origine, StringComparison.OrdinalIgnoreCase)) return;
        // Hors du gestionnaire WebView2, pour que les boîtes de dialogue ne bloquent pas la page.
        string t = e.TryGetWebMessageAsString();
        BeginInvoke(new Action(() => Traiter(t)));
    }

    void Traiter(string t)
    {
        var m = json.Deserialize<Dictionary<string, object>>(t);
        object id = m["id"];
        try { Envoyer(new { id = id, ok = true, data = Faire((string)m["op"], m) }); }
        catch (Exception x)
        {
            int hr = Marshal.GetHRForException(x) & 0xFFFF;
            Envoyer(new { id = id, ok = false, err = x.Message, locked = x is IOException && (hr == 32 || hr == 33) });
        }
    }

    object Faire(string op, Dictionary<string, object> m)
    {
        switch (op)
        {
            case "ready": pret = true; Ouvrir(); return null;
            case "watch": veille.Regler((bool)m["on"]); return null;
            case "mus": lecteur.Regler((bool)m["on"]); return null;
            case "musCmd": lecteur.Commander((string)m["c"], m.ContainsKey("v") ? Convert.ToDouble(m["v"]) : 0); return null;
            case "musOpen": Lecteur.Ouvrir((string)m["s"], m.ContainsKey("q") ? (string)m["q"] : ""); return null;
            case "auto":
                // Démarrage avec Windows : seulement quand l'utilisateur le demande dans le journal.
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (m.ContainsKey("on"))
                    {
                        if ((bool)m["on"]) k.SetValue(Cle, "\"" + Application.ExecutablePath + "\" --reduit");
                        else k.DeleteValue(Cle, false);
                    }
                    return k.GetValue(Cle) != null;
                }
            case "theme":
                int v = (bool)m["dark"] ? 1 : 0;
                DwmSetWindowAttribute(Handle, 20, ref v, 4);
                return null;
            case "bye": fermer = true; Close(); return null;
            case "open":
                using (var d = new OpenFileDialog { Filter = "Documents (Word, Excel, texte)|*.docx;*.xlsx;*.xlsm;*.csv;*.tsv;*.md;*.txt;*.html;*.htm|Tous les fichiers|*.*" })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return null;
                    Autoriser(d.FileName); return d.FileName;
                }
            case "saveAs":
                string ext = Path.GetExtension((string)m["name"]).ToLowerInvariant(); if (ext != ".xlsx" && ext != ".xlsm") ext = ".docx";
                using (var d = new SaveFileDialog { Filter = (ext == ".docx" ? "Document Word" : "Classeur Excel") + " (*" + ext + ")|*" + ext, DefaultExt = ext.Substring(1), FileName = (string)m["name"] })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return null;
                    Autoriser(d.FileName); return d.FileName;
                }
            case "backupDir": return Copies();
            case "backupPick":
                using (var d = new FolderBrowserDialog { Description = "Où ranger les copies de vos notes ?", SelectedPath = Copies() })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return null;
                    File.WriteAllText(CopiesChoix, d.SelectedPath); return d.SelectedPath;
                }
            case "backupOpen":
                Directory.CreateDirectory(Copies());
                Process.Start(new ProcessStartInfo(Copies()) { UseShellExecute = true }); return null;
            case "backup": return Copier((string)m["day"], (string)m["text"]);
            case "stat": { string p = Verifier(m); return File.Exists(p) ? (object)Date(p) : null; }
            case "read":
                {
                    string p = Verifier(m);
                    using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var b = new MemoryStream()) { f.CopyTo(b); return new { name = Path.GetFileName(p), mod = Date(p), data = Convert.ToBase64String(b.ToArray()) }; }
                }
            case "write":
                {
                    // Écrit d'abord à côté : une panne ne peut pas laisser un document à moitié écrit.
                    string p = Verifier(m), tmp = p + ".feuillet-tmp";
                    try
                    {
                        File.WriteAllBytes(tmp, Convert.FromBase64String((string)m["data"]));
                        if (File.Exists(p)) { using (new FileStream(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } File.Replace(tmp, p, null); }
                        else File.Move(tmp, p);
                    }
                    finally { if (File.Exists(tmp)) File.Delete(tmp); }
                    return Date(p);
                }
        }
        throw new InvalidOperationException("Demande inconnue");
    }

    static string Copies()
    {
        try { if (File.Exists(CopiesChoix)) { string p = File.ReadAllText(CopiesChoix).Trim(); if (p != "") return p; } } catch (IOException) { }
        return CopiesDefaut;
    }

    // Une copie par jour. Ne touche qu'à ses propres fichiers et garde les 14 plus récents.
    static string Copier(string jour, string texte)
    {
        if (!Regex.IsMatch(jour, @"^\d{4}-\d{2}-\d{2}$")) throw new ArgumentException("Date de copie incorrecte.");
        string dir = Copies(), cible = Path.Combine(dir, "Flame-" + jour + ".json"), tmp = cible + ".tmp";
        Directory.CreateDirectory(dir);
        var liste = new List<string>();
        foreach (var x in Directory.GetFiles(dir, "Flame-*.json")) if (Regex.IsMatch(Path.GetFileName(x), @"^Flame-\d{4}-\d{2}-\d{2}\.json$")) liste.Add(x);
        liste.Sort(StringComparer.OrdinalIgnoreCase);
        // Rien n'a changé : les anciennes copies ne sont pas poussées dehors.
        if (liste.Count > 0 && File.ReadAllText(liste[liste.Count - 1]) == texte) return "same";
        try
        {
            File.WriteAllText(tmp, texte, new UTF8Encoding(false));
            if (File.Exists(cible)) File.Replace(tmp, cible, null); else { File.Move(tmp, cible); liste.Add(cible); }
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
        liste.Sort(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < liste.Count - 14; i++) try { File.Delete(liste[i]); } catch (IOException) { }
        return "ok";
    }

    string Verifier(Dictionary<string, object> m)
    {
        string p = Path.GetFullPath((string)m["path"]);
        if (!permis.Contains(p)) throw new UnauthorizedAccessException("Ce fichier n'a pas été choisi dans l'application.");
        return p;
    }

    void Fermeture(object s, FormClosingEventArgs e)
    {
        var r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        try { File.WriteAllText(Position, string.Join(",", r.X, r.Y, r.Width, r.Height, grande ? 1 : 0)); } catch (IOException) { }
        if (fermer || !pret) { veille.Regler(false); lecteur.Regler(false); return; }
        // La page enregistre la dernière frappe, puis répond « bye ».
        e.Cancel = true;
        Envoyer(new { ev = "close" });
        var t = new System.Windows.Forms.Timer { Interval = 4000 };
        t.Tick += (a, b) => { t.Stop(); fermer = true; Close(); };
        t.Start();
    }
}

// Journal : lit le titre de la fenêtre active (navigateur, jeu) et le morceau joué par Spotify.
// Rien n'est écrit ici ni envoyé ailleurs : tout part vers la page.
class Veille
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Saisie s);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int acces, bool herite, int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] struct Saisie { public int Taille; public uint Temps; }
    class Avis { public bool Prive; public int Quand; }

    static readonly HashSet<string> Chromium = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "brave", "chrome", "msedge", "opera", "vivaldi" };
    static readonly HashSet<string> Gecko = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "firefox", "zen", "librewolf" };
    static readonly string[] Reperes = { @"\steamapps\common\", @"\XboxGames\", @"\Epic Games\", @"\Riot Games\", @"\GOG Games\", @"\GOG Galaxy\Games\", @"\Ubisoft Game Launcher\games\", @"\EA Games\", @"\Rockstar Games\" };
    static readonly Regex PasUnJeu = new Regex(@"^(Launcher|DirectXRedist|Riot Client|Social Club|Steamworks Shared|SteamVR|wallpaper_engine|Soundpad|Epic Online Services)$", RegexOptions.IgnoreCase);
    static readonly Regex MotPrive = new Regex("priv|incognito|invit|guest", RegexOptions.IgnoreCase);

    readonly Dictionary<string, Avis> avis = new Dictionary<string, Avis>();
    readonly Action<object> envoyer;
    System.Threading.Timer minuteur;
    int occupe;
    volatile bool actif;

    readonly Lecteur lecteur;
    public Veille(Action<object> e, Lecteur l) { envoyer = e; lecteur = l; }

    public void Regler(bool on)
    {
        actif = on;
        if (on && minuteur == null) minuteur = new System.Threading.Timer(x => Tour(), null, 1000, 2000);
        if (!on && minuteur != null) { minuteur.Dispose(); minuteur = null; avis.Clear(); }
    }

    void Tour()
    {
        if (!actif || Interlocked.Exchange(ref occupe, 1) == 1) return;
        try
        {
            string web = null, jeu = null, musique = Musique(), par = null;
            if (musique == null) musique = lecteur.PourJournal(this, out par);
            IntPtr h = GetForegroundWindow();
            int pid;
            if (h != IntPtr.Zero && GetWindowThreadProcessId(h, out pid) != 0 && pid != 0)
            {
                string exe = Chemin(pid), nom = exe == null ? "" : Path.GetFileNameWithoutExtension(exe);
                if (Chromium.Contains(nom) || Gecko.Contains(nom))
                {
                    // Personne devant l'écran depuis 5 minutes : on ne compte plus.
                    if (Inactif() < 300000 && (Gecko.Contains(nom) || Publique(h, pid))) web = Titre(h);
                }
                else jeu = Jeu(exe, nom, h);
            }
            if (actif && (web != null || jeu != null || musique != null)) envoyer(new { ev = "act", web = web, game = jeu, music = musique, by = par });
        }
        catch (Exception) { }
        finally { Interlocked.Exchange(ref occupe, 0); }
    }

    // Les fenêtres de navigateur visibles : leurs titres, et si toutes sont vérifiées non privées.
    delegate bool Enumerer(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(Enumerer f, IntPtr p);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    public static List<string> Navigateurs(Veille v, out bool publiques)
    {
        var titres = new List<string>(); bool ok = true;
        EnumWindows((h, p) =>
        {
            int pid; string t;
            if (!IsWindowVisible(h) || (t = Titre(h)) == null || GetWindowThreadProcessId(h, out pid) == 0) return true;
            string nom = Path.GetFileNameWithoutExtension(Chemin(pid) ?? "");
            bool g = Gecko.Contains(nom);
            if (!g && !Chromium.Contains(nom)) return true;
            titres.Add(t);
            if (v != null && ok) ok = g ? !MotPrive.IsMatch(t) : v.Publique(h, pid);
            return true;
        }, IntPtr.Zero);
        publiques = ok; return titres;
    }

    static string Titre(IntPtr h) { var s = new StringBuilder(600); GetWindowText(h, s, 600); return s.Length == 0 ? null : s.ToString(); }
    static uint Inactif() { var s = new Saisie(); s.Taille = Marshal.SizeOf(s); return GetLastInputInfo(ref s) ? unchecked((uint)Environment.TickCount - s.Temps) : 0; }

    static string Chemin(int pid)
    {
        IntPtr p = OpenProcess(0x1000, false, pid);
        if (p == IntPtr.Zero) return null;
        try { int n = 1024; var s = new StringBuilder(n); return QueryFullProcessImageName(p, 0, s, ref n) ? s.ToString() : null; }
        finally { CloseHandle(p); }
    }

    // Une fenêtre n'est notée que si l'on a pu vérifier qu'elle n'est pas privée.
    bool Publique(IntPtr h, int pid)
    {
        string cle = h.ToInt64() + "/" + pid;
        Avis a;
        avis.TryGetValue(cle, out a);
        if (a != null && unchecked(Environment.TickCount - a.Quand) < 30000) return !a.Prive;
        bool barre = false, prive = false;
        try
        {
            var c = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
            foreach (AutomationElement b in AutomationElement.FromHandle(h).FindAll(TreeScope.Descendants, c))
            {
                string k = b.Current.ClassName ?? "";
                if (k.IndexOf("ReloadButton", StringComparison.Ordinal) >= 0 || k.IndexOf("BackForwardButton", StringComparison.Ordinal) >= 0) barre = true;
                if (k.IndexOf("Avatar", StringComparison.Ordinal) >= 0 && MotPrive.IsMatch(b.Current.Name ?? "")) prive = true;
            }
        }
        catch (Exception) { barre = false; }
        if (barre || prive) { if (avis.Count > 200) avis.Clear(); avis[cle] = a = new Avis { Prive = prive, Quand = Environment.TickCount }; }
        return a != null && !a.Prive;
    }

    static string Musique()
    {
        foreach (var p in Process.GetProcessesByName("Spotify"))
            using (p)
            {
                string t;
                try { t = p.MainWindowTitle; } catch (Exception) { continue; }
                // En pause, Spotify affiche seulement son nom.
                if (t.IndexOf(" - ", StringComparison.Ordinal) > 0) return t;
            }
        return null;
    }

    static string Jeu(string exe, string nom, IntPtr h)
    {
        if (exe == null) return null;
        if (nom.StartsWith("RobloxPlayer", StringComparison.OrdinalIgnoreCase)) return "Roblox";
        if (nom.Equals("Minecraft.Windows", StringComparison.OrdinalIgnoreCase)) return "Minecraft";
        if (nom.Equals("javaw", StringComparison.OrdinalIgnoreCase)) { string t = Titre(h); return t != null && t.StartsWith("Minecraft", StringComparison.Ordinal) ? "Minecraft" : null; }
        foreach (var r in Reperes)
        {
            int i = exe.IndexOf(r, StringComparison.OrdinalIgnoreCase);
            if (i < 0) continue;
            string s = exe.Substring(i + r.Length);
            int j = s.IndexOf('\\');
            if (j <= 0) continue;
            s = s.Substring(0, j);
            return PasUnJeu.IsMatch(s) ? null : s.Replace('_', ' ');
        }
        return null;
    }
}

// Lecteur : lit et commande la musique déjà ouverte (Spotify, Deezer, navigateur) avec les commandes multimédias de Windows.
// Aucun compte, aucun mot de passe : c'est la même liaison que les touches lecture et pause du clavier.
class Lecteur
{
    class Etat { public string titre = "", artiste = "", source = "", service = ""; public bool joue; public object envoi; public string cle = ""; }

    readonly Action<object> envoyer;
    readonly object verrou = new object();
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    System.Threading.Timer minuteur;
    GlobalSystemMediaTransportControlsSessionManager gestion;
    GlobalSystemMediaTransportControlsSession session;
    string dernier, pochette, cleP = "", site = "", siteSource = "";
    int essais, occupe, pannes;
    volatile bool actif;

    public Lecteur(Action<object> e) { envoyer = e; }

    public void Regler(bool on)
    {
        actif = on; dernier = null; pochette = null; cleP = ""; pannes = 0;
        if (on && minuteur == null) minuteur = new System.Threading.Timer(x => Tour(), null, 100, 1000);
        if (!on && minuteur != null) { minuteur.Dispose(); minuteur = null; }
    }

    static T Attendre<T>(Windows.Foundation.IAsyncOperation<T> o)
    {
        var t = new TaskCompletionSource<T>();
        o.Completed = new Windows.Foundation.AsyncOperationCompletedHandler<T>((x, s) => { try { if (s == AsyncStatus.Completed) t.TrySetResult(x.GetResults()); else t.TrySetException(x.ErrorCode ?? new OperationCanceledException()); } catch (Exception e) { t.TrySetException(e); } });
        if (!t.Task.Wait(3000)) throw new TimeoutException();
        return t.Task.Result;
    }

    void Tour()
    {
        if (!actif || Interlocked.Exchange(ref occupe, 1) == 1) return;
        try
        {
            Etat e = Lire();
            string j = json.Serialize(e == null ? (object)"" : e.envoi);
            if (j != dernier) { dernier = j; envoyer(new { ev = "mus", m = e == null ? null : e.envoi }); }
            if (e != null) Image(e.cle); else cleP = "";
            pannes = 0;
        }
        catch (Exception)
        {
            // Windows trop ancien ou service occupé : on réessaie, puis on le dit une seule fois.
            gestion = null; session = null;
            if (++pannes == 5) { dernier = null; envoyer(new { ev = "mus", m = (object)null, non = true }); }
        }
        finally { Interlocked.Exchange(ref occupe, 0); }
    }

    static bool EnLecture(GlobalSystemMediaTransportControlsSession s) { return s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; }

    void Choisir()
    {
        if (gestion == null) gestion = Attendre(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
        GlobalSystemMediaTransportControlsSession garde = null, joue = null, une = null, courante = gestion.GetCurrentSession();
        string avant = session == null ? null : session.SourceAppUserModelId, actuel = courante == null ? null : courante.SourceAppUserModelId;
        foreach (var s in gestion.GetSessions())
        {
            if (une == null || s.SourceAppUserModelId == actuel) une = s;
            if (s.SourceAppUserModelId == avant) garde = s;
            if (EnLecture(s) && (joue == null || s.SourceAppUserModelId == actuel)) joue = s;
        }
        // Le morceau suivi reste affiché tant qu'il joue ; en pause, il laisse la place à celui qui joue.
        session = garde != null && EnLecture(garde) ? garde : joue ?? garde ?? une;
    }

    Etat Lire()
    {
        lock (verrou)
        {
            Choisir();
            if (session == null) return null;
            var p = Attendre(session.TryGetMediaPropertiesAsync());
            var i = session.GetPlaybackInfo();
            var l = session.GetTimelineProperties();
            var c = i.Controls;
            var e = new Etat { titre = Court(p.Title), artiste = Court(p.Artist), source = session.SourceAppUserModelId ?? "" };
            if (e.titre == "") return null;
            e.joue = i.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            e.cle = e.source + "\n" + e.titre + "\n" + e.artiste;
            e.service = Service(e);
            double debut = l.StartTime.TotalSeconds, duree = Math.Max(0, l.EndTime.TotalSeconds - debut);
            e.envoi = new
            {
                t = e.titre, r = e.artiste, s = e.service, on = e.joue, dur = Math.Round(duree, 1),
                pos = Math.Round(Math.Max(0, l.Position.TotalSeconds - debut), 1), at = l.LastUpdatedTime.Year < 2000 ? 0 : Math.Floor((l.LastUpdatedTime.UtcDateTime - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds),
                v = i.PlaybackRate ?? 1.0, next = c.IsNextEnabled, prev = c.IsPreviousEnabled, seek = c.IsPlaybackPositionEnabled && duree > 0,
                pp = c.IsPlayPauseToggleEnabled || c.IsPlayEnabled || c.IsPauseEnabled,
                sh = c.IsShuffleEnabled ? (object)(i.IsShuffleActive ?? false) : null,
                rp = c.IsRepeatEnabled ? (object)(int)(i.AutoRepeatMode ?? MediaPlaybackAutoRepeatMode.None) : null
            };
            return e;
        }
    }

    static string Court(string s) { s = (s ?? "").Trim(); return s.Length > 240 ? s.Substring(0, 240) : s; }

    // Un navigateur ne dit pas quel site joue : on le devine au titre de l'onglet affiché.
    string Service(Etat e)
    {
        if (e.source.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0) return "Spotify";
        if (e.source.IndexOf("deezer", StringComparison.OrdinalIgnoreCase) >= 0) return "Deezer";
        if (siteSource != e.source) { siteSource = e.source; site = ""; }
        bool x;
        foreach (var t in Veille.Navigateurs(null, out x))
        {
            if (t.IndexOf(e.titre, StringComparison.OrdinalIgnoreCase) < 0) continue;
            site = t.IndexOf("YouTube", StringComparison.OrdinalIgnoreCase) >= 0 ? "YouTube" : t.IndexOf("Deezer", StringComparison.OrdinalIgnoreCase) >= 0 ? "Deezer" : t.IndexOf("Spotify", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf(e.titre + " • ", StringComparison.OrdinalIgnoreCase) >= 0 ? "Spotify" : "";
            break;
        }
        return site;
    }

    // Pour le Journal : seulement un site de musique reconnu, et jamais si une fenêtre privée est ouverte.
    public string PourJournal(Veille v, out string par)
    {
        par = null;
        try
        {
            Etat e = Lire();
            if (e == null || !e.joue || e.service == "") return null;
            bool ok = true;
            if (e.source.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) < 0 && e.source.IndexOf("deezer", StringComparison.OrdinalIgnoreCase) < 0) Veille.Navigateurs(v, out ok);
            if (!ok) return null;
            par = e.artiste; return e.titre;
        }
        catch (Exception) { return null; }
    }

    // La pochette arrive parfois après le titre : on la relit quelques secondes.
    void Image(string cle)
    {
        if (cle != cleP) { cleP = cle; essais = 4; pochette = null; }
        if (essais-- <= 0) { essais = 0; return; }
        string d = "";
        try
        {
            IRandomAccessStreamReference im;
            lock (verrou) im = session == null ? null : Attendre(session.TryGetMediaPropertiesAsync()).Thumbnail;
            if (im != null)
                using (var f = Attendre(im.OpenReadAsync()))
                    if (f.Size > 0 && f.Size < 4000000)
                        using (var r = new DataReader(f.GetInputStreamAt(0)))
                        {
                            uint n = (uint)f.Size; var t = new TaskCompletionSource<uint>(); var op = r.LoadAsync(n);
                            op.Completed = (x, s) => { try { t.TrySetResult(x.GetResults()); } catch (Exception q) { t.TrySetException(q); } };
                            if (t.Task.Wait(3000)) { var o = new byte[t.Task.Result]; r.ReadBytes(o); string g = Genre(o); if (g != null) d = "data:image/" + g + ";base64," + Convert.ToBase64String(o); }
                        }
        }
        catch (Exception) { }
        if (d != pochette) { pochette = d; envoyer(new { ev = "musImg", d = d }); }
    }

    static string Genre(byte[] o)
    {
        if (o.Length < 12) return null;
        if (o[0] == 0xFF && o[1] == 0xD8) return "jpeg";
        if (o[0] == 0x89 && o[1] == 0x50) return "png";
        if (o[0] == 'R' && o[8] == 'W') return "webp";
        if (o[0] == 'B' && o[1] == 'M') return "bmp";
        return null;
    }

    public void Commander(string c, double v)
    {
        Task.Run(() =>
        {
            try
            {
                GlobalSystemMediaTransportControlsSession s = session;
                if (s == null) return;
                if (c == "play") Attendre(s.TryTogglePlayPauseAsync());
                else if (c == "next") Attendre(s.TrySkipNextAsync());
                else if (c == "prev") Attendre(s.TrySkipPreviousAsync());
                else if (c == "shuffle") Attendre(s.TryChangeShuffleActiveAsync(v == 1));
                else if (c == "repeat") Attendre(s.TryChangeAutoRepeatModeAsync((MediaPlaybackAutoRepeatMode)(int)v));
                else if (c == "seek") Attendre(s.TryChangePlaybackPositionAsync((long)((v + s.GetTimelineProperties().StartTime.TotalSeconds) * 10000000)));
                Thread.Sleep(250); dernier = null; Tour();
            }
            catch (Exception) { }
        });
    }

    // Ouvre l'application si elle est installée, sinon le site. Adresses fixes, seul le titre cherché change.
    public static void Ouvrir(string s, string q)
    {
        string e = Uri.EscapeDataString(q ?? ""), u;
        if (s == "Spotify") u = Installe("spotify") ? (e == "" ? "spotify:" : "spotify:search:" + e) : "https://open.spotify.com/" + (e == "" ? "" : "search/" + e);
        else if (s == "Deezer") u = e == "" && Installe("deezer") ? "deezer://" : "https://www.deezer.com/" + (e == "" ? "" : "search/" + e);
        else if (s == "YouTube") u = "https://www.youtube.com/" + (e == "" ? "" : "results?search_query=" + e);
        else throw new ArgumentException("Service inconnu.");
        Process.Start(new ProcessStartInfo(u) { UseShellExecute = true });
    }

    static bool Installe(string p) { using (var k = Registry.ClassesRoot.OpenSubKey(p + @"\shell\open\command")) return k != null; }
}
