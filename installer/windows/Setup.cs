using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;

internal static class Setup
{
    const string Product = "Half-Life Asset Manager (Modernized)";
    const string ProductId = "HLAM.Modernized.Qt6.x64";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + ProductId;
    const string ProgId = ProductId + ".Model";
    const string Association = @"Software\Classes\" + ProgId;
    const string Capabilities = @"Software\" + ProductId + @"\Capabilities";
    const string RegisteredApps = @"Software\RegisteredApplications";
    const string OpenWith = @"Software\Classes\.mdl\OpenWithProgids";
    const string Manifest = "HLAM-install-manifest.txt";

    [STAThread] static int Main(string[] args)
    {
        try {
#if UNINSTALLER
            if (args.Length == 2 && args[0] == "--remove") { Remove(args[1]); return 0; }
            Application.EnableVisualStyles();
            if (MessageBox.Show("Uninstall " + Product + "? Close Half-Life Asset Manager first. Your own files and preferences will be kept.", Product, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 0;
            string root = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string temp = Path.Combine(Path.GetTempPath(), "HLAM-uninstall-" + Guid.NewGuid().ToString("N") + ".exe");
            File.Copy(Assembly.GetExecutingAssembly().Location, temp);
            Process.Start(new ProcessStartInfo(temp, "--remove \"" + root + "\"") { UseShellExecute = false, CreateNoWindow = true });
            return 0;
#else
            if (args.Length == 1 && args[0] == "--verify") {
                using (var zip = Payload()) foreach (var entry in zip.Entries) using (var stream = entry.Open()) { stream.CopyTo(Stream.Null); }
                return 0;
            }
            if (args.Length == 2 && args[0] == "--extract-test") { Extract(args[1]); return 0; }
            if (!Environment.Is64BitOperatingSystem) throw new Exception("A 64-bit Windows installation is required.");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Wizard());
            return 0;
#endif
        } catch (Exception ex) {
            if (args.Length > 0 && args[0] != "--remove") { Console.Error.WriteLine(ex.ToString()); return 1; }
            MessageBox.Show(ex.Message, Product, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
    static void NotifyAssociationChanged() { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); }
    static string OpenCommand(string exe) { return "\"" + exe + "\" \"%1\""; }
    static void RegisterMdl(string exe) {
        using (var key = Registry.LocalMachine.CreateSubKey(Association)) {
            key.SetValue("", "Half-Life Studio Model");
            key.SetValue("FriendlyTypeName", "Half-Life Studio Model");
        }
        using (var key = Registry.LocalMachine.CreateSubKey(Association + @"\DefaultIcon")) key.SetValue("", "\"" + exe + "\",0");
        using (var key = Registry.LocalMachine.CreateSubKey(Association + @"\shell\open\command")) key.SetValue("", OpenCommand(exe));
        using (var key = Registry.LocalMachine.CreateSubKey(Association + @"\Application")) {
            key.SetValue("ApplicationName", Product);
            key.SetValue("ApplicationDescription", "View and edit GoldSource studio models.");
            key.SetValue("ApplicationIcon", "\"" + exe + "\",0");
        }
        using (var key = Registry.LocalMachine.CreateSubKey(OpenWith)) key.SetValue(ProgId, "", RegistryValueKind.String);
        using (var key = Registry.LocalMachine.CreateSubKey(Capabilities)) {
            key.SetValue("ApplicationName", Product);
            key.SetValue("ApplicationDescription", "View and edit GoldSource studio models.");
            key.SetValue("ApplicationIcon", "\"" + exe + "\",0");
        }
        using (var key = Registry.LocalMachine.CreateSubKey(Capabilities + @"\FileAssociations")) key.SetValue(".mdl", ProgId);
        using (var key = Registry.LocalMachine.CreateSubKey(RegisteredApps)) key.SetValue(Product, Capabilities);
        NotifyAssociationChanged();
    }
    static void UnregisterMdl(string exe) {
        bool own;
        using (var key = Registry.LocalMachine.OpenSubKey(Association + @"\shell\open\command"))
            own = key != null && String.Equals((string)key.GetValue("", ""), OpenCommand(exe), StringComparison.OrdinalIgnoreCase);
        if (!own) return;
        using (var key = Registry.LocalMachine.OpenSubKey(RegisteredApps, true))
            if (key != null && String.Equals((string)key.GetValue(Product, ""), Capabilities, StringComparison.OrdinalIgnoreCase)) key.DeleteValue(Product, false);
        using (var key = Registry.LocalMachine.OpenSubKey(OpenWith, true)) if (key != null) key.DeleteValue(ProgId, false);
        Registry.LocalMachine.DeleteSubKeyTree(Association, false);
        Registry.LocalMachine.DeleteSubKeyTree(Capabilities, false);
        NotifyAssociationChanged();
    }

    static string SafePath(string root, string relative) {
        root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string full = Path.GetFullPath(Path.Combine(root, relative));
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || full.Equals(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("Invalid package path.");
        string cursor = full;
        while (cursor.Length >= root.TrimEnd(Path.DirectorySeparatorChar).Length) {
            if ((Directory.Exists(cursor) || File.Exists(cursor)) && (File.GetAttributes(cursor) & FileAttributes.ReparsePoint) != 0) throw new IOException("Reparse points are not supported in the installation folder.");
            string parent = Path.GetDirectoryName(cursor); if (String.IsNullOrEmpty(parent) || parent == cursor) break; cursor = parent;
        }
        return full;
    }
    static string StartLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), Product + ".lnk"); } }
    static string DeskLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), Product + ".lnk"); } }
    static void Shortcut(string link, string exe) {
        if (File.Exists(link)) throw new IOException("A shortcut already exists: " + link);
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        dynamic shell = Activator.CreateInstance(t);
        dynamic s = shell.CreateShortcut(link);
        s.TargetPath = exe; s.WorkingDirectory = Path.GetDirectoryName(exe); s.IconLocation = exe + ",0"; s.Description = Product; s.Save();
    }
    static void DeleteShortcut(string link, string exe) {
        if (!File.Exists(link)) return;
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        dynamic shell = Activator.CreateInstance(t);
        dynamic s = shell.CreateShortcut(link);
        if (String.Equals((string)s.TargetPath, exe, StringComparison.OrdinalIgnoreCase)) File.Delete(link);
    }
    static void Remove(string root) {
        root = Path.GetFullPath(root);
        using (var key = Registry.LocalMachine.OpenSubKey(UninstallKey)) {
            if (key == null || !String.Equals((string)key.GetValue("InstallLocation", ""), root, StringComparison.OrdinalIgnoreCase))
                throw new IOException("The installation folder does not match the registered installation.");
        }
        var manifest = SafePath(root, Manifest);
        if (!File.Exists(manifest)) throw new IOException("Installation manifest not found.");
        var files = File.ReadAllLines(manifest);
        string exe = SafePath(root, "HLAM.exe");
        foreach (var process in Process.GetProcessesByName("HLAM")) { using (process) { string running = null; try { running = process.MainModule.FileName; } catch { } if (String.Equals(running, exe, StringComparison.OrdinalIgnoreCase)) throw new IOException("Close Half-Life Asset Manager before uninstalling."); } }
        var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Allow the original uninstaller process to exit before deleting it.
        System.Threading.Thread.Sleep(1200);
        foreach (string relative in files) {
            if (String.IsNullOrWhiteSpace(relative)) continue;
            string full = SafePath(root, relative);
            if (File.Exists(full)) File.Delete(full);
            string dir = Path.GetDirectoryName(full);
            while (!String.Equals(dir, root, StringComparison.OrdinalIgnoreCase)) { dirs.Add(dir); dir = Path.GetDirectoryName(dir); }
        }
        DeleteShortcut(StartLink, exe); DeleteShortcut(DeskLink, exe);
        UnregisterMdl(exe);
        Registry.LocalMachine.DeleteSubKeyTree(UninstallKey, false);
        File.Delete(manifest);
        var ordered = new List<string>(dirs); ordered.Sort((a,b) => b.Length.CompareTo(a.Length));
        foreach (string dir in ordered) if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
        if (Directory.Exists(root) && Directory.GetFileSystemEntries(root).Length == 0) Directory.Delete(root);
        MessageBox.Show("Uninstallation completed. User preferences and any added files were retained.", Product);
    }
