using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Runtime.InteropServices;
using WMPLib;

namespace RMPLAYER
{
    class player
    {
        public static int wmpstate = 0;
        public static WindowsMediaPlayer wmplayer;
        private static string filepath;
        private static long currentPositionMilliseconds;
        public static int playingIndex = -1;
        public static double currentPosition { get { return Interlocked.Read(ref currentPositionMilliseconds) / 1000.0; } }
        public static void updatePositionCache()
        {
            if (wmplayer == null) return;
            try { Interlocked.Exchange(ref currentPositionMilliseconds, (long)(wmplayer.controls.currentPosition * 1000.0)); }
            catch (COMException) { }
        }
        public static void init()
        {
            wmplayer = new WindowsMediaPlayer();
            wmplayer.PlayStateChange += wmplayer_PlayStateChange;
            setvol(Program.volume);
            Program.wmpready.Set();
        }

        static void wmplayer_PlayStateChange(int NewState)
        {
            wmpstate = NewState;
            switch ((WMPPlayState)NewState)
            {
                case WMPPlayState.wmppsReady:
                case WMPPlayState.wmppsPlaying:
                    Program.loading = false;
                    Program.tracktitle = gettitle();
                    Program.trackartis = getartist();
                    Program.titlesize = drawing.measurefont(Program.tracktitle, 24, Program.segoefont);
                    Program.artissize = drawing.measurefont(Program.trackartis, 16, Program.segoefont);
                    if (wmplayer.currentMedia != null)
                    {
                        Program.progressmax = (int)wmplayer.currentMedia.duration;
                    }
                    if ((WMPPlayState)wmpstate == WMPPlayState.wmppsPlaying)
                    {
                        Program.playing = true;
                    }
                    break;
                case WMPPlayState.wmppsBuffering:
                case WMPPlayState.wmppsWaiting:
                case WMPPlayState.wmppsTransitioning:
                    Program.loading = true;
                    break;
                case WMPPlayState.wmppsPaused:
                case WMPPlayState.wmppsStopped:
                    Program.loading = false;
                    Program.playing = false;
                    break;
                default:
                    //Program.tracktitle = ((WMPPlayState)NewState).ToString();
                    break;
            }
        }
        public static string tformat(double seconds)
        {
            TimeSpan ts = TimeSpan.FromSeconds(seconds);
            return string.Format("{0:00}:{1:00}", (int)ts.TotalMinutes, ts.Seconds);
        }
        public static void seekto(double seek)
        {
            wmplayer.controls.currentPosition = seek;
            Interlocked.Exchange(ref currentPositionMilliseconds, (long)(seek * 1000.0));
        }
        public static int playervol = Program.volume;
        public static void setvol(int vol)
        {
            wmplayer.settings.volume = vol;
            playervol = vol;
        }
        public static void mute(bool m)
        {
            wmplayer.settings.mute = m;
        }
        public static bool mute()
        {
            return wmplayer.settings.mute;
        }
        public static void loadplaylist(IWMPPlaylist list, bool play = false)
        {
            wmplayer.currentPlaylist = list;
            if (play)
            {
                wmplayer.controls.play();
            }
        }
        public static void addtolist(string path)
        {
            IWMPMedia media = wmplayer.newMedia(path);
            wmplayer.currentPlaylist.appendItem(media);
        }
        public static string gettitle()
        {
            if (wmplayer != null && ((WMPPlayState)wmpstate == WMPPlayState.wmppsReady || (WMPPlayState)wmpstate == WMPPlayState.wmppsPlaying))
            {
                IWMPMedia media = wmplayer.currentMedia;
                if (media != null)
                {
                    string title = media.getItemInfo("Title");
                    if (!string.IsNullOrEmpty(title))
                    {
                        return title;
                    }
                    else
                    {
                        return System.IO.Path.GetFileNameWithoutExtension(filepath);
                    }
                }
                else
                {
                    return System.IO.Path.GetFileNameWithoutExtension(filepath);
                }
            }
            else
            {
                return System.IO.Path.GetFileNameWithoutExtension(filepath);
            }
            
        }
        public static string gettitle(IWMPMedia media)
        {
            if (wmplayer != null && ((WMPPlayState)wmpstate == WMPPlayState.wmppsReady || (WMPPlayState)wmpstate == WMPPlayState.wmppsPlaying))
            {
                if (media != null)
                {
                    string title = media.getItemInfo("Title");
                    if (!string.IsNullOrEmpty(title))
                    {
                        return title;
                    }
                    else
                    {
                        return System.IO.Path.GetFileNameWithoutExtension(filepath);
                    }
                }
                else
                {
                    return System.IO.Path.GetFileNameWithoutExtension(filepath);
                }
            }
            else
            {
                return System.IO.Path.GetFileNameWithoutExtension(filepath);
            }

        }
        public static string getartist()
        {
            if (wmplayer != null && ((WMPPlayState)wmpstate == WMPPlayState.wmppsReady || (WMPPlayState)wmpstate == WMPPlayState.wmppsPlaying))
            {
                IWMPMedia media = wmplayer.currentMedia;
                if (media != null)
                {
                    string title = media.getItemInfo("Author");
                    if (!string.IsNullOrEmpty(title))
                    {
                        return title;
                    }
                    else
                    {
                        return "Unknown artist";
                    }
                }
                else
                {
                    return "Unknown artist";
                }
            }
            else
            {
                return "Unknown artist";
            }

        }
        public static string getartist(IWMPMedia media)
        {
            if (wmplayer != null && ((WMPPlayState)wmpstate == WMPPlayState.wmppsReady || (WMPPlayState)wmpstate == WMPPlayState.wmppsPlaying))
            {
                if (media != null)
                {
                    string title = media.getItemInfo("Author");
                    if (!string.IsNullOrEmpty(title))
                    {
                        return title;
                    }
                    else
                    {
                        return "Unknown artist";
                    }
                }
                else
                {
                    return "Unknown artist";
                }
            }
            else
            {
                return "Unknown artist";
            }

        }
        public static bool playpause()
        {
            if (wmplayer.playState == WMPPlayState.wmppsPlaying)
            {
                wmplayer.controls.pause();
                return false;
            }
            else if (wmplayer.playState == WMPPlayState.wmppsPaused || wmplayer.playState == WMPPlayState.wmppsStopped || wmplayer.playState == WMPPlayState.wmppsReady)
            {
                wmplayer.controls.play();
                return true;
            }
            return false;
        }
        public static void next()
        {
            if (wmplayer != null && ((WMPPlayState)wmpstate == WMPPlayState.wmppsReady || (WMPPlayState)wmpstate == WMPPlayState.wmppsPlaying))
            {
                wmplayer.controls.next();
            }
        }
        public static void previous()
        {
            if (wmplayer != null && ((WMPPlayState)wmpstate == WMPPlayState.wmppsReady || (WMPPlayState)wmpstate == WMPPlayState.wmppsPlaying))
            {
                wmplayer.controls.previous();
            }
        }
        public static bool shuffle()
        {
            return wmplayer.settings.getMode("shuffle");
        }
        public static void shuffle(bool enable)
        {
            wmplayer.settings.setMode("shuffle", enable);
        }
        public static bool getplaystate()
        {
            if (wmplayer.playState == WMPPlayState.wmppsPlaying)
            {
                return true;
            }
            else if (wmplayer.playState == WMPPlayState.wmppsPaused)
            {
                return false;
            }
            return false;
        }
        public static bool loadsong(string path)
        {
            if(!System.IO.File.Exists(path))
            {
                return false;
            }
            wmplayer.URL = path;
            filepath = path;
            return true;
        }
        public static bool loadlist(string path)
        {
            if (!System.IO.File.Exists(path))
            {
                return false;
            }
            IWMPPlaylist playlist = player.wmplayer.newPlaylist(System.IO.Path.GetFileNameWithoutExtension(path), path);
            wmplayer.currentPlaylist = playlist;
            filepath = wmplayer.currentMedia.sourceURL;
            return true;
        }
        public static List<string> getlist()
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                try
                {
                    List<string> urls = new List<string>();
                    IWMPPlaylist list = wmplayer.currentPlaylist;
                    if (list == null) return urls;

                    int count = list.count;
                    for (int i = 0; i < count; i++)
                    {
                        IWMPMedia item = list.get_Item(i);
                        if (item != null && !string.IsNullOrEmpty(item.sourceURL))
                            urls.Add(item.sourceURL);
                    }
                    return urls;
                }
                catch (COMException ex)
                {
                    if ((uint)ex.ErrorCode != 0x80010001)
                        throw;

                    //Application.DoEvents();
                    System.Threading.Thread.Sleep(50);
                }
            }
            return new List<string>();
        }

        public static void close()
        {
            wmplayer.close();
        }
    }
}
