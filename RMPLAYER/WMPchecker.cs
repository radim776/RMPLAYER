using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RMPLAYER
{
    public static class WMPchecker
    {
        private const string ProgId = "WMPlayer.OCX";
        private const string Clsid = "{6BF52A52-394A-11D3-B153-00C04F79FAA6}";


        public static bool IsWmpRegistered()
        {
            try
            {
                Type t = Type.GetTypeFromProgID(ProgId);
                if (t != null)
                    return true;

                using (RegistryKey key = Registry.ClassesRoot.OpenSubKey(@"CLSID\" + Clsid))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsWmpAccessible(out string error)
        {
            error = null;
            object instance = null;
            try
            {
                Type t = Type.GetTypeFromProgID(ProgId);
                if (t == null)
                {
                    error = "WMPlayer.OCX is not registered.";
                    return false;
                }

                instance = Activator.CreateInstance(t);
                return instance != null;
            }
            catch (COMException ex)
            {
                error = "COM error: 0x" + ex.ErrorCode.ToString("X8") + " - " + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (instance != null && Marshal.IsComObject(instance))
                    Marshal.ReleaseComObject(instance);
            }
        }


        public static bool IsAdministrator()
        {
            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
            {
                WindowsPrincipal principal = new WindowsPrincipal(id);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        public static bool LooksLikeTiny11(out string reason)
        {
            reason = null;

            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey svc = baseKey.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\wuauserv"))
                {
                    if (svc == null)
                    {
                        reason = "Windows Update service is missing";
                        return true;
                    }
                }
            }
            catch { }

            try
            {
                if (Environment.UserName.IndexOf("tiny11", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    Environment.MachineName.IndexOf("tiny11", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    reason = "Tiny11 user/computer name";
                    return true;
                }
            }
            catch { }

            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey lab = baseKey.OpenSubKey(@"SYSTEM\Setup\LabConfig"))
                {
                    string edge = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                        @"Microsoft\Edge\Application");
                    if (lab != null && !Directory.Exists(edge))
                    {
                        reason = "Setup bypass keys and no Edge";
                        return true;
                    }
                }
            }
            catch { }

            return false;
        }

        /// <summary>
        /// Enables the Windows Media Player optional feature.
        /// Asks for admin rights (UAC) if needed, shows a progress form,
        /// and restarts the program when finished.
        /// </summary>
        public static void EnableWmp()
        {
            if (!IsAdministrator())
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.Arguments = "/enablewmp";
                psi.UseShellExecute = true;
                psi.Verb = "runas";

                try
                {
                    Process.Start(psi);
                }
                catch (Win32Exception)
                {
                    MessageBox.Show("Administrator rights are required to enable Windows Media Player which is required for RMPLAYER to function properly.",
                        "Windows Media Player", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Environment.Exit(0);
                return;
            }

            bool success;
            using (WmpInstallForm form = new WmpInstallForm())
            {
                success = form.ShowDialog() == DialogResult.OK;
            }

            if (success)
            {
                Process.Start("explorer.exe", "\"" + Application.ExecutablePath + "\"");
                //Process.Start(Application.ExecutablePath);
                Environment.Exit(0);
            }
        }
    }

    internal class WmpInstallForm : Form
    {
        private readonly Label lblStatus;
        private readonly ProgressBar progressBar;
        private readonly StringBuilder log = new StringBuilder();
        private static readonly Regex PercentRegex = new Regex(@"(\d{1,3}(?:\.\d+)?)\s*%", RegexOptions.Compiled);

        public WmpInstallForm()
        {
            Text = "Windows Media Player Setup";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            ControlBox = false;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(500, 100);
            BackColor = Color.Black;
            ForeColor = Color.White;

            lblStatus = new Label();
            lblStatus.Text = "Installing WMP (this may take some time)";
            lblStatus.Font = new Font("Arial", 16f);
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(15, 15);
            lblStatus.ForeColor = Color.White;

            progressBar = new ProgressBar();
            progressBar.Location = new Point(15, 55);
            progressBar.Size = new Size(470, 25);
            progressBar.Minimum = 0;
            progressBar.Maximum = 100;
            progressBar.MarqueeAnimationSpeed = 1;

            Controls.Add(lblStatus);
            Controls.Add(progressBar);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Thread worker = new Thread(RunInstall);
            worker.IsBackground = true;
            worker.Start();
        }

        private static string GetPowerShellPath()
        {
            string windir = Environment.GetEnvironmentVariable("windir");

            if (Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess)
                return Path.Combine(windir, @"sysnative\WindowsPowerShell\v1.0\powershell.exe");

            return Path.Combine(windir, @"System32\WindowsPowerShell\v1.0\powershell.exe");
        }

        private void RunInstall()
        {
            int exitCode = -1;
            try
            {
                string script =
                    "dism.exe /online /add-capability /capabilityname:Media.WindowsMediaPlayer~~~~0.0.12.0 /norestart; " +
                    "if ($LASTEXITCODE -eq 0 -or $LASTEXITCODE -eq 3010) { exit $LASTEXITCODE }; " +
                    "dism.exe /online /enable-feature /featurename:WindowsMediaPlayer /all /norestart; " +
                    "exit $LASTEXITCODE";

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = GetPowerShellPath();
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + script + "\"";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;

                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += OnOutput;
                    p.Start();
                    p.BeginOutputReadLine();
                    p.WaitForExit();
                    exitCode = p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                lock (log) { log.AppendLine(ex.Message); }
            }

            BeginInvoke(new MethodInvoker(delegate { Finish(exitCode); }));
        }

        private void OnOutput(object sender, DataReceivedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Data))
                return;

            lock (log) { log.AppendLine(e.Data); }

            if (e.Data.Contains("FALLBACK"))
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    progressBar.Style = ProgressBarStyle.Marquee;
                    lblStatus.Text = "Installing WMP";
                }));
                return;
            }

            Match m = PercentRegex.Match(e.Data);
            if (m.Success)
            {
                double value;
                if (double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                {
                    int percent = (int)Math.Max(0, Math.Min(100, value));
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        if (progressBar.Style != ProgressBarStyle.Continuous)
                            progressBar.Style = ProgressBarStyle.Continuous;
                        progressBar.Value = percent;
                        lblStatus.Text = "Installing WMP... " + percent + "%";
                    }));
                }
            }
        }

        private void Finish(int exitCode)
        {
            if (exitCode == 0 || exitCode == 3010)
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                lblStatus.Text = "Installed. Restarting...";
                Refresh();
                Thread.Sleep(800);
                DialogResult = DialogResult.OK;
            }
            else
            {
                string details;
                lock (log) { details = log.ToString(); }
                if (details.Length > 800)
                    details = details.Substring(details.Length - 800);
                string g;
                if (WMPchecker.LooksLikeTiny11(out g))
                {
                    MessageBox.Show("Stripped down versions of Windows are not supported, because Windows Media Player which is required for RMPLAYER to function properly has been removed. Regular version of Windows is required (Windows 10 Enterprise LTSC 2021 is recommended)","RMPLAYER INFORMATION");
                    DialogResult = DialogResult.Cancel;
                }
                else
                {
                    /*MessageBox.Show("Failed to enable Windows Media Player (exit code " + exitCode + ")." +
                                Environment.NewLine + Environment.NewLine + details,
                                "Windows Media Player", MessageBoxButtons.OK, MessageBoxIcon.Error);*/
                    MessageBox.Show("Could not install Windows Media Player automatically. Please enable it from Settings > System > Optional Features > Add Feature > \"Windows Media Player (older version)\" then re-open RMPLAYER.", "RMPLAYER WARNING", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.Cancel;
                }
            }
        }
    }
}