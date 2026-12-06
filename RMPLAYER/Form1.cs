using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.IO;
using WMPLib;

namespace RMPLAYER
{
    public partial class Form1 : Form
    {
        public int renderfps = 30;
        private bool renderpaused = false;
        private bool closing = false;
        private readonly System.Windows.Forms.Timer renderTimer;
        private readonly Stopwatch renderClock = Stopwatch.StartNew();
        private double lastRenderTime;
        private double nextFrameTime;
        private const double TargetFrameTime = 1.0 / 60.0;
        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint ms);
        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint ms);
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeMessage
        {
            public IntPtr hWnd;
            public uint msg;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public int x;
            public int y;
        }
        const int WM_SYSKEYDOWN = 0x0104;
        const int WM_SYSKEYUP = 0x0105;
        const int WM_SYSCHAR = 0x0106;
        const int WM_SYSCOMMAND = 0x0112;
        const int SC_KEYMENU = 0xF100;
        const int WM_HOTKEY = 0x0312;
        const int HK_PLAYPAUSE = 1, HK_NEXT = 2, HK_PREV = 3;
        const uint VK_MEDIA_NEXT_TRACK = 0xB0;
        const uint VK_MEDIA_PREV_TRACK = 0xB1;
        const uint VK_MEDIA_PLAY_PAUSE = 0xB3;
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        const int DWMWA_CAPTION_COLOR = 35;
        const int DWMWCP_DONOTROUND = 1;
        public static void SetDarkTitleBar(IntPtr hwnd, bool dark)
        {
            int v = dark ? 1 : 0;
            if (DwmSetWindowAttribute(hwnd, 20, ref v, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, 19, ref v, sizeof(int));
        }
        [DllImport("user32.dll")]
        private static extern bool PeekMessage(out NativeMessage m, IntPtr hWnd, uint min, uint max, uint remove);
        [DllImport("user32.dll")]
        private static extern bool WaitMessage();
        private static bool MessagePending()
        {
            NativeMessage m;
            return PeekMessage(out m, IntPtr.Zero, 0, 0, 0);
        }
        private ToolTip playlistTip = new ToolTip();
        ContextMenuStrip rightClickMenuStrip;
        private int lastTipIndex = -1;
        public Form1()
        {
            drawing.InitScale();

            InitializeComponent();
            Shown += (s, e) =>
            {
                sizecheck();
                timeBeginPeriod(1);
                ResetClock();
                Program.formReady.Set();
                Application.Idle += OnIdle;
            };
            FormClosing += (s, e) =>
            {
                UnregisterHotKey(this.Handle, HK_PLAYPAUSE);
                UnregisterHotKey(this.Handle, HK_NEXT);
                UnregisterHotKey(this.Handle, HK_PREV);
                closing = true;
                Application.Idle -= OnIdle;
                timeEndPeriod(1);
                Renderer.Shutdown();
            };

            this.Resize += Form1_Resize;
            Renderer.Init(Handle, ClientSize.Width, ClientSize.Height);
            this.MouseClick += Form1_MouseClick;
            this.KeyDown += Form1_KeyDown;
            AllowDrop = true;
            this.DragEnter += Form1_DragEnter;
            this.DragDrop += Form1_DragDrop;
            this.MouseDown += Form1_MouseDown;
            this.MouseUp += Form1_MouseUp;
            this.MouseWheel += Form1_MouseWheel;
            playlistTip.InitialDelay = 600;
            playlistTip.ReshowDelay = 100;
            playlistTip.AutoPopDelay = 10000;
            wfplaylist = new ListBox();
            wfplaylist.Visible = false;
            wfplaylist.BorderStyle = BorderStyle.None;
            wfplaylist.DrawMode = DrawMode.OwnerDrawFixed;
            wfplaylist.ForeColor = Color.White;
            wfplaylist.BackColor = Program.btngray.Color;
            wfplaylist.Font = new Font(Program.arialfont, 16f);
            wfplaylist.ItemHeight = 28;
            wfplaylist.DrawItem += delegate(object s, DrawItemEventArgs ev)
            {
                if (ev.Index < 0) return;
                ev.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

                bool playing = ev.Index == player.playingIndex;
                bool selected = (ev.State & DrawItemState.Selected) != 0;

                Color bg = wfplaylist.BackColor;
                if (selected) bg = Color.FromArgb(60, 60, 60);
                if (playing) bg = Program.btnhover.Color;

                using (Brush bgBrush = new SolidBrush(bg))
                    ev.Graphics.FillRectangle(bgBrush, ev.Bounds);

                using (Brush fg = new SolidBrush(wfplaylist.ForeColor))
                {
                    float ty = ev.Bounds.Y + (ev.Bounds.Height - ev.Graphics.MeasureString("Ag", wfplaylist.Font).Height) / 2;
                    ev.Graphics.DrawString(wfplaylist.Items[ev.Index].ToString(), wfplaylist.Font, fg, ev.Bounds.X + 8, ty);
                }
            };
            wfplaylist.DoubleClick += delegate
            {
                int i = wfplaylist.SelectedIndex;
                IWMPPlaylist pl = player.wmplayer.currentPlaylist;
                if (i >= 0 && pl != null && i < pl.count)
                {
                    if (player.wmplayer.playState != WMPLib.WMPPlayState.wmppsTransitioning && player.wmplayer.playState != WMPLib.WMPPlayState.wmppsBuffering)
                    {
                        Program.loading = true;
                        player.wmplayer.controls.currentItem = pl.get_Item(i);
                        player.wmplayer.controls.play();
                    }
                }
            };
            wfplaylist.MouseMove += delegate(object s, MouseEventArgs ev)
            {
                int i = wfplaylist.IndexFromPoint(ev.Location);
                if (i == lastTipIndex) return;
                lastTipIndex = i;

                if (i >= 0 && i < wfplaylist.Items.Count)
                    playlistTip.SetToolTip(wfplaylist, wfplaylist.Items[i].ToString());
                else
                    playlistTip.SetToolTip(wfplaylist, null);
            };
            rightClickMenuStrip = new ContextMenuStrip();
            rightClickMenuStrip.Items.Add("Remove From PlayList");
            rightClickMenuStrip.Items[0].Tag = "r";
            rightClickMenuStrip.Items.Add("Move Up");
            rightClickMenuStrip.Items[1].Tag = "u";
            rightClickMenuStrip.Items.Add("Move Down");
            rightClickMenuStrip.Items[2].Tag = "d";
            rightClickMenuStrip.Items.Add("Open File Location");
            rightClickMenuStrip.Items[3].Tag = "o";
            rightClickMenuStrip.Items.Add("Add Song To PlayList");
            rightClickMenuStrip.Items[4].Tag = "a";
            rightClickMenuStrip.BackColor = Color.Black;
            rightClickMenuStrip.ForeColor = Color.White;
            rightClickMenuStrip.Renderer = new CustomMenuRenderer();
            rightClickMenuStrip.ItemClicked += rightClickMenuStrip_ItemClicked;
            wfplaylist.MouseUp += delegate(object s, MouseEventArgs e)
            {
                int i = wfplaylist.IndexFromPoint(e.Location);
                indexpressed = i;
                if (e.Button == MouseButtons.Right)
                {
                    if (i == -1)
                    {
                        rightClickMenuStrip.Items[0].Enabled = false;
                        rightClickMenuStrip.Items[1].Enabled = false;
                        rightClickMenuStrip.Items[2].Enabled = false;
                        rightClickMenuStrip.Items[3].Enabled = false;
                    }
                    else
                    {
                        rightClickMenuStrip.Items[0].Enabled = true;
                        rightClickMenuStrip.Items[1].Enabled = true;
                        rightClickMenuStrip.Items[2].Enabled = true;
                        rightClickMenuStrip.Items[3].Enabled = true;
                    }
                    rightClickMenuStrip.Show(this, new Point(e.Location.X + wfplaylist.Location.X, e.Location.Y + wfplaylist.Location.Y));
                }
            };
            wfplaylist.MouseLeave += delegate { lastTipIndex = -1; playlistTip.SetToolTip(wfplaylist, null); };
            this.Controls.Add(wfplaylist);
        }
        static int indexpressed = 0;
        void rightClickMenuStrip_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            switch((string)e.ClickedItem.Tag)
            {
                case "r":
                    IWMPMedia Media = player.wmplayer.currentPlaylist.get_Item(indexpressed);
                    player.wmplayer.currentPlaylist.removeItem(Media);
                    files = player.getlist();
                    updateplaylistui();
                    if (files.Count == 0)
                    {
                        Program.loading = false;
                    }
                    break;

                case "u":
                    player.wmplayer.currentPlaylist.moveItem(indexpressed, Math.Max(indexpressed - 1, 0));
                    files = player.getlist();
                    updateplaylistui();
                    break;

                case "d":
                    player.wmplayer.currentPlaylist.moveItem(indexpressed, Math.Min(indexpressed + 1, player.wmplayer.currentPlaylist.count - 1));
                    files = player.getlist();
                    updateplaylistui();
                    break;

                case "o":
                    IWMPMedia media = player.wmplayer.currentPlaylist.get_Item(indexpressed);
                    Process.Start("explorer.exe", "/select," + media.sourceURL);
                    break;

                case "a":
                    rightClickMenuStrip.Close();
                    var result = new List<string>();

                    using (OpenFileDialog dlg = new OpenFileDialog())
                    {
                        dlg.Title = "ADD FILES TO PLAYLIST";
                        dlg.Multiselect = true;
                        dlg.CheckFileExists = true;
                        dlg.Filter = "MUSIC FILES|*.mp3;*.wav;*.flac;*.ogg;*.m4a;*.aac;*.wma;*.opus|OTHER FILES|*.*";

                        if (dlg.ShowDialog() == DialogResult.OK)
                        {
                            result.AddRange(dlg.FileNames);
                            if (Path.GetExtension(result[0]).ToString().ToLower() == ".m3u" || Path.GetExtension(result[0]).ToString().ToLower() == ".wpl")
                            {
                                MessageBox.Show("cannot append playlist. Not supported");
                            }
                            else
                            {
                                files.AddRange(result);
                                foreach (string file in result)
                                {
                                    player.wmplayer.currentPlaylist.appendItem(player.wmplayer.newMedia(file));
                                }
                            }
                            updateplaylistui();
                        }
                    }
                    break;
            }
        }

        
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterHotKey(this.Handle, HK_PLAYPAUSE, 0, VK_MEDIA_PLAY_PAUSE);
            RegisterHotKey(this.Handle, HK_NEXT, 0, VK_MEDIA_NEXT_TRACK);
            RegisterHotKey(this.Handle, HK_PREV, 0, VK_MEDIA_PREV_TRACK);
            if (Environment.OSVersion.Platform == PlatformID.Win32NT && Environment.OSVersion.Version.Major >= 6)
            {
                SetDarkTitleBar(this.Handle, true);
                int pref = DWMWCP_DONOTROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
                int black = 0;
                DwmSetWindowAttribute(Handle, DWMWA_CAPTION_COLOR, ref black, sizeof(int));
            }
        }
        void Form1_MouseUp(object sender, MouseEventArgs e)
        {
            Program.mouseup(e);
        }

        void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            Program.mousedn(e);
        }
        void Form1_MouseWheel(object sender, MouseEventArgs e)
        {
            Program.mousewheel(e);
        }
        public List<string> files;
        void Form1_DragDrop(object sender, DragEventArgs e)
        {
            Program.tracktitle = "Loading...";
            Program.loading = true;
            string[] dropped = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (Path.GetExtension(dropped[0]).ToString().ToLower() == ".m3u" || Path.GetExtension(dropped[0]).ToString().ToLower() == ".wpl")
            {
                player.loadlist(dropped[0]);
                files = player.getlist();
            }
            else
            {
                files = ExpandPaths(dropped);

                if (files.Count == 0) return;

                IWMPPlaylist playlist = player.wmplayer.newPlaylist("drag and drop list", "");

                foreach (string file in files)
                {
                    playlist.appendItem(player.wmplayer.newMedia(file));
                }
                player.loadplaylist(playlist, true);
            }
            updateplaylistui();
        }
        public void updateplaylistui()
        {
            wfplaylist.BeginUpdate();
            wfplaylist.Items.Clear();
            int i = 0;
            foreach (string file in files)
            {
                string name = Path.GetFileNameWithoutExtension(file);
                /*IWMPMedia media=player.wmplayer.currentPlaylist.get_Item(i);
                if (media != null)
                {
                    string artist = player.getartist(media);
                    string title = player.gettitle(media);
                    if (artist != "Unknown artist")
                    {
                        name = artist + " - " + title;
                    }
                    else
                    {
                        name = title;
                    }
                }*/
                wfplaylist.Items.Add(name);
                i++;
            }
            wfplaylist.EndUpdate();
            centerplaylistui(player.playingIndex);
        }
        public void centerplaylistui(int index)
        {
            if (index < 0 || index >= wfplaylist.Items.Count) return;

            int visibleRows = wfplaylist.ClientSize.Height / wfplaylist.ItemHeight;
            int top = index - visibleRows / 2;

            int maxTop = Math.Max(0, wfplaylist.Items.Count - visibleRows);
            wfplaylist.TopIndex = Math.Max(0, Math.Min(top, maxTop));
        }
        public static readonly HashSet<string> AudioExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp3", ".wav", ".flac", ".ogg", ".m4a", ".aac", ".wma", ".opus"
        };

        public static List<string> ExpandPaths(string[] paths)
        {
            var result = new List<string>();

            foreach (string path in paths)
            {
                if (Directory.Exists(path))
                {
                    try
                    {
                        var inFolder = Directory
                            .EnumerateFiles(path, "*", SearchOption.AllDirectories)
                            .Where(f => AudioExtensions.Contains(Path.GetExtension(f)))
                            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

                        result.AddRange(inFolder);
                    }
                    catch (UnauthorizedAccessException) { }
                    catch (IOException) { }
                }
                else if (File.Exists(path))
                {
                    result.Add(path);
                }
            }

            return result;
        }
        public void frameschedulesnap()
        {
            nextFrameTime = renderClock.Elapsed.TotalSeconds;
        }
        void Form1_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }
        public ListBox wfplaylist;
        
        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.F1)
            {
                Program.debug = !Program.debug;
                e.Handled = true;
                e.SuppressKeyPress = true;
            }

            if (e.Control && e.KeyCode == Keys.F2)
            {
                if (renderpaused)
                {
                    Renderer.ResumeDraw();
                    renderpaused = false;
                    ResetClock();
                }
                else
                {
                    Renderer.Begin();
                    drawing.drawtextwithfont(this, "-Information-", 100, 64, Program.debugfont, 16);
                    drawing.drawtextwithfont(this, "rendering paused , press Ctrl + F2 to unpause", 100, 100, Program.debugfont,16);
                    Renderer.End();
                    Renderer.StopDraw();
                    renderpaused = true;
                }
            }
            if (e.Control && e.KeyCode == Keys.F3)
            {
                Program.loadasmdata();
                Program.minms = 99999999999;
                Program.maxms = 0;
                if (Program.debugform != null)
                {
                    Program.debugform.Focus();
                    return;
                }
                Program.debuglbl = new Label();
                Program.debuglbl.Font = new Font("Courier New", 16f);
                Program.debuglbl.ForeColor = Color.Magenta;
                Program.debugform = new Form();
                Program.debugform.Text = "debugform";
                Program.debugform.BackColor = Color.Black;
                Program.debugform.Controls.Add(Program.debuglbl);
                Program.debugform.Size = new Size(750, 500);
                Program.debugform.Icon = this.Icon;
                Program.debugform.Show();
                Program.debuglbl.Size = Program.debugform.ClientSize;
                Program.debugform.Resize += delegate(Object s, EventArgs es)
                {
                    Program.debuglbl.Size = Program.debugform.ClientSize;
                };
                Program.debugform.FormClosed += delegate(Object s, FormClosedEventArgs ea)
                {
                    Program.debugform.Dispose();
                    Program.debugform = null;
                    Program.debuglbl.Dispose();
                    Program.debuglbl = null;
                };
            }
            if (e.Control && e.KeyCode == Keys.F4)
            {
                Renderer.DebugWindow();
            }
        }

        void sizecheck()
        {
            if (this.ClientSize.Height < drawing.S(250) || this.ClientSize.Width < drawing.S(523))
            {
                this.ClientSize = new Size(drawing.S(522), drawing.S(249));
            }

            drawing.clientsize = new Size(drawing.U(this.ClientSize.Width), drawing.U(this.ClientSize.Height));
        }

        void Form1_MouseClick(object sender, MouseEventArgs e)
        {
            Program.mouseclick(e.Location.X,e.Location.Y,e.Button);
        }
        private FormWindowState previousstate = FormWindowState.Normal;
        void Form1_Resize(Object s,EventArgs e)
        {
            sizecheck();

            wfplaylist.Size = new Size(300, ClientSize.Height);
            wfplaylist.Location = new Point(ClientSize.Width + Program.listanimx, 0);
            if (WindowState == FormWindowState.Minimized)
            {
                if (!renderpaused)
                {
                    Renderer.StopDraw();
                    renderpaused = true;
                }
                return;
            }

            Renderer.Resize(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height));

            if (renderpaused)
            {
                Renderer.ResumeDraw();
                renderpaused = false;
                ResetClock();
            }

            previousstate = WindowState;
        }

        private void ResetClock()
        {
            lastRenderTime = renderClock.Elapsed.TotalSeconds;
            nextFrameTime = lastRenderTime;
        }

        private void OnIdle(object sender, EventArgs e)
        {
            while (!closing && !MessagePending())
            {
                if (renderpaused)
                {
                    WaitMessage();
                    continue;
                }

                double frameTime = 1.0 / Math.Max(1, renderfps);
                double now = renderClock.Elapsed.TotalSeconds;

                while ((nextFrameTime - now) > 0)
                {
                    if (MessagePending()) return;
                    if (nextFrameTime - now > 0.002) Thread.Sleep(1);
                    else Thread.Yield();
                    now = renderClock.Elapsed.TotalSeconds;
                }

                double dt = now - lastRenderTime;
                lastRenderTime = now;

                nextFrameTime += frameTime;
                if (now - nextFrameTime > frameTime)
                    nextFrameTime = now + frameTime;

                Point mouse = PointToClient(Cursor.Position);
                Program.update(mouse.X, mouse.Y, ClientRectangle.Contains(mouse));
                Renderer.Begin();
                Program.graphicsdraw(dt);
                Renderer.End();
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e) { }

        protected override void WndProc(ref Message m)
        {
            if ((m.Msg == WM_SYSKEYDOWN || m.Msg == WM_SYSKEYUP) && (Keys)(int)m.WParam == Keys.Menu)
            {
                //menu
                if (m.Msg == WM_SYSKEYUP)
                {
                    Program.altmenu = !Program.altmenu;
                    Program.altmenuopened = !Program.altmenu;
                    Program.listopen = false;
                    Program.listopened = true;
                    Program.aboutopen = false;
                    Program.aboutopened = true;
                }
                
                return;
            }

            if (m.Msg == WM_HOTKEY)
            {
                switch ((int)m.WParam)
                {
                    case HK_PLAYPAUSE: player.playpause(); break;
                    case HK_NEXT: Program.next(); break;
                    case HK_PREV: Program.previous(); break;
                }
                return;
            }

            if (m.Msg == WM_SYSCHAR)
                return;

            if (m.Msg == WM_SYSCOMMAND && ((int)m.WParam & 0xFFF0) == SC_KEYMENU)
                return;

            base.WndProc(ref m);
        }
    }
    public class CustomMenuRenderer : ToolStripProfessionalRenderer
    {
        public CustomMenuRenderer() : base(new CustomMenuColors()) { }
    }

    public class CustomMenuColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected
        {
            get { return Color.FromArgb(55, 55, 55); }
        }

        public override Color MenuItemSelectedGradientBegin
        {
            get { return Color.FromArgb(55, 55, 55); }
        }

        public override Color MenuItemSelectedGradientEnd
        {
            get { return Color.FromArgb(55, 55, 55); }
        }

        public override Color MenuItemBorder
        {
            get { return Program.btnhover.Color; }
        }
        public override Color ImageMarginGradientBegin
        {
            get { return Program.btnhover.Color; }
        }

        public override Color ImageMarginGradientMiddle
        {
            get { return Color.FromArgb(35, 35, 35); }
        }

        public override Color ImageMarginGradientEnd
        {
            get { return Color.FromArgb(35, 35, 35); }
        }
    }
}
