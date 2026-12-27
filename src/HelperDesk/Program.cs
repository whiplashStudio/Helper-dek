using System.Diagnostics;
using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;

namespace HelperDesk;

internal static class Program
{
    public static string? StartupProject { get; private set; }

    [STAThread]
    static void Main(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("--load", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                StartupProject = args[++i];
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainWindow(StartupProject));
    }
}

sealed class Project
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
    public string Name { get; set; } = "Untitled Project";
    public string Description { get; set; } = "";
    public DateTime Created { get; set; } = DateTime.Now;
    [System.Text.Json.Serialization.JsonIgnore] public string PathOnDisk { get; set; } = "";
}

sealed class SoundReport
{
    public string Title { get; set; } = "";
    public DateTime Created { get; set; } = DateTime.Now;
    public string Notes { get; set; } = "";
    public string AudioFile { get; set; } = "";
}

sealed class MainWindow : Form
{
    readonly Color bg = Color.FromArgb(0, 0, 0);
    readonly Color panel = Color.FromArgb(0, 0, 0);
    readonly Color panel2 = Color.FromArgb(0, 0, 0);
    readonly Color line = Color.FromArgb(0, 105, 35);
    readonly Color fg = Color.FromArgb(0, 205, 65);
    readonly Color muted = Color.FromArgb(0, 105, 35);
    readonly Color amber = Color.FromArgb(80, 255, 115);
    readonly Color green = Color.FromArgb(0, 255, 70);
    const string BuildVersion = "2.1.0";
    readonly string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "H.E.L.P.E.R.", "DATA");
    readonly string projectsDir;
    readonly Panel content = new();
    readonly Label pageTitle = new();
    readonly Label activeLabel = new();
    Project? active;

    public MainWindow(string? startupProject = null)
    {
        projectsDir = Path.Combine(root, "PROJECTS");
        PreparePersistentStorage();
        Directory.CreateDirectory(projectsDir);
        Text = "H.E.L.P.E.R.  |  NIGHT SHIFT FACILITY CONTROL";
        MinimumSize = new Size(940, 620);
        Size = new Size(1180, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg;
        ForeColor = fg;
        Font = new Font("Consolas", 10F);
        BuildShell();
        if (!string.IsNullOrWhiteSpace(startupProject))
        {
            active = Projects().FirstOrDefault(p =>
                p.Name.Equals(startupProject, StringComparison.OrdinalIgnoreCase) ||
                p.Id.Equals(startupProject, StringComparison.OrdinalIgnoreCase));
            if (active != null) ShowWorkspace();
            else { ShowHome(); Shown += (_, _) => MessageBox.Show(this, "PROJECT NOT FOUND: " + startupProject, "H.E.L.P.E.R. LOAD ERROR", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
        else ShowHome();
    }

    void PreparePersistentStorage()
    {
        var oldRoot = Path.Combine(AppContext.BaseDirectory, "HELPER_DATA");
        if (!Directory.Exists(root) && Directory.Exists(oldRoot))
            CopyDirectory(oldRoot, root);

        Directory.CreateDirectory(Path.Combine(root, "BACKUPS"));
        var versionFile = Path.Combine(root, "installed-version.txt");
        var previousVersion = File.Exists(versionFile) ? File.ReadAllText(versionFile).Trim() : "";
        if (!string.IsNullOrWhiteSpace(previousVersion) && previousVersion != BuildVersion)
        {
            var source = Path.Combine(root, "PROJECTS");
            if (Directory.Exists(source) && Directory.EnumerateFileSystemEntries(source).Any())
            {
                var backup = Path.Combine(root, "BACKUPS", "BEFORE_" + BuildVersion + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                CopyDirectory(source, Path.Combine(backup, "PROJECTS"));
            }
        }
        File.WriteAllText(versionFile, BuildVersion);
    }

    static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (var directory in Directory.GetDirectories(source))
            CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
    }

    void BuildShell()
    {
        // Use a real grid for the shell. Docking three sibling panels caused
        // the fill panel to extend underneath the sidebar on some Windows layouts.
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = bg,
            ColumnCount = 2,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var top = new Panel { Dock = DockStyle.Fill, BackColor = bg, Margin = Padding.Empty };
        var brand = new Label { Text = "H.E.L.P.E.R.", ForeColor = amber, Font = new Font("Consolas", 14, FontStyle.Bold), AutoSize = true, Location = new Point(20, 10) };
        var sub = new Label { Text = " / NIGHT SHIFT FACILITY CONTROL", ForeColor = fg, AutoSize = true, Location = new Point(145, 16) };
        activeLabel.Text = "NODE: LOCAL ARCHIVE     STATUS: ONLINE";
        activeLabel.ForeColor = green;
        activeLabel.AutoSize = true;
        top.Controls.AddRange(new Control[] {
            brand, sub, activeLabel,
            new Label { Text = new string('═', 105), ForeColor = amber, AutoSize = true, Location = new Point(20, 42) },
            new Label { Text = "SECURITY LEVEL: INTERNAL     SHIFT: NIGHT     TERMINAL: 01", ForeColor = fg, AutoSize = true, Location = new Point(20, 58) }
        });
        top.Resize += (_, _) => activeLabel.Location = new Point(Math.Max(360, top.ClientSize.Width - activeLabel.Width - 22), 22);

        var side = new Panel { Dock = DockStyle.Fill, BackColor = bg, Padding = new Padding(12, 18, 12, 12), Margin = Padding.Empty };
        side.Controls.Add(new Label { Text = "CONTROL MODULES", ForeColor = muted, AutoSize = true, Location = new Point(15, 18) });
        AddNav(side, "OVERVIEW", 58, ShowHome);
        AddNav(side, "PROJECT DIRECTORY", 104, ShowProjects);
        AddNav(side, "LOG DATABASE", 150, () => RequireProject(ShowLogs));
        AddNav(side, "SOUND REPORTS", 196, () => RequireProject(ShowSounds));
        AddNav(side, "BLUEPRINT ARCHIVE", 242, () => RequireProject(() => ShowMedia("blueprints")));
        AddNav(side, "IMAGE ARCHIVE", 288, () => RequireProject(() => ShowMedia("images")));
        AddNav(side, "PROJECT SETTINGS", 334, () => RequireProject(ShowSettings));
        side.Controls.Add(new Label { Text = "H.E.L.P.E.R. DESK\nBUILD 2.0.0\nLOCAL STORAGE", ForeColor = muted, AutoSize = true, Location = new Point(15, 520) });

        content.Dock = DockStyle.Fill;
        content.Padding = new Padding(28, 24, 28, 24);
        content.BackColor = bg;
        content.Margin = Padding.Empty;

        shell.Controls.Add(top, 0, 0);
        shell.SetColumnSpan(top, 2);
        shell.Controls.Add(side, 0, 1);
        shell.Controls.Add(content, 1, 1);
        Controls.Add(shell);
    }

    void AddNav(Panel side, string text, int y, Action action)
    {
        var b = new Button { Text = "│ > " + text, Location = new Point(8, y), Size = new Size(196, 30), FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, BackColor = bg, ForeColor = fg, Font = new Font("Consolas", 9.5F) };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 30, 8);
        b.Click += (_, _) => action();
        side.Controls.Add(b);
    }

    void Page(string title, string? subtitle = null)
    {
        content.Controls.Clear();
        pageTitle.Text = title.ToUpperInvariant();
        pageTitle.ForeColor = fg;
        pageTitle.Font = new Font("Consolas", 12, FontStyle.Bold);
        pageTitle.AutoSize = true;
        pageTitle.Location = new Point(28, 20);
        content.Controls.Add(pageTitle);
        content.Controls.Add(new Panel { BackColor = line, Location = new Point(28, 58), Height = 1, Width = Math.Max(300, content.ClientSize.Width - 56), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right });
        if (!string.IsNullOrWhiteSpace(subtitle))
            content.Controls.Add(new Label { Text = subtitle, ForeColor = muted, AutoSize = true, Location = new Point(30, 72) });
        activeLabel.Text = active == null ? "NODE: LOCAL ARCHIVE     STATUS: ONLINE" : "ACTIVE PROJECT: " + active.Name.ToUpperInvariant() + "     STATUS: ONLINE";
    }

    Button ActionButton(string text, int x, int y, Action action, int width = 180)
    {
        var b = new Button { Text = "│ " + text + " │", Location = new Point(x, y), Size = new Size(width, 30), FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = fg, Font = new Font("Consolas", 9.5F), TextAlign = ContentAlignment.MiddleLeft };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 30, 8);
        b.Click += (_, _) => action();
        content.Controls.Add(b);
        return b;
    }

    void TextLabel(string text, int x, int y, Color? color = null, int width = 700)
        => content.Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = false, Width = width, Height = 28, ForeColor = color ?? fg, Font = new Font("Consolas", 10) });

    void ShowHome()
    {
        active = null;
        Page("Main control", "FACILITY ARCHIVE SYSTEM  /  LOCAL NODE");
        TextLabel("╔═ FACILITY STATUS ═══════════════════════════════════════════╗", 30, 120, amber, 620);
        TextLabel("║ LOCATION            : UNKNOWN FACILITY", 30, 150, fg, 620);
        TextLabel("║ SECURITY NETWORK    : CONNECTED", 30, 172, fg, 620);
        TextLabel("║ NIGHT SHIFT STATUS  : ACTIVE", 30, 194, green, 620);
        TextLabel("║ ARCHIVED PROJECTS   : " + Projects().Count.ToString("000"), 30, 216, fg, 620);
        TextLabel("╚═════════════════════════════════════════════════════════════╝", 30, 240, amber, 620);
        TextLabel("╔═ OPERATOR ACCESS ═══════════════════════════════════════════╗", 30, 285, amber, 620);
        TextLabel("║ [01] PROJECT DIRECTORY", 30, 315, fg, 620);
        TextLabel("║ [02] SYSTEM DIAGNOSTICS", 30, 337, fg, 620);
        TextLabel("╚═════════════════════════════════════════════════════════════╝", 30, 361, amber, 620);
        ActionButton("ACCESS PROJECT DIRECTORY", 30, 400, ShowProjects, 260);
        ActionButton("RUN SYSTEM DIAGNOSTICS", 305, 400, ShowSystem, 260);
        TextLabel("WARNING: UNAUTHORISED ACCESS WILL BE LOGGED_", 30, 460, amber);
    }

    List<Project> Projects()
    {
        var list = new List<Project>();
        foreach (var dir in Directory.GetDirectories(projectsDir))
        {
            try
            {
                var file = Path.Combine(dir, "project.json");
                if (!File.Exists(file)) continue;
                var p = JsonSerializer.Deserialize<Project>(File.ReadAllText(file), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (p != null) { p.PathOnDisk = dir; list.Add(p); }
            }
            catch { }
        }
        return list.OrderBy(p => p.Name).ToList();
    }

    void SaveProject(Project p)
        => File.WriteAllText(Path.Combine(p.PathOnDisk, "project.json"), JsonSerializer.Serialize(p, new JsonSerializerOptions { WriteIndented = true }));

    void EnsureFolders(Project p)
    {
        foreach (var name in new[] { "logs", "sound_reports", "blueprints", "images" })
            Directory.CreateDirectory(Path.Combine(p.PathOnDisk, name));
    }

    void ShowProjects()
    {
        active = null;
        Page("Project directory", "REGISTERED FACILITY PROJECTS");
        ActionButton("+ NEW PROJECT", 30, 112, CreateProject, 180);
        var projects = Projects();
        var list = new ListBox { Location = new Point(30, 165), Size = new Size(Math.Max(400, content.ClientSize.Width - 65), Math.Max(220, content.ClientSize.Height - 205)), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, BackColor = bg, ForeColor = fg, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 11) };
        foreach (var p in projects) list.Items.Add(p.Name + "     //     " + p.Description);
        list.DoubleClick += (_, _) => { if (list.SelectedIndex >= 0) { active = projects[list.SelectedIndex]; ShowWorkspace(); } };
        content.Controls.Add(list);
        TextLabel("DOUBLE CLICK A PROJECT TO OPEN ITS WORKSPACE", 30, content.ClientSize.Height - 26, muted);
    }

    void CreateProject()
    {
        var name = AskText("PROJECT REGISTRATION", "PROJECT NAME");
        if (string.IsNullOrWhiteSpace(name)) return;
        var desc = AskText("PROJECT REGISTRATION", "DESCRIPTION (OPTIONAL)") ?? "";
        var p = new Project { Name = name.Trim(), Description = desc.Trim(), Created = DateTime.Now };
        p.PathOnDisk = Path.Combine(projectsDir, SafeName(p.Name) + "_" + p.Id);
        EnsureFolders(p); SaveProject(p); active = p; ShowWorkspace();
    }

    void ShowWorkspace()
    {
        if (active == null) return;
        Page("Project workspace", "PROJECT ID: " + active.Id);
        TextLabel("ARCHIVE INDEX", 30, 120, green);
        var folders = new[] { "logs", "sound_reports", "blueprints", "images" };
        int y = 165;
        foreach (var folder in folders)
        {
            var count = Directory.Exists(Path.Combine(active.PathOnDisk, folder)) ? Directory.GetFiles(Path.Combine(active.PathOnDisk, folder)).Length : 0;
            TextLabel(folder.Replace('_', ' ').ToUpperInvariant().PadRight(22) + count.ToString("000"), 35, y, fg, 360);
            y += 34;
        }
        ActionButton("OPEN LOG DATABASE", 430, 155, ShowLogs, 220);
        ActionButton("OPEN SOUND REPORTS", 430, 202, ShowSounds, 220);
        ActionButton("OPEN BLUEPRINTS", 430, 249, () => ShowMedia("blueprints"), 220);
        ActionButton("OPEN IMAGE ARCHIVE", 430, 296, () => ShowMedia("images"), 220);
        ActionButton("PROJECT SETTINGS", 430, 343, ShowSettings, 220);
        ActionButton("BACK TO DIRECTORY", 30, 390, ShowProjects, 220);
    }

    void RequireProject(Action action)
    {
        if (active == null) { MessageBox.Show(this, "Select a project from the Project Directory first.", "NO ACTIVE PROJECT", MessageBoxButtons.OK, MessageBoxIcon.Information); ShowProjects(); return; }
        action();
    }

    string Folder(string name)
    {
        if (active == null) return root;
        var p = Path.Combine(active.PathOnDisk, name);
        Directory.CreateDirectory(p);
        return p;
    }

    ListBox MakeList(int x, int y)
    {
        var list = new ListBox { Location = new Point(x, y), Size = new Size(Math.Max(400, content.ClientSize.Width - 65), Math.Max(180, content.ClientSize.Height - y - 105)), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, BackColor = bg, ForeColor = fg, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 10) };
        content.Controls.Add(list);
        return list;
    }

    void ShowLogs()
    {
        if (active == null) return;
        Page("Log database", "CREATE / SEARCH / EDIT / VIEW / DELETE RECORDS");
        ActionButton("+ NEW LOG", 30, 112, CreateLog, 140);
        var search = new TextBox { Location = new Point(185, 116), Width = 260, BackColor = bg, ForeColor = fg, BorderStyle = BorderStyle.FixedSingle, Font = Font };
        content.Controls.Add(search);
        var list = MakeList(30, 165);
        void Reload() {
            list.Items.Clear();
            foreach (var file in Directory.GetFiles(Folder("logs"), "*.txt").Select(f => new FileInfo(f)).OrderByDescending(f => f.LastWriteTime))
                if (string.IsNullOrWhiteSpace(search.Text) || File.ReadAllText(file.FullName).Contains(search.Text, StringComparison.OrdinalIgnoreCase) || file.Name.Contains(search.Text, StringComparison.OrdinalIgnoreCase)) list.Items.Add(file);
        }
        ActionButton("SEARCH", 455, 112, Reload, 100);
        Reload();
        list.DoubleClick += (_, _) => { if (list.SelectedItem is FileInfo f) ViewLog(f); };
        ActionButton("OPEN / EDIT SELECTED", 30, content.ClientSize.Height - 68, () => { if (list.SelectedItem is FileInfo f) EditLog(f); }, 220);
        ActionButton("DELETE SELECTED", 265, content.ClientSize.Height - 68, () => { if (list.SelectedItem is FileInfo f && Confirm("DELETE THIS LOG RECORD?")) { f.Delete(); Reload(); } }, 180);
    }

    void CreateLog()
    {
        var title = AskText("NEW LOG RECORD", "TITLE");
        if (string.IsNullOrWhiteSpace(title)) return;
        var body = AskMultiline("NEW LOG RECORD", "ENTER LOG CONTENT");
        if (body == null) return;
        var path = Path.Combine(Folder("logs"), DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + SafeName(title) + ".txt");
        File.WriteAllText(path, "H.E.L.P.E.R. / PROJECT LOG\r\nTITLE: " + title + "\r\nCREATED: " + DateTime.Now + "\r\n" + new string('─', 60) + "\r\n" + body);
        ShowLogs();
    }

    void ViewLog(FileInfo file) => ShowTextWindow("LOG RECORD // " + file.Name, File.ReadAllText(file.FullName), false, null);

    void EditLog(FileInfo file)
    {
        var edited = AskMultiline("EDIT LOG // " + file.Name, "UPDATE RECORD CONTENT", File.ReadAllText(file.FullName));
        if (edited != null) { File.WriteAllText(file.FullName, edited); ShowLogs(); }
    }

    void ShowSounds()
    {
        if (active == null) return;
        Page("Sound reports", "ACOUSTIC EVENT RECORDS / ATTACHED AUDIO");
        ActionButton("+ NEW REPORT", 30, 112, CreateSound, 160);
        var list = MakeList(30, 165);
        LoadJsonList(list, "sound_reports");
        list.DoubleClick += (_, _) => { if (list.SelectedItem is FileInfo f) OpenSound(f); };
        ActionButton("OPEN SELECTED", 30, content.ClientSize.Height - 68, () => { if (list.SelectedItem is FileInfo f) OpenSound(f); }, 170);
        ActionButton("DELETE SELECTED", 215, content.ClientSize.Height - 68, () => { if (list.SelectedItem is FileInfo f && Confirm("DELETE THIS SOUND REPORT?")) { f.Delete(); ShowSounds(); } }, 180);
    }

    void LoadJsonList(ListBox list, string folder)
    {
        list.Items.Clear();
        foreach (var f in Directory.GetFiles(Folder(folder), "*.json").Select(x => new FileInfo(x)).OrderByDescending(x => x.LastWriteTime)) list.Items.Add(f);
    }

    void CreateSound()
    {
        var title = AskText("NEW SOUND REPORT", "REPORT TITLE");
        if (string.IsNullOrWhiteSpace(title)) return;
        var notes = AskMultiline("NEW SOUND REPORT", "OBSERVATIONS / NOTES");
        if (notes == null) return;
        string audio = "";
        using (var d = new OpenFileDialog { Title = "ATTACH AUDIO FILE", Filter = "Audio files|*.wav;*.mp3;*.m4a;*.ogg;*.flac;*.wma|All files|*.*" })
            if (d.ShowDialog(this) == DialogResult.OK) { audio = Path.GetFileName(d.FileName); var dest = Path.Combine(Folder("sound_reports"), audio); if (File.Exists(dest)) dest = Path.Combine(Folder("sound_reports"), Guid.NewGuid().ToString("N") + Path.GetExtension(audio)); File.Copy(d.FileName, dest); audio = Path.GetFileName(dest); }
        var r = new SoundReport { Title = title, Notes = notes, AudioFile = audio };
        File.WriteAllText(Path.Combine(Folder("sound_reports"), DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + SafeName(title) + ".json"), JsonSerializer.Serialize(r, new JsonSerializerOptions { WriteIndented = true }));
        ShowSounds();
    }

    void OpenSound(FileInfo f)
    {
        var r = JsonSerializer.Deserialize<SoundReport>(File.ReadAllText(f.FullName));
        if (r == null) return;
        var audio = string.IsNullOrWhiteSpace(r.AudioFile) ? null : Path.Combine(Folder("sound_reports"), r.AudioFile);
        var msg = r.Title + "\r\nCREATED: " + r.Created + "\r\n\r\n" + r.Notes + (audio == null ? "\r\n\r\nNO AUDIO ATTACHED" : "\r\n\r\nATTACHED AUDIO: " + r.AudioFile);
        ShowTextWindow("SOUND REPORT", msg, true, audio);
    }

    void ShowMedia(string folder)
    {
        if (active == null) return;
        Page(folder == "blueprints" ? "Blueprint archive" : "Image archive", "LOCAL FILE REGISTER / IMPORT / VIEW / DELETE");
        ActionButton("+ IMPORT FILE", 30, 112, () => ImportMedia(folder), 160);
        var list = MakeList(30, 165);
        void Reload() { list.Items.Clear(); foreach (var f in Directory.GetFiles(Folder(folder)).Select(x => new FileInfo(x)).OrderBy(x => x.Name)) list.Items.Add(f); }
        Reload();
        list.DoubleClick += (_, _) => { if (list.SelectedItem is FileInfo f) OpenMedia(f); };
        ActionButton("VIEW SELECTED", 30, content.ClientSize.Height - 68, () => { if (list.SelectedItem is FileInfo f) OpenMedia(f); }, 170);
        ActionButton("DELETE SELECTED", 215, content.ClientSize.Height - 68, () => { if (list.SelectedItem is FileInfo f && Confirm("PERMANENTLY DELETE THIS FILE?")) { f.Delete(); Reload(); } }, 190);
    }

    void ImportMedia(string folder)
    {
        using var d = new OpenFileDialog { Title = "IMPORT " + folder.ToUpperInvariant(), Filter = "All files|*.*" };
        if (d.ShowDialog(this) == DialogResult.OK)
        {
            var dest = Path.Combine(Folder(folder), Path.GetFileName(d.FileName));
            if (File.Exists(dest)) dest = Path.Combine(Folder(folder), Path.GetFileNameWithoutExtension(dest) + "_" + DateTime.Now.ToString("HHmmss") + Path.GetExtension(dest));
            File.Copy(d.FileName, dest);
            ShowMedia(folder);
        }
    }

    void OpenMedia(FileInfo f)
    {
        if (new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif" }.Contains(f.Extension.ToLowerInvariant()))
        {
            var view = new Form { Text = "ARCHIVE VIEWER  //  " + f.Name, BackColor = bg, ForeColor = fg, Size = new Size(1000, 760), StartPosition = FormStartPosition.CenterParent };
            var picture = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = bg };
            using var stream = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var img = Image.FromStream(stream);
            picture.Image = new Bitmap(img);
            view.Controls.Add(picture);
            view.FormClosed += (_, _) => picture.Image?.Dispose();
            view.ShowDialog(this);
        }
        else Process.Start(new ProcessStartInfo(f.FullName) { UseShellExecute = true });
    }

    void ShowSettings()
    {
        if (active == null) return;
        Page("Project settings", "PROJECT METADATA / STORAGE MANAGEMENT");
        TextLabel("PROJECT NAME", 30, 120, muted);
        TextLabel(active.Name, 30, 150, amber);
        TextLabel("DESCRIPTION", 30, 205, muted);
        TextLabel(active.Description, 30, 235, fg);
        TextLabel("CREATED: " + active.Created, 30, 290, muted);
        TextLabel("STORAGE: " + active.PathOnDisk, 30, 325, muted, content.ClientSize.Width - 70);
        ActionButton("RENAME PROJECT", 30, 390, () => { var n = AskText("RENAME PROJECT", "NEW PROJECT NAME", active.Name); if (!string.IsNullOrWhiteSpace(n)) { active.Name = n; SaveProject(active); ShowSettings(); } }, 190);
        ActionButton("EDIT DESCRIPTION", 235, 390, () => { active.Description = AskText("EDIT DESCRIPTION", "DESCRIPTION", active.Description) ?? ""; SaveProject(active); ShowSettings(); }, 190);
        ActionButton("DELETE PROJECT", 440, 390, () => { if (Confirm("DELETE THIS PROJECT AND ALL ITS ARCHIVES?")) { Directory.Delete(active.PathOnDisk, true); active = null; ShowProjects(); } }, 180);
    }

    void ShowSystem()
    {
        Page("System information", "LOCAL NODE DIAGNOSTICS");
        TextLabel("APPLICATION      : H.E.L.P.E.R. DESK", 30, 125);
        TextLabel("VERSION          : " + BuildVersion, 30, 160);
        TextLabel(".NET RUNTIME     : " + Environment.Version, 30, 195);
        TextLabel("OPERATING SYSTEM : " + Environment.OSVersion, 30, 230);
        TextLabel("PROJECTS         : " + Projects().Count, 30, 265);
        TextLabel("DATA STORE       : " + root, 30, 300, muted, content.ClientSize.Width - 60);
        TextLabel("VERSION BACKUPS  : " + Path.Combine(root, "BACKUPS"), 30, 335, muted, content.ClientSize.Width - 60);
        TextLabel("CMD LOAD         : HELPER load \"PROJECT NAME\"", 30, 370, amber, content.ClientSize.Width - 60);
    }

    void ShowTextWindow(string title, string text, bool canPlay, string? audioPath)
    {
        var w = new Form { Text = title, BackColor = bg, ForeColor = fg, Size = new Size(760, 600), StartPosition = FormStartPosition.CenterParent, Font = Font };
        var box = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BackColor = panel, ForeColor = fg, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 10), Text = text };
        w.Controls.Add(box);
        if (canPlay && audioPath != null && File.Exists(audioPath))
        {
            var b = new Button { Text = "PLAY ATTACHED AUDIO", Dock = DockStyle.Bottom, Height = 42, BackColor = bg, ForeColor = fg, FlatStyle = FlatStyle.Flat };
            b.Click += (_, _) => Process.Start(new ProcessStartInfo(audioPath) { UseShellExecute = true });
            w.Controls.Add(b);
        }
        w.ShowDialog(this);
    }

    string? AskText(string title, string label, string? initial = null)
    {
        using var f = new Form { Text = title, Size = new Size(520, 190), BackColor = bg, ForeColor = fg, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var l = new Label { Text = label, ForeColor = muted, Location = new Point(18, 18), AutoSize = true };
        var t = new TextBox { Text = initial ?? "", Location = new Point(18, 48), Width = 465, BackColor = bg, ForeColor = fg, BorderStyle = BorderStyle.FixedSingle };
        var ok = new Button { Text = "CONFIRM", DialogResult = DialogResult.OK, Location = new Point(290, 92), Width = 90, BackColor = panel2, ForeColor = fg, FlatStyle = FlatStyle.Flat };
        var cancel = new Button { Text = "CANCEL", DialogResult = DialogResult.Cancel, Location = new Point(390, 92), Width = 90, BackColor = panel2, ForeColor = fg, FlatStyle = FlatStyle.Flat };
        f.Controls.AddRange(new Control[] { l, t, ok, cancel }); f.AcceptButton = ok; f.CancelButton = cancel;
        return f.ShowDialog(this) == DialogResult.OK ? t.Text : null;
    }

    string? AskMultiline(string title, string label, string? initial = null)
    {
        using var f = new Form { Text = title, Size = new Size(700, 520), BackColor = bg, ForeColor = fg, StartPosition = FormStartPosition.CenterParent };
        var l = new Label { Text = label, ForeColor = muted, Location = new Point(18, 18), AutoSize = true };
        var t = new TextBox { Text = initial ?? "", Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, Location = new Point(18, 48), Size = new Size(645, 365), BackColor = panel, ForeColor = fg, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 10), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        var ok = new Button { Text = "SAVE RECORD", DialogResult = DialogResult.OK, Location = new Point(465, 425), Width = 95, BackColor = panel2, ForeColor = fg, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        var cancel = new Button { Text = "CANCEL", DialogResult = DialogResult.Cancel, Location = new Point(565, 425), Width = 95, BackColor = panel2, ForeColor = fg, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        f.Controls.AddRange(new Control[] { l, t, ok, cancel }); f.AcceptButton = ok; f.CancelButton = cancel;
        return f.ShowDialog(this) == DialogResult.OK ? t.Text : null;
    }

    bool Confirm(string message) => MessageBox.Show(this, message, "H.E.L.P.E.R. CONFIRMATION", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
    static string SafeName(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Trim().Trim('.'); }
}