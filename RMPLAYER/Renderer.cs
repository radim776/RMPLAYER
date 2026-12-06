using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace RMPLAYER
{
    internal static class Renderer
    {
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)] static extern bool renderer_init(IntPtr hwnd, int width, int height);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_shutdown();
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_resize(int width, int height);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_setfps(int fps);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern int renderer_getfps();
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_stopdraw();
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_resumedraw();
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_begin();
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_end();
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_clear(uint color);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_fillrect(float x,float y,float w,float h,uint color);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)] static extern void renderer_drawimage(string file,float x,float y,float w,float h,uint tint);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_drawbitmap(IntPtr bitmap,float x,float y,float w,float h,uint tint);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)] static extern void renderer_drawtext(string text,float x,float y,float w,float h,uint color,int size);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)] static extern void renderer_drawtextcached(string text,float x,float y,float w,float h,uint color,int size,int id);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)] static extern void renderer_drawtextwithfont(string text,float x,float y,float w,float h,string fontFile,uint color,int size);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)] static extern void renderer_drawtextwithfontcached(string text,float x,float y,float w,float h,string fontFile,uint color,int size,int id);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)] static extern bool renderer_measurefont(string text,int size,string fontFile,out float width,out float height);
        [DllImport("render.dll", CallingConvention = CallingConvention.StdCall)] static extern void renderer_debugwindow();

        public static int FPS { get { return renderer_getfps(); } set { renderer_setfps(value); } }
        public static bool Init(IntPtr hwnd, int width, int height) { return renderer_init(hwnd, width, height); }
        public static void Shutdown() { renderer_shutdown(); }
        public static void Resize(int width, int height) { renderer_resize(width, height); }
        public static void SetFps(int fps) { FPS = fps; }
        public static void StopDraw() { renderer_stopdraw(); }
        public static void ResumeDraw() { renderer_resumedraw(); }
        public static void Begin() { renderer_begin(); }
        public static void End() { renderer_end(); }
        public static void Clear(Color color) { renderer_clear(ToArgb(color)); }
        public static void FillRect(float x, float y, float w, float h, Color color) { renderer_fillrect(x, y, w, h, ToArgb(color)); }
        public static void DrawImage(string file, float x, float y, float w, float h) { renderer_drawimage(file, x, y, w, h, 0xffffffff); }
        public static void DrawBitmap(Bitmap bitmap, float x, float y, float w, float h) { if (bitmap == null) return; IntPtr hbitmap = bitmap.GetHbitmap(); try { renderer_drawbitmap(hbitmap, x, y, w, h, 0xffffffff); } finally { DeleteObject(hbitmap); } }
        public static void DrawText(string text, float x, float y, float w, float h, Color color, int size) { renderer_drawtext(text, x, y, w, h, ToArgb(color), size); }
        public static void DrawTextCached(string text, float x, float y, float w, float h, Color color, int size, int id) { renderer_drawtextcached(text, x, y, w, h, ToArgb(color), size, id); }
        public static void DrawTextWithFont(string text, float x, float y, float w, float h, string fontFile, Color color, int size) { renderer_drawtextwithfont(text, x, y, w, h, fontFile, ToArgb(color), size); }
        public static void DrawTextWithFontCached(string text, float x, float y, float w, float h, string fontFile, Color color, int size, int id) { renderer_drawtextwithfontcached(text, x, y, w, h, fontFile, ToArgb(color), size,id); }
        public static SizeF MeasureFont(string text, int size, string fontFile) { float width, height; if (!renderer_measurefont(text, size, fontFile, out width, out height)) return SizeF.Empty; return new SizeF(width, height); }
        public static void DebugWindow() { renderer_debugwindow(); }
        static uint ToArgb(Color c) { return unchecked((uint)c.ToArgb()); }
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    }
}