#if !UNINSTALLER
    static ZipArchive Payload() { return new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("HLAM.Payload"), ZipArchiveMode.Read); }
    static string LicenseText() {
        using (var z = Payload()) using (var r = new StreamReader(z.GetEntry("LICENSE.md").Open())) return r.ReadToEnd();
    }
    static List<string> Extract(string root) {
        root = Path.GetFullPath(root);
        if (Directory.Exists(root) && Directory.GetFileSystemEntries(root).Length != 0) throw new IOException("Choose a new or empty installation directory.");
        if (File.Exists(root)) throw new IOException("The destination is a file.");
        Directory.CreateDirectory(root);
        var files = new List<string>();
        try {
            using (var zip = Payload()) foreach (var entry in zip.Entries) {
                if (String.IsNullOrEmpty(entry.Name)) continue;
                string target = SafePath(root, entry.FullName.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                files.Add(entry.FullName);
                using (var from = entry.Open()) using (var to = new FileStream(target, FileMode.CreateNew)) from.CopyTo(to);
            }
            File.WriteAllLines(SafePath(root, Manifest), files.ToArray());
            return files;
        } catch {
            foreach (string relative in files) { string target = SafePath(root, relative); if (File.Exists(target)) File.Delete(target); }
            throw;
        }
    }
    static void Install(string root, bool start, bool desktop, bool association) {
        root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
        using (var old = Registry.CurrentUser.OpenSubKey(UninstallKey)) if (old != null) throw new IOException("Uninstall the previous per-user Modernized installation before installing this build.");
        using (var old = Registry.LocalMachine.OpenSubKey(UninstallKey)) if (old != null) throw new IOException("Uninstall the existing Modernized installation before installing this build.");
        if (start && File.Exists(StartLink)) throw new IOException("A Start menu shortcut already exists.");
        if (desktop && File.Exists(DeskLink)) throw new IOException("A desktop shortcut already exists.");
        Extract(root);
        string exe = SafePath(root, "HLAM.exe");
        string uninstall = SafePath(root, "Uninstall.exe");
        // Register the uninstall entry immediately after extraction.
        using (var key = Registry.LocalMachine.CreateSubKey(UninstallKey)) {
            key.SetValue("DisplayName", Product); key.SetValue("DisplayVersion", "3.0.0"); key.SetValue("Publisher", "Unofficial modernization - upstream Sam Vanheer");
            key.SetValue("InstallLocation", root); key.SetValue("DisplayIcon", exe); key.SetValue("UninstallString", "\"" + uninstall + "\"");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord); key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        if (start) Shortcut(StartLink, exe);
        if (desktop) Shortcut(DeskLink, exe);
        if (association) RegisterMdl(exe);
    }
    sealed class Wizard : Form {
        int page = 0;
        readonly Panel body = new Panel();
        readonly Label heading = new Label();
        readonly Button back = new Button(), next = new Button(), cancel = new Button();
        readonly TextBox destination = new TextBox();
        readonly CheckBox license = new CheckBox(), start = new CheckBox(), desktop = new CheckBox(), association = new CheckBox();
        public Wizard() {
            Text = Product + " Setup"; ClientSize = new Size(620, 420); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);
            heading.Font = new Font("Segoe UI", 17F, FontStyle.Bold); heading.SetBounds(22, 17, 575, 35); Controls.Add(heading);
            body.SetBounds(22, 62, 575, 298); Controls.Add(body);
            back.Text = "< Back"; back.SetBounds(320, 372, 86, 30); back.Click += delegate { page--; Render(); }; Controls.Add(back);
            next.Text = "Next >"; next.SetBounds(412, 372, 86, 30); next.Click += delegate { Advance(); }; Controls.Add(next);
            cancel.Text = "Cancel"; cancel.SetBounds(504, 372, 86, 30); cancel.Click += delegate { Close(); }; Controls.Add(cancel);
            destination.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Half-Life Asset Manager Modernized");
            license.Text = "I accept the license agreement"; license.AutoSize = true; license.CheckedChanged += delegate { if(page == 1) next.Enabled = license.Checked; };
            start.Text = "Create a Start menu shortcut"; start.Checked = true; desktop.Text = "Create a desktop shortcut"; desktop.Checked = true; association.Text = "Register HLAM Modernized for .mdl files"; association.Checked = true;
            AcceptButton = next; CancelButton = cancel; Render();
        }
        void LabelAt(string t, int y, int height) { var l = new Label{ Text=t, AutoSize=false }; l.SetBounds(0,y,570,height); body.Controls.Add(l); }
        void Check(CheckBox c, int y) { c.SetBounds(0,y,570,25); body.Controls.Add(c); }
        void Render() {
            body.Controls.Clear(); back.Enabled = page > 0 && page < 4; next.Enabled = true; next.Text = page==3 ? "Install" : page==4 ? "Finish" : "Next >"; cancel.Enabled=page<4;
            if(page==0) { heading.Text="Welcome"; LabelAt("This wizard will install the Qt 6 x64 modernization of Half-Life Asset Manager.\r\n\r\nOriginal project: Sam Vanheer.\r\nUnofficial development build - 3.0.0 Alpha.\r\n\r\nThe installation is for all users and requires administrator approval.",0,205); }
            else if(page==1) { heading.Text="License agreement"; var text = new TextBox{Multiline=true, ReadOnly=true, ScrollBars=ScrollBars.Vertical, Text=LicenseText()}; text.SetBounds(0,0,570,240); body.Controls.Add(text); Check(license,252); next.Enabled=license.Checked; }
            else if(page==2) { heading.Text="Installation options"; LabelAt("Choose the installation folder:",0,23); destination.SetBounds(0,29,477,28); body.Controls.Add(destination); var browse=new Button{Text="Browse..."}; browse.SetBounds(483,27,85,29); browse.Click+=delegate {using(var f=new FolderBrowserDialog()){f.SelectedPath=destination.Text;if(f.ShowDialog()==DialogResult.OK)destination.Text=f.SelectedPath;}};body.Controls.Add(browse);Check(start,86);Check(desktop,120);Check(association,154);LabelAt("Choose a new or empty folder. Windows lets you select the default .mdl viewer after installation.",200,65); }
            else if(page==3) { heading.Text="Ready to install"; LabelAt("Install to:\r\n"+destination.Text+"\r\n\r\nClick Install to continue.",0,190); }
            else { heading.Text="Installation complete"; LabelAt("Half-Life Asset Manager has been installed. You can uninstall it from Windows Settings > Apps.\r\n\r\n" + (association.Checked ? "To open .mdl files by double-click, go to Settings > Apps > Default apps, search .mdl, and choose Half-Life Asset Manager (Modernized).\r\n\r\n" : "") + "Launch HLAM normally from the Start menu or desktop shortcut.",0,220); }
        }
        void Advance() {
            if(page==4){Close();return;}
            if(page==2){if(String.IsNullOrWhiteSpace(destination.Text)||!Path.IsPathRooted(destination.Text)){MessageBox.Show("Select an absolute installation path.");return;}destination.Text=Path.GetFullPath(destination.Text);}
            if(page==3){try{next.Enabled=false;back.Enabled=false;cancel.Enabled=false;UseWaitCursor=true;Install(destination.Text,start.Checked,desktop.Checked,association.Checked);page++;Render();}catch(Exception e){MessageBox.Show(e.Message+"\r\nIf files were extracted, check the Windows Apps list before retrying.",Product,MessageBoxButtons.OK,MessageBoxIcon.Error);Render();}finally{UseWaitCursor=false;}return;}
            page++;Render();
        }
    }
#endif
}
