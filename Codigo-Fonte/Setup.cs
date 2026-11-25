using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Instalador do " + RotaSave.Brand.Name)]
[assembly: AssemblyProduct(RotaSave.Brand.Name)]
[assembly: AssemblyVersion(RotaSave.Brand.AssemblyVersion)]
[assembly: AssemblyFileVersion(RotaSave.Brand.AssemblyVersion)]

namespace RotaSave
{
    internal static class Setup
    {
        private const string Name = Brand.Name;
        private const string Version = Brand.Version;
        // Keep the installation identity so the existing beta can update in place.
        private const string InstalledExecutable = "RotaSave";
        private const string RegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\RotaSave";
        private static readonly string InstallFolder =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", InstalledExecutable);
        private static readonly string AppPath = Path.Combine(InstallFolder, "RotaSave.exe");
        private static readonly string Uninstaller = Path.Combine(InstallFolder, "RotaSaveSetup.exe");
        private static readonly string Shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk");

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                if (args.Length == 2 && args[0] == "--verify-package")
                {
                    ExtractApp(args[1]);
                    return 0;
                }
                if (args.Length == 2 && args[0] == "--remove-after")
                {
                    int pid = int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture);
                    try
                    {
                        using (var parent = Process.GetProcessById(pid))
                            if (!parent.WaitForExit(10000)) throw new IOException("O desinstalador continua aberto.");
                    }
                    catch (ArgumentException) { }
                    Remove();
                    MessageBox.Show(Name + " desinstalado. Seus saves e backups continuam nas pastas do jogo.",
                        Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                if (args.Length == 1 && args[0] == "--uninstall")
                {
                    if (MessageBox.Show("Desinstalar o " + Name + "?", Name, MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                        return 0;
                    StartRemoval();
                    return 0;
                }

                bool exists = File.Exists(AppPath);
                string question = (exists ? "Atualizar para " : "Instalar o ") + Name + " " + Version + " nesta conta do Windows?";
                if (MessageBox.Show(question, "Instalador do " + Name, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                    return 0;

                Install();
                if (MessageBox.Show("Instalação concluída. Abrir o " + Name + " agora?", Name,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    Process.Start(new ProcessStartInfo(AppPath) { WorkingDirectory = InstallFolder, UseShellExecute = true });
                return 0;
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, Name + " · instalação", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static void Install()
        {
            WithSetupLock(delegate {
                EnsureEditorClosed();
                Directory.CreateDirectory(InstallFolder);
                if (!String.Equals(Application.ExecutablePath, Uninstaller, StringComparison.OrdinalIgnoreCase))
                    WriteFile(Uninstaller, target => {
                        using (var input = File.OpenRead(Application.ExecutablePath))
                        using (var output = new FileStream(target, FileMode.CreateNew))
                            input.CopyTo(output);
                    });
                ExtractApp(AppPath);
                CreateShortcut();
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
                {
                    key.SetValue("DisplayName", Name);
                    key.SetValue("DisplayVersion", Version);
                    key.SetValue("DisplayIcon", AppPath);
                    key.SetValue("InstallLocation", InstallFolder);
                    key.SetValue("UninstallString", "\"" + Uninstaller + "\" --uninstall");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            });
        }

        private static void ExtractApp(string path)
        {
            WriteFile(path, target => {
                using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("RotaSave.Payload"))
                {
                    if (resource == null || resource.Length == 0)
                        throw new InvalidDataException("O instalador está incompleto.");
                    using (var output = new FileStream(target, FileMode.CreateNew))
                        resource.CopyTo(output);
                }
            });
        }

        private static void WriteFile(string path, Action<string> write)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                write(temporary);
                if (!File.Exists(path))
                {
                    File.Move(temporary, path);
                    return;
                }

                FileAttributes attributes = File.GetAttributes(path);
                bool readOnly = (attributes & FileAttributes.ReadOnly) != 0;
                if (readOnly) File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
                try
                {
                    File.Replace(temporary, path, null);
                }
                catch
                {
                    if (readOnly && File.Exists(path)) File.SetAttributes(path, attributes);
                    throw;
                }
            }
            catch (UnauthorizedAccessException error)
            {
                throw new IOException("O Windows negou acesso ao atualizar " + Path.GetFileName(path) +
                    " na pasta " + Path.GetDirectoryName(path) + ".", error);
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    try { File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static void CreateShortcut()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Shortcut));
            Type shellType = Type.GetTypeFromProgID("WScript.Shell", true);
            dynamic shell = Activator.CreateInstance(shellType);
            dynamic link = shell.CreateShortcut(Shortcut);
            link.TargetPath = AppPath;
            link.WorkingDirectory = InstallFolder;
            link.Description = "Editor de saves do Euro Truck Simulator 2";
            link.IconLocation = AppPath + ",0";
            link.Save();
            string previous = Path.Combine(Path.GetDirectoryName(Shortcut), InstalledExecutable + ".lnk");
            if (File.Exists(previous))
            {
                dynamic previousLink = shell.CreateShortcut(previous);
                if (String.Equals((string)previousLink.TargetPath, AppPath, StringComparison.OrdinalIgnoreCase))
                    File.Delete(previous);
            }
        }

        private static void StartRemoval()
        {
            EnsureEditorClosed();
            string path = Path.Combine(Path.GetTempPath(), "RotaSaveRemoval-" + Guid.NewGuid().ToString("N") + ".exe");
            File.Copy(Application.ExecutablePath, path);
            using (Process current = Process.GetCurrentProcess())
                Process.Start(new ProcessStartInfo(path, "--remove-after " + current.Id) { UseShellExecute = false });
        }

        private static void Remove()
        {
            WithSetupLock(delegate {
                EnsureEditorClosed();
                if (File.Exists(AppPath)) File.Delete(AppPath);
                if (File.Exists(Uninstaller)) File.Delete(Uninstaller);
                if (File.Exists(Shortcut)) File.Delete(Shortcut);
                Registry.CurrentUser.DeleteSubKeyTree(RegistryPath, false);
                if (Directory.Exists(InstallFolder) && Directory.GetFileSystemEntries(InstallFolder).Length == 0)
                    Directory.Delete(InstallFolder);
            });
        }

        private static void EnsureEditorClosed()
        {
            foreach (string executable in new[] { InstalledExecutable, Brand.Executable })
            {
                Process[] editors = Process.GetProcessesByName(executable);
                foreach (Process editor in editors) editor.Dispose();
                if (editors.Length != 0) throw new IOException("Feche o " + Name + " para continuar.");
            }
        }

        private static void WithSetupLock(Action action)
        {
            using (var mutex = new Mutex(false, @"Local\RotaSave.Setup"))
            {
                bool acquired = false;
                try
                {
                    try { acquired = mutex.WaitOne(0); }
                    catch (AbandonedMutexException) { acquired = true; }
                    if (!acquired) throw new IOException("Já há outra operação do instalador em andamento.");
                    action();
                }
                finally { if (acquired) mutex.ReleaseMutex(); }
            }
        }
    }
}
