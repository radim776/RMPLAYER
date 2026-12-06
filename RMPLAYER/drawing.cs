using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;

namespace RMPLAYER
{
    class drawing
    {
        public static Font courier = new Font("Courier New", 16f);
        public static Font arial = new Font("Arial", 16f);
        public static Color defaultcolor = Color.White;
        public static Pen defaultpen = new Pen(Color.White);
        public static void drawtext(Form1 form, string s, float x, float y)
        {
            Renderer.DrawText(s, S(x), S(y), form.ClientSize.Width - x, form.ClientSize.Height - y, defaultcolor, 16);
        }
        public static void drawtext(Form1 form, string s, float x, float y, Color b)
        {
            Renderer.DrawText(s, x, y, form.ClientSize.Width - x, form.ClientSize.Height - y, b, 16);
        }
        public static void drawtextcached(Form1 form, string s, float x, float y, int id)
        {
            Renderer.DrawTextCached(s, S(x), S(y), form.ClientSize.Width - x, form.ClientSize.Height - y, defaultcolor, 16, id);
        }
        public static void drawtextcached(Form1 form, string s, float x, float y, int id, Color b)
        {
            Renderer.DrawTextCached(s, x, y, form.ClientSize.Width - x, form.ClientSize.Height - y, b, 16, id);
        }
        public static void drawtextwithfont(Form1 form, string s, float x, float y, string fontfile, int fontsize)
        {
            Renderer.DrawTextWithFont(s, x, y, form.ClientSize.Width - x, form.ClientSize.Height - y, fontfile, defaultcolor, fontsize);
        }
        public static void drawtextwithfont(Form1 form, string s, float x, float y, string fontfile, int fontsize,Color color)
        {
            Renderer.DrawTextWithFont(s, x, y, form.ClientSize.Width - x, form.ClientSize.Height - y, fontfile, color, fontsize);
        }
        public static void drawtextwithfont(Form1 form, string s, float x, float y, string fontfile, int fontsize, Color color, float w, float h)
        {
            Renderer.DrawTextWithFont(s, x, y, w, h, fontfile, color, fontsize);
        }
        public static void drawtextwithfontcached(Form1 form, string s, float x, float y, string fontfile, int fontsize, int id)
        {
            Renderer.DrawTextWithFontCached(s, S(x), S(y), form.ClientSize.Width - x, form.ClientSize.Height - y, fontfile, defaultcolor, So(fontsize), id);
        }
        public static void drawtextwithfontcached(Form1 form, string s, float x, float y, string fontfile, int fontsize, int id, Color color)
        {
            Renderer.DrawTextWithFontCached(s, S(x), S(y), form.ClientSize.Width - x, form.ClientSize.Height - y, fontfile, color, So(fontsize), id);
        }
        public static void drawtextwithfontcached(Form1 form, string s, float x, float y, string fontfile, int fontsize,int id, Color color, float w, float h)
        {
            Renderer.DrawTextWithFontCached(s, S(x), S(y), S(w), S(h), fontfile, color, So(fontsize), id);
        }
        public static SizeF measurefont(string text, int fontsize, string fontfile)
        {
            return Renderer.MeasureFont(text, fontsize, fontfile);
        }
        public static void drawrect(Form1 form, float x, float y, float w, float h, SolidBrush c)
        {
            Renderer.FillRect(S(x), S(y), S(w), S(h), c.Color);
        }
        public static void drawrect(Form1 form, float x, float y, float w, float h)
        {
            Renderer.FillRect(S(x), S(y), S(w), S(h), defaultcolor);
        }
        public static void drawimage(string file, float x, float y, float w, float h)
        {
            Renderer.DrawImage(file, S(x), S(y), S(w), S(h));
        }
        public static void drawbitmap(Bitmap bitmap, float x, float y, float w, float h) { Renderer.DrawBitmap(bitmap, x, y, w, h); }
        public static void setfps(int fps) { Renderer.SetFps(fps); }
        public static void stopdraw() { Renderer.StopDraw(); }
        public static void resumedraw() { Renderer.ResumeDraw(); }

        public static float scale = 1.0f;

        public static void InitScale()
        {
            using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero))
                scale = g.DpiX / 96f;
        }

        public static int S(int v) { return (int)Math.Round(v * scale); }
        public static int U(int v) { return (int)Math.Round(v / scale); }
        public static float S(float v) { return (float)Math.Round(v * scale); }
        public static float U(float v) { return (float)Math.Round(v / scale); }

        public static int So(int v) { return v; }

        public static Size clientsize = new Size(530, 280);
    }
}
