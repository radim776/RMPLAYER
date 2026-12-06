using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Reflection;
using System.IO;
using System.Globalization;
using Microsoft.Win32;
using WMPLib;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;

namespace RMPLAYER
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static Form1 form;
        public static SolidBrush btngray = new SolidBrush(Color.FromArgb(255, 64, 64, 64));
        public static SolidBrush btnhover = new SolidBrush(Color.DodgerBlue);
        static SolidBrush black = new SolidBrush(Color.Black);
        static SolidBrush debugbg = new SolidBrush(Color.FromArgb(128, 128, 128, 128));
        static SolidBrush debugbg2 = new SolidBrush(Color.Magenta);
        static Color debugtxt = Color.Magenta;
        static int loadingx = 0;
        static int loadingw = 15;
        volatile public static bool loading = true;
        static int loadingp = 0;
        public static int progress = 0;
        public static int progressmax=0;
        static bool prevh = false;
        static bool pph = false;
        static bool nexth = false;
        static bool volh = false;
        static bool listh = false;
        static int listan = 0;
        static bool pushlist = false;
        static bool listpushed = false;
        static bool volopen = false;
        static bool volodeb = false;
        public static bool listopen = false;
        public static bool listopened = false;
        public static int listanimx = 0;
        public static bool aboutopen = false;
        public static bool aboutopened = false;
        public static int aboutanimx = 0;
        static int volanims = 0;
        static bool volanimf = true;
        static int hoveringanim = 0;
        public static int volume = 75;
        public static bool muted = false;
        public static bool debug = false;
        public static bool altmenu = false;
        public static bool altmenuopened = false;
        static bool openbtnhover = false;
        static bool aboutbtnhover = false;
        static bool altclosebtnhover = false;
        public static int altmenud = 0;
        public static string[] Arguments;
        public static Assembly asm = Assembly.GetExecutingAssembly();
        public static string asmloc = asm.Location;
        public static string asmdir = Path.GetDirectoryName(asmloc);
        static string previmg = Path.Combine(asmdir, "./Assets/previous.png");
        static string playimg = Path.Combine(asmdir, "./Assets/play.png");
        static string pausimg = Path.Combine(asmdir, "./Assets/pause.png");
        static string nextimg = Path.Combine(asmdir, "./Assets/next.png");
        static string shuffleonimg = Path.Combine(asmdir, "./Assets/shuffle.png");
        static string shuffleofimg = Path.Combine(asmdir, "./Assets/normal.png");
        static string volumimg = Path.Combine(asmdir, "./Assets/volumem.png");
        static string volu0img = Path.Combine(asmdir, "./Assets/volume0.png");
        static string volu1img = Path.Combine(asmdir, "./Assets/volume1.png");
        static string volu2img = Path.Combine(asmdir, "./Assets/volume2.png");
        static string listimg = Path.Combine(asmdir, "./Assets/list.png");
        static bool previmge = File.Exists(previmg);
        static bool playimge = File.Exists(playimg);
        static bool pausimge = File.Exists(pausimg);
        static bool nextimge = File.Exists(nextimg);
        static bool shuffleonimge = File.Exists(shuffleonimg);
        static bool shuffleofimge = File.Exists(shuffleofimg);
        static bool warning = false;
        static string warninginfo = "";
        static int warningframes = 120;
        public static string debugfont = Path.Combine(asmdir, "./Assets/mono.ttf");
        public static string segoefont = Path.Combine(asmdir, "./Assets/segoe.ttf");
        public static string arialfont = Path.Combine(asmdir, "./Assets/arial.ttf");
        public static string settingsf = Path.Combine(asmdir, "./Settings.ini");
        public static string tracktitle = "Loading...";
        public static string trackartis = "";
        public static bool shufflemode = false;
        static bool shuffleh = false;
        public static SizeF titlesize = new SizeF(300, 48);
        public static SizeF artissize = new SizeF(200, 32);
        public static bool playing = false;
        private static bool hoveringp = false;
        public static int hovernum = 0;
        private static int framepause = -1;
        private static string time = "00:00 / 00:00";
        static public double minms = 999999;
        static public double maxms = 0;
        static public Form debugform;
        public static Label debuglbl;
        private static int Playertargetfps = 30;
        //static int test = 0;
        private static string asmversion = "0.0.0.0";
        private static string asmname = "Unknown";
        private static string asmcopy = "Unknown";
        private static string asmcompany = "Unknown";
        private static string rendererVersion = "0.0.0.0";
        public static ManualResetEvent formReady = new ManualResetEvent(false);
        public static ManualResetEvent wmpready = new ManualResetEvent(false);
        public static bool IsDebugRelease
        {
            get
            {
#if DEBUG
                return true;
#else
                return false;
#endif
            }
        }
        public static Color hexparse(string hex)
        {
            int argb = int.Parse(hex, NumberStyles.HexNumber);
            return Color.FromArgb(argb);
        }
        [STAThread]
        static void Main(string[] args)
        {
            args = args.Where(a => !a.Equals("-Embedding", StringComparison.OrdinalIgnoreCase)).ToArray();

            if (!Integration.Start(args, OnFilesReceived))
                return;

            if (File.Exists(settingsf))
            {
                var Config = ini.LoadIni(settingsf);
                string usesegoe = Config.ContainsKey("UseSegoe") ? Config["UseSegoe"] : "0";
                if (usesegoe == "1")
                {
                    arialfont = segoefont;
                }
                string accentcolour = Config.ContainsKey("AccentColour") ? Config["AccentColour"] : "ff1e90ff";
                if (accentcolour != "ff1e90ff")
                {
                    try
                    {
                        btnhover = new SolidBrush(hexparse(accentcolour));
                    }
                    catch (Exception e)
                    {
                    }
                }
                string usewaccent = Config.ContainsKey("UseWindowsAccent") ? Config["UseWindowsAccent"] : "0";
                if (usewaccent == "1")
                {
                    try
                    {
                        object v = Registry.GetValue(
                            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent",
                            "AccentColorMenu", null);

                        if (v is int)
                        {
                            uint abgr = unchecked((uint)(int)v);
                            btnhover = new SolidBrush(Color.FromArgb(255,
                                (int)(abgr & 0xFF),
                                (int)((abgr >> 8) & 0xFF),
                                (int)((abgr >> 16) & 0xFF)));
                        }
                    }
                    catch { }
                }
                string fastframes = Config.ContainsKey("FastFrames") ? Config["FastFrames"] : "0";
                if (fastframes == "1")
                {
                    Playertargetfps = 60;
                }
            }
            else
            {
                var Config = ini.LoadIni(settingsf);
                Config["UseSegoe"] = "0";
                Config["AccentColour"] = "ff1e90ff";
                Config["UseWindowsAccent"] = "0";
                Config["FastFrames"] = "0";
                ini.SaveIni(settingsf, Config);
            }
            if (!File.Exists(arialfont))
            {
                arialfont = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
            }
            if (!File.Exists(arialfont))
            {
                arialfont = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "timesbd.ttf");
            }
            if (!File.Exists(segoefont))
            {
                segoefont = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeui.ttf");
            }
            if (!File.Exists(segoefont))
            {
                segoefont = arialfont;
            }
            if (!File.Exists(debugfont))
            {
                debugfont = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"courbd.ttf");
            }
            if (!File.Exists(debugfont))
            {
                debugfont = arialfont;
            }
            if (!previmge)
            {
                warning = true;
                warninginfo = warninginfo + "previmg is missing\n";
            }
            if (!playimge)
            {
                warning = true;
                warninginfo = warninginfo + "playimg is missing\n";
            }
            if (!pausimge)
            {
                warning = true;
                warninginfo = warninginfo + "pausimg is missing\n";
            }
            if (!nextimge)
            {
                warning = true;
                warninginfo = warninginfo + "nextimg is missing\n";
            }
            if (!shuffleofimge)
            {
                warning = true;
                warninginfo = warninginfo + "shuffleofimg is missing\n";
            }
            if (!shuffleonimge)
            {
                warning = true;
                warninginfo = warninginfo + "shuffleonimg is missing\n";
            }
            Arguments = args;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show(e.Exception.ToString(), "RMPLAYER ERROR");
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                MessageBox.Show(((Exception)e.ExceptionObject).ToString(), "RMPLAYER FATAL ERROR");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            /*if (MessageBox.Show("wmpdebug", "debug", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                using (WmpInstallForm dform = new WmpInstallForm())
                {
                    bool success = dform.ShowDialog() == DialogResult.OK;
                    MessageBox.Show(success.ToString());
                }
            }*/
            if (args.Length > 0 && args[0].Equals("/enablewmp", StringComparison.OrdinalIgnoreCase))
            {
                WMPchecker.EnableWmp();
                return;
            }
            string err;
            if (!WMPchecker.IsWmpAccessible(out err))
            {
                Console.WriteLine("wmperr");
                Console.WriteLine(err);
                DialogResult r = MessageBox.Show(
                    "Windows Media Player is required for RMPLAYER to function and is not available." + Environment.NewLine +
                    "Do you want to install it ?",
                    "RMPLAYER", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (r == DialogResult.Yes)
                {
                    WMPchecker.EnableWmp();
                    return;
                }
                else
                {
                    MessageBox.Show("RMPLAYER cannot run without Windows Media Player.", "RMPLAYER", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    Environment.Exit(-1);
                }
            }
            Thread t = new Thread(playerthread);
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
            form = new Form1();
            Application.Run(form);
            Integration.Stop();
        }
        static readonly object enqueueLock = new object();
        static int batchesInFlight = 0;

        static void OnFilesReceived(List<string> paths)
        {
            if (Interlocked.Increment(ref batchesInFlight) == 1)
            {
                Program.loading = true;
                Program.tracktitle = "Loading...";
            }
            wmpready.WaitOne();
            IWMPPlaylist newlist = player.wmplayer.newPlaylist("drag and drop list", "");

            bool handedOffToUi = false;
            try
            {
                formReady.WaitOne();
                lock (enqueueLock)
                {
                    List<string> files = Form1.ExpandPaths(paths.ToArray());
                    if (files.Count == 0) return;

                    foreach (string f in files)
                        newlist.appendItem(player.wmplayer.newMedia(f));

                    player.wmplayer.currentPlaylist = newlist;
                    handedOffToUi = true;
                    form.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            form.files = player.getlist();
                            form.updateplaylistui();
                        }
                        finally { FinishBatch(); }
                    }));
                }
            }
            finally
            {
                if (!handedOffToUi) FinishBatch();
            }
        }

        static void FinishBatch()
        {
            if (Interlocked.Decrement(ref batchesInFlight) == 0)
            {
                Program.loading = false;
                player.playpause();
                form.Activate();
                form.BringToFront();
            }
        }
        
        private static float titlex = 0;
        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }
        public static void graphicsdraw(double dt)
        {
            //background
            //drawing.drawrect(form, 0, 0, form.Size.Width, form.Size.Height, black);

            /*test++;
            drawing.drawtextwithfont(form, "test"+test.ToString(), 100, 100,debugfont,24);*/

            if (!loading)
            {
                drawing.drawtextwithfontcached(form, tracktitle, 8 + (int)titlex, 8, segoefont, 24, 2, Color.White, titlesize.Width + 64, 48);
                if (trackartis != "")
                {
                    drawing.drawtextwithfontcached(form, trackartis, 8, 48, segoefont, 16, 3, Color.FromArgb(128, 128, 128), artissize.Width + 64, 32);
                }
            }
            else
            {
                drawing.drawtextwithfontcached(form, "Loading...", 8, 8, segoefont, 24, 2, Color.White, 200, 48);
            }

            //drawing.drawrect(form, 100, 150, 96, 24, (btn1hover ?btnhover  :btngray));
            //drawing.drawtext(form, "button", 100, 150);
            if (warning && warningframes > 0)
            {
                drawing.drawrect(form, 0, 0, 1000, 1000, debugbg2);
                drawing.drawtextwithfontcached(form, "-WARNING-\n" + warninginfo + "please resolve theese issues to hide this warning.", 0, 0, debugfont, 16, 5);
                warningframes = warningframes - 1;
            }
            if (prevh)
            {
                drawing.drawrect(form, 008, drawing.clientsize.Height - 64, 48, 48, btnhover);
            }
            if (pph)
            {
                drawing.drawrect(form, 064, drawing.clientsize.Height - 64, 48, 48, btnhover);
            }
            if (nexth)
            {
                drawing.drawrect(form, 120, drawing.clientsize.Height - 64, 48, 48, btnhover);
            }
            if (shuffleh)
            {
                drawing.drawrect(form, 176, drawing.clientsize.Height - 64, 48, 48, btnhover);
            }
            if (listh)
            {
                drawing.drawrect(form, drawing.clientsize.Width - 56, 4 + listan, 48, 48, btnhover);
            }
            if (volopen || volodeb)
            {
                drawing.drawrect(form, 232, drawing.clientsize.Height - 192 + (int)((float)volanims * 0.35f), 48, 128, btngray);
                drawing.drawrect(form, 232, drawing.clientsize.Height - 192 + ((float)Math.Abs((((float)volume)) - 100f) / 100f * 128f) + (int)((float)volanims * 0.35f), 48, (128f * ((float)volume / 100f)), btnhover);
                drawing.drawtextwithfontcached(form, volume.ToString(), 232, drawing.clientsize.Height - 189 + (int)((float)volanims * 0.35f), segoefont, 16, 4, Color.White, 48, 24);
            }
            if (volodeb)
            {
                if (volopen)
                {
                    if (volanimf)
                    {
                        volanims = 128;
                        volanimf = false;
                    }
                    drawing.drawrect(form, 232, drawing.clientsize.Height - 192, 48, volanims, black);
                    drawing.drawrect(form, 232, drawing.clientsize.Height - 64, 48, 48, black);
                    volanims = (int)Lerp(volanims,0,0.2f);
                    if (volanims <= 0)
                    {
                        volodeb = false;
                        volanims = 0;
                        volanimf = true;
                    }
                }
                if (!volopen)
                {
                    if (volanimf)
                    {
                        volanims = 0;
                        volanimf = false;
                    }
                    drawing.drawrect(form, 232, drawing.clientsize.Height - 192, 48, volanims, black);
                    drawing.drawrect(form, 232, drawing.clientsize.Height - 64, 48, 48, black);
                    volanims = (int)Lerp(volanims,135,0.2f);
                    if (volanims >= 128)
                    {
                        volodeb = false;
                        volanims = 128;
                        volanimf = true;
                    }
                }
            }
            if (volh || volopen||volodeb)
            {
                drawing.drawrect(form, 232, drawing.clientsize.Height - 64, 48, 48, btnhover);
            }
            drawing.drawimage(previmg, 008, drawing.clientsize.Height - 64, 48, 48);
            if (playing)
            {
                drawing.drawimage(pausimg, 064, drawing.clientsize.Height - 64, 48, 48);
            }
            else
            {
                drawing.drawimage(playimg, 064, drawing.clientsize.Height - 64, 48, 48);
            }
            drawing.drawimage(nextimg, 120, drawing.clientsize.Height - 64, 48, 48);
            if (shufflemode)
            {
                drawing.drawimage(shuffleonimg, 176, drawing.clientsize.Height - 64, 48, 48);
            }
            else
            {
                drawing.drawimage(shuffleofimg, 176, drawing.clientsize.Height - 64, 48, 48);
            }
            if (volume >= 70 && !muted)
            {
                drawing.drawimage(volu2img, 232, drawing.clientsize.Height - 64, 48, 48);
            }
            if (volume >= 35 && volume < 70 && !muted)
            {
                drawing.drawimage(volu1img, 232, drawing.clientsize.Height - 64, 48, 48);
            }
            if (volume >= 1 && volume < 35 && !muted)
            {
                drawing.drawimage(volu0img, 232, drawing.clientsize.Height - 64, 48, 48);
            }
            if (volume < 1 || muted)
            {
                drawing.drawimage(volumimg, 232, drawing.clientsize.Height - 64, 48, 48);
            }
            //drawing.drawtext(form, "debug " + ((float)progress / (float)progressmax) * (float)form.ClientSize.Width, 100, 100);

            drawing.drawimage(listimg, drawing.clientsize.Width - 56, 4 + listan, 48, 48);

            drawing.drawtextwithfontcached(form, time, drawing.clientsize.Width - 150, drawing.clientsize.Height - 48, arialfont, 16, 6, Color.White, drawing.U(300), drawing.U(48));

            if (hoveringp || hoveringanim!=0)
            {
                drawing.drawrect(form, (float)Math.Max(Math.Min((float)((float)drawing.clientsize.Width * (float)((float)hovernum / (float)progressmax)) - 30, drawing.clientsize.Width - 65), 0), drawing.clientsize.Height - 34 + Math.Abs(hoveringanim - 24), 60, hoveringanim, btngray);
                drawing.drawrect(form, (float)Math.Max(Math.Min((float)((float)drawing.clientsize.Width * (float)((float)hovernum / (float)progressmax)) - 30, drawing.clientsize.Width - 65), 0), drawing.clientsize.Height - 34 + Math.Abs(hoveringanim - 24), Math.Min((((float)progress / (float)progressmax) * (float)drawing.clientsize.Width) - (float)Math.Max(Math.Min((float)((float)drawing.clientsize.Width * (float)((float)hovernum / (float)progressmax)) - 30, drawing.clientsize.Width - 65), 0), 60), hoveringanim, btnhover);
                drawing.drawtextwithfontcached(form, player.tformat(hovernum), (float)Math.Max(Math.Min((float)((float)drawing.clientsize.Width * (float)((float)hovernum / (float)progressmax)) - 30, drawing.clientsize.Width - 65), 0), drawing.clientsize.Height - 34 + Math.Abs(hoveringanim - 24), arialfont, 16, 1, Color.White, 100, 24);
                if (hoveringp)
                {
                    hoveringanim = Math.Min(24, (int)Lerp(hoveringanim, 30, 0.2f));
                }
                else
                {
                    hoveringanim = Math.Max(0, (int)Lerp(hoveringanim, -5, 0.2f));
                }
            }

            drawing.drawrect(form, 0, drawing.clientsize.Height - 10, drawing.clientsize.Width, 10, btngray);
            if (loading)
            {
                drawing.drawrect(form, loadingx, drawing.clientsize.Height - 10, loadingw + 10, 10, btnhover);
            }
            else
            {
                drawing.drawrect(form, 0, drawing.clientsize.Height - 10, ((float)progress / (float)progressmax) * (float)drawing.clientsize.Width, 10, btnhover);
            }


            if (listopen || listopened)
            {
                drawing.drawrect(form, 0, 0, drawing.clientsize.Width, drawing.clientsize.Height, new SolidBrush(Color.FromArgb((int)((Math.Abs((float)listanimx) / 300f) * 128f), 0, 0, 0)));
                drawing.drawrect(form, drawing.clientsize.Width + listanimx, 0, 300, drawing.clientsize.Height, btngray);
                if (form.files == null || form.files.Count <= 0)
                {
                    drawing.drawtextwithfontcached(form, "INFORMATION", drawing.clientsize.Width + listanimx + 32, 14, segoefont, 20, 13, Color.White, 256, 32);
                    drawing.drawtextwithfontcached(form, "No songs", drawing.clientsize.Width + listanimx + 32, 50, segoefont, 16, 7, Color.White, 256, 32);
                }
            }

            if (aboutopen || aboutopened)
            {
                drawing.drawrect(form, 0, 0, drawing.clientsize.Width, drawing.clientsize.Height, new SolidBrush(Color.FromArgb((int)((Math.Abs((float)aboutanimx) / 300f) * 128f), 0, 0, 0)));
                drawing.drawrect(form, drawing.clientsize.Width + aboutanimx, 0, 300, drawing.clientsize.Height, btngray);
                drawing.drawtextwithfontcached(form, "ABOUT " + asmname, drawing.clientsize.Width + aboutanimx + 32, 14, segoefont, 20, 9, Color.White, 256, 32);
                drawing.drawtextwithfontcached(form, "Version " + asmversion, drawing.clientsize.Width + aboutanimx + 32, 50, segoefont, 16, 10, Color.White, 256, 32);
                drawing.drawtextwithfontcached(form, "by " + asmcompany, drawing.clientsize.Width + aboutanimx + 32, 80, segoefont, 16, 11, Color.White, 256, 32);
                drawing.drawtextwithfontcached(form, "Renderer " + rendererVersion, drawing.clientsize.Width + aboutanimx + 32, 110, segoefont, 16, 13, Color.White, 256, 32);
                drawing.drawtextwithfontcached(form, asmcopy, drawing.clientsize.Width + aboutanimx + 32, drawing.clientsize.Height - 40, arialfont, 10, 12, Color.White, 256, 32);
            }

            if (altmenu || altmenuopened)
            {
                drawing.drawrect(form, 0, Math.Abs(altmenud) - 24, drawing.clientsize.Width, 24, btngray);
                if (openbtnhover)
                    drawing.drawrect(form, 8, (Math.Abs(altmenud) - 24),120, 24, btnhover);
                if (aboutbtnhover)
                    drawing.drawrect(form, 140, (Math.Abs(altmenud) - 24), 120, 24, btnhover);
                if (altclosebtnhover)
                    drawing.drawrect(form, drawing.clientsize.Width - 36, (Math.Abs(altmenud) - 24), 24, 24, btnhover);
                drawing.drawtextwithfontcached(form, "OPEN FILES", 8, (Math.Abs(altmenud) - 24) + 2, arialfont, 14, 8, Color.White, 120, 24);
                drawing.drawtextwithfontcached(form, "ABOUT", 144, (Math.Abs(altmenud) - 24) + 2, arialfont, 14, 8, Color.White, 120, 24);
                drawing.drawtextwithfontcached(form, "X", drawing.clientsize.Width - 33, (Math.Abs(altmenud) - 24) + 2, arialfont, 14, 9, Color.White, 24, 24);
            }
            

            //debug
            /*if (debug)
            {
                drawing.drawrect(form, 10, 10, 400, 220, debugbg);
                drawing.drawtextwithfont(form, "-DEBUG -\nRenderFps : " + 1.0f / dt + "\nframetime : " + dt * 1000 + "ms" + "\nClientSize : W" + form.ClientSize.Width + "H" + form.ClientSize.Height + "\nloadingp " + loadingp + " " + loadingp % 1 + " " + loadingp % 2 + "\nWMPstate int" + player.wmpstate + " playing:" + playing + "\nloadingbar " + loading + " " + loadingx + " " + loadingw + "\nTitleDebugInfo X:" + titlex + " PauseFrame:" + framepause + "\nDebugBuild : " + IsDebugRelease + "\nvolanims : " + volanims + "\nvolodeb : " + volodeb + "\nlistpushed : " + listpushed+ " listan : "+listan, 20, 20, debugfont, 12, debugtxt);
            }*/
            if (Program.debugform != null && Program.debugform.Visible)
            {
                double ms = dt * 1000;
                if (ms > maxms)
                {
                    maxms = ms;
                }
                if (ms < minms)
                {
                    minms = ms;
                }
                debuglbl.Text = "-" + asmname + " " + asmversion + "-\nRenderFps : " + 1.0f / dt + "\nTargetFps : " + form.renderfps + "\nframetime : " + ms + "ms\nMaxMs : " + maxms + " MinMs : " + minms + "\nClientSize : W" + form.ClientSize.Width + "H" + form.ClientSize.Height + "\nScaledClientSize : W" + drawing.clientsize.Width + "H" + drawing.clientsize.Height + "\nloadingp " + loadingp + " " + loadingp % 1 + " " + loadingp % 2 + "\nWMPstate int" + player.wmpstate + " playing:" + playing + "\nloadingbar " + loading + " " + loadingx + " " + loadingw + "\nTitleDebugInfo X:" + titlex + " PauseFrame:" + framepause + "\nDebugBuild : " + IsDebugRelease + "\nvolanims : " + volanims + "\nvolodeb : " + volodeb + "\nlistpushed : " + listpushed + " listan : " + listan + "\nshuffle mode : " + shufflemode + "\naltmenu : " + altmenu + " " + altmenuopened + " " + altmenud + "\nlistanim : " + listopen + " " + listopened + " " + listan + " " + listanimx + "\nContainsFocus : " + form.ContainsFocus + "\nGC TotalMemory : " + GC.GetTotalMemory(false) + "\nPrivateMemorySize64 : " + Process.GetCurrentProcess().PrivateMemorySize64 + "\nvolume:" + volume + " wmplayervolume:" + player.playervol + " Muted:" + muted + "\nDetectedScaling : " + drawing.scale;
            }
        }
        public static void loadasmdata()
        {
            asmversion = asm.GetName().Version.ToString();
            FileVersionInfo fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(asm.Location);
            asmname = fvi.ProductName;
            asmcompany = fvi.CompanyName;
            asmcopy = fvi.LegalCopyright;
            var dllpath = Path.Combine(asmdir, "./render.dll");
            var v = FileVersionInfo.GetVersionInfo(dllpath);

            rendererVersion = v.ProductMajorPart + "." + v.ProductMinorPart + "." + v.ProductBuildPart + "." + v.ProductPrivatePart;
        }
        public static void playerthread()
        {
            Program.formReady.WaitOne();
            try
            {
                player.init();
                if (Arguments.Length > 0)
                {
                    Program.tracktitle = "Loading...";
                    if (Path.GetExtension(Arguments[0]) == ".m3u" || Path.GetExtension(Arguments[0]) == ".wpl")
                    {
                        player.loadlist(Arguments[0]);
                        form.files = player.getlist();
                    }
                    else
                    {
                        List<string> files = Form1.ExpandPaths(Arguments);
                        form.files = files;//534

                        if (files.Count == 0) return;

                        IWMPPlaylist playlist = player.wmplayer.newPlaylist("drag and drop list", "");

                        foreach (string file in files)
                        {
                            playlist.appendItem(player.wmplayer.newMedia(file));
                        }
                        player.loadplaylist(playlist, true);
                    }
                    form.updateplaylistui();
                }
                else
                {
                    tracktitle = "No song";
                    loading = false;
                }
                shufflemode = player.shuffle();
                System.Windows.Forms.Timer positionTimer = new System.Windows.Forms.Timer();
                positionTimer.Interval = 15;
                positionTimer.Tick += (s, e) => player.updatePositionCache();
                positionTimer.Start();
                player.wmplayer.CurrentItemChange += wmplayer_CurrentItemChange;
                System.Windows.Forms.Application.Run();
                positionTimer.Stop();
                player.close();
            }
            catch (Exception e)
            {
                MessageBox.Show(form,"Can not initialize player , program may not work : \n"+e.ToString(),"CRITICAL ERROR",MessageBoxButtons.OK,MessageBoxIcon.Error);
                loading = false;
                tracktitle = "Fail to init";
            }
        }

        static void wmplayer_CurrentItemChange(object pdispMedia)
        {
            IWMPPlaylist pl = player.wmplayer.currentPlaylist;
            IWMPMedia cur = player.wmplayer.currentMedia;
            int found = -1;
            if (pl != null && cur != null)
            {
                for (int i = 0; i < pl.count; i++)
                    if (pl.get_Item(i).isIdentical[cur]) { found = i; break; }
            }

            form.BeginInvoke(new MethodInvoker(delegate
            {
                player.playingIndex = found;
                form.wfplaylist.Invalidate();
            }));
        }
        static bool lbtndn = false;
        static bool draggingvol = false;
        static bool started = false;
        public static void mousedn(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                lbtndn = true;
                if (!started)
                {
                    if (isin(drawing.S(232), form.ClientSize.Height - drawing.S(192), drawing.S(48), drawing.S(128), e.X, e.Y) && volopen)
                    {
                        draggingvol = true;
                    }
                }
                started = true;
            }
        }
        public static void mouseup(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                lbtndn = false;
                started = false;
                draggingvol = false;
            }
        }
        public static void mousewheel(MouseEventArgs e)
        {
            if (((isin(drawing.S(232), drawing.S(57), drawing.S(48), drawing.S(128), e.X, e.Y) || isin(drawing.S(232), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), e.X, e.Y)) && volopen) || isin(drawing.S(232), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), e.X, e.Y))
            {
                volume = Math.Min(100, Math.Max(0, volume + (int)(e.Delta / 40f)));
                player.setvol(volume);
            }
        }
        static void hidemenus()
        {
            if (altmenu)
            {
                altmenu = false;
                altmenuopened = true;
            }
            if (listopen)
            {
                listopen = false;
                listopened = true;
            }
            if (aboutopen)
            {
                aboutopen = false;
                aboutopened = true;
            }
        }
        public static void previous()
        {
            IWMPPlaylist pl = player.wmplayer.currentPlaylist;
            bool hasTracks = pl != null && pl.count > 0;
            hidemenus();
            if (hasTracks)
            {
                if (playing)
                {
                    player.previous();
                }
                else
                {
                    player.playpause();
                    player.previous();
                    //form.centerplaylistui(player.playingIndex);
                }
            }
        }
        public static void next()
        {
            IWMPPlaylist pl = player.wmplayer.currentPlaylist;
            bool hasTracks = pl != null && pl.count > 0;
            hidemenus();
            if (hasTracks)
            {
                if (playing)
                {
                    player.next();
                }
                else
                {
                    player.playpause();
                    player.next();
                    //form.centerplaylistui(player.playingIndex);
                }
            }
        }
        public static void mouseclick(int mx, int my,MouseButtons button)
        {
            if (button == MouseButtons.Left)
            {
                if (isin(drawing.S(008), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my))
                {
                    //prev clicked
                    previous();
                }
                else if (isin(drawing.S(064), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my))
                {
                    hidemenus();
                    //plapause clicked
                    player.playpause();
                }
                else if (isin(drawing.S(120), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my))
                {
                    //next clicked
                    next();
                }
                else if (isin(drawing.S(176), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my))
                {
                    hidemenus();
                    //shuffle clicked
                    shufflemode = !shufflemode;
                    player.shuffle(shufflemode);
                }
                else if (isin(drawing.S(232), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my) && !volodeb)
                {
                    hidemenus();
                    if (!volopen)
                    {
                        volopen = true;
                        volodeb = true;
                    }
                    else
                    {
                        volopen = false;
                        volodeb = true;
                    }
                }
                else if ((my >= form.ClientSize.Height - drawing.S(10)) && isin(0, 0, form.ClientSize.Width, form.ClientSize.Height, mx, my) && !listopen && !loading)
                {
                    hidemenus();
                    player.seekto((double)hovernum);
                    progress = hovernum;
                }
                else if (listopen && mx < form.ClientSize.Width + drawing.S(listanimx))
                {
                    listopened = true;
                    listopen = false;
                }
                else if (aboutopen && mx < form.ClientSize.Width + drawing.S(listanimx))
                {
                    aboutopened = true;
                    aboutopen = false;
                }
                else if (isin(form.ClientSize.Width - drawing.S(56), drawing.S(4 + (pushlist ? 50 : 0)), drawing.S(48), drawing.S(48), mx, my) && !listopen && !altmenu)
                {
                    listopened = false;
                    listopen = true;
                }
                else if (isin(drawing.S(8), 0, drawing.S(120), drawing.S(24), mx, my) && altmenu)
                {
                    altmenu = false;
                    var result = new List<string>();

                    using (OpenFileDialog dlg = new OpenFileDialog())
                    {
                        dlg.Title = "OPEN FILES";
                        dlg.Multiselect = true;
                        dlg.CheckFileExists = true;
                        dlg.Filter = "MUSIC FILES|*.mp3;*.wav;*.flac;*.ogg;*.m4a;*.aac;*.wma;*.opus|PLAYLIST FILES|*.m3u;*.wpl|OTHER FILES|*.*";

                        if (dlg.ShowDialog() == DialogResult.OK)
                        {
                            loading = true;
                            tracktitle = "Loading...";
                            result.AddRange(dlg.FileNames);
                            if (Path.GetExtension(result[0]).ToString().ToLower() == ".m3u" || Path.GetExtension(result[0]).ToString().ToLower() == ".wpl")
                            {
                                player.loadlist(result[0]);
                                form.files = player.getlist();
                            }
                            else
                            {
                                form.files = result;
                                IWMPPlaylist playlist = player.wmplayer.playlistCollection.newPlaylist("drag and drop list");
                                foreach (string file in result)
                                {
                                    playlist.appendItem(player.wmplayer.newMedia(file));
                                }
                                player.loadplaylist(playlist, true);
                            }
                            form.updateplaylistui();
                        }
                    }
                }
                else if (isin(form.ClientSize.Width - drawing.S(36), drawing.S(Math.Abs(altmenud) - 24), drawing.S(24), drawing.S(24), mx, my) && altmenu)
                {
                    hidemenus();
                }
                else if (isin(drawing.S(140), 0, drawing.S(120), drawing.S(24), mx, my) && altmenu)
                {
                    loadasmdata();
                    hidemenus();
                    aboutopened = false;
                    aboutopen = true;
                }
            }
            else if (button == MouseButtons.Right)
            {
                if (isin(drawing.S(232), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my) && !volodeb)
                {
                    muted = !muted;
                    player.mute(muted);
                }
                else
                {
                    altmenu = !altmenu;
                    altmenuopened = !altmenu;
                    listopen = false;
                    listopened = true;
                    aboutopen = false;
                    aboutopened = true;
                }
            }
        }

        public static bool isin(int x, int y, int w, int h,int mx,int my)
        {
            if (mx >= x && mx <= x + w && my >= y && my <= y + h)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public static void update(int mx,int my,bool minapp)
        {
            /*if (mx >= 100 && mx <= 196 && my >= 150 && my <= 174)
            {
                btn1hover = true;
            }
            else
            {
                btn1hover = false;
            }*/
            prevh = isin(drawing.S(008), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my) && !lbtndn;
            pph = isin(drawing.S(064), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my) && !lbtndn;
            nexth = isin(drawing.S(120), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my) && !lbtndn;
            shuffleh = isin(drawing.S(176), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my) && !lbtndn;
            volh = isin(drawing.S(232), form.ClientSize.Height - drawing.S(64), drawing.S(48), drawing.S(48), mx, my) && !lbtndn;
            listh = isin(form.ClientSize.Width - drawing.S(56), drawing.S(4) + drawing.S(pushlist ? 50 : 0), drawing.S(48), drawing.S(48), mx, my) && !altmenu && !lbtndn;
            openbtnhover = isin(drawing.S(8), 0, drawing.S(120), drawing.S(24), mx, my) && altmenu && !lbtndn;
            aboutbtnhover = isin(drawing.S(140), 0, drawing.S(120), drawing.S(24), mx, my) && altmenu && !lbtndn;
            altclosebtnhover = isin(form.ClientSize.Width - drawing.S(36), (Math.Abs(altmenud) - drawing.S(24)), drawing.S(24), drawing.S(24), mx, my) && altmenu && !lbtndn;
            if (loading)
            {
                if (drawing.S(loadingx) > form.ClientSize.Width)
                {
                    loadingx = -30;
                    loadingp = loadingp + 1;
                    if (loadingp%2 == 0)
                    {
                        loadingw = 015;
                    }
                    else
                    {
                        loadingw = (int)(form.ClientSize.Width *0.9);
                        loadingx = -(int)(form.ClientSize.Width*0.9);
                    }

                }
                if (loadingp % 2 == 0)
                {
                    loadingx = loadingx + 15;
                    loadingw = loadingw + 10;
                }
                else
                {
                    loadingx = loadingx + 30;
                    loadingw = loadingw - 10;
                }
            }
            if (draggingvol)
            {
                volume = (int)((-1 * (((float)my - (form.ClientSize.Height - drawing.S(192))) - drawing.S(128f))) / drawing.S(128f) * 100f);
                volume = Math.Max(0, volume);
                volume = Math.Min(100, volume);
                player.setvol(volume);
            }
            if ((WMPPlayState)player.wmpstate == WMPPlayState.wmppsPlaying)
            {
                try
                {
                    progress = (int)player.wmplayer.controls.currentPosition;
                }
                catch (Exception e)
                { }
            }
            hoveringp = (my >= form.ClientSize.Height - drawing.S(10)) && minapp && !loading && form.ContainsFocus;
            if (hoveringp)
            {
                hovernum = (int)(((float)mx / (float)form.ClientSize.Width) * (float)progressmax);
            }
            time = player.tformat(progress) + " / " + player.tformat(progressmax);

            if (form.ContainsFocus )
            {
                if (form.renderfps != Playertargetfps)
                {
                    form.renderfps = (Playertargetfps);
                    form.frameschedulesnap();
                }
            }
            else
            {
                if (form.renderfps != 10)
                {
                    form.renderfps = (10);
                }
            }

            if (titlesize.Width > drawing.clientsize.Width - drawing.S(8) && framepause == 0)
            {
                framepause = -1;
                titlex = titlex - 1;
            }
            if (framepause > 0)
            {
                framepause = framepause - 1;
            }
            if (titlesize.Width > drawing.clientsize.Width - drawing.S(64))
            {
                if (!listpushed)
                {
                    pushlist = true;
                }
            }
            else
            {
                if (listpushed)
                {
                    pushlist = false;
                }
            }
            if (pushlist == true && listpushed == false)
            {
                listan = (int)Lerp((float)listan, 60, 0.1f);
                if (listan >= 50)
                {
                    listan = 50;
                    listpushed = true;
                }
            }
            if (pushlist == false && listpushed == true)
            {
                listan = (int)Lerp((float)listan, -10, 0.1f);
                if (listan <= 0)
                {
                    listan = 0;
                    listpushed = false;
                }
            }
            if (titlesize.Width > drawing.clientsize.Width - drawing.S(8) && framepause == -1)
            {
                if (titlex > 0f && titlex < 6f)
                {
                    titlex = 0;
                    framepause = 60;
                }
                else
                {
                    titlex = titlex - 3f;
                    if (titlex < Math.Min(-titlesize.Width, 0))
                    {
                        titlex = drawing.clientsize.Width + drawing.S(16);
                    }
                }
                
            }
            else
            {
                titlex = 0;
            }

            if (listopen && !listopened)
            {
                listanimx = (int)Lerp((float)listanimx, -310f, 0.2f);
                if (listanimx <= -300)
                {
                    listanimx = -300;
                    listopened = true;
                }
            }
            if (!listopen && listopened)
            {
                listanimx = (int)Lerp((float)listanimx, 10f, 0.2f);
                if (listanimx >= 0)
                {
                    listanimx = 0;
                    listopened = false;
                }
            }
            if (altmenu && !altmenuopened)
            {
                altmenud = (int)Lerp((float)altmenud, -28f, 0.2f);
                if (altmenud <= -24f)
                {
                    altmenud = -24;
                    altmenuopened = true;
                }
            }
            if (!altmenu && altmenuopened)
            {
                altmenud = (int)Lerp((float)altmenud, 10f, 0.2f);
                if (altmenud >=0)
                {
                    altmenud = 0;
                    altmenuopened = false;
                }
            }
            if ((listopen||listopened) && (listanimx > -300) && form.files != null && form.files.Count > 0)
            {
                form.wfplaylist.Visible = true;
                form.wfplaylist.Size = new Size(drawing.S(300), drawing.clientsize.Height);
                form.wfplaylist.Location = new Point(drawing.S(drawing.clientsize.Width + listanimx), 0);
                form.centerplaylistui(player.playingIndex);
            }
            if ((!listopen && !listopened) && form.wfplaylist.Visible)
            {
                form.wfplaylist.Visible = false;
                form.ActiveControl = null;
            }
            if (aboutopen && !aboutopened)
            {
                aboutanimx = (int)Lerp((float)aboutanimx, -310f, 0.2f);
                if (aboutanimx <= -300)
                {
                    aboutanimx = -300;
                    aboutopened = true;
                }
            }
            if (!aboutopen && aboutopened)
            {
                aboutanimx = (int)Lerp((float)aboutanimx, 10f, 0.2f);
                if (aboutanimx >= 0)
                {
                    listanimx = 0;
                    aboutopened = false;
                }
            }
        }
    }
}
