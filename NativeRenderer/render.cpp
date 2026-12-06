#include <windows.h>
#include <d3d9.h>
#include <gdiplus.h>
#include <string>
#include <vector>
#include <map>
#include <cstring>

#pragma comment(lib, "d3d9.lib")
#pragma comment(lib, "gdiplus.lib")
using namespace Gdiplus;

struct Vertex { float x, y, z, rhw; D3DCOLOR color; float u, v; };
static const DWORD FVF = D3DFVF_XYZRHW | D3DFVF_DIFFUSE | D3DFVF_TEX1;
static HWND g_hwnd; static IDirect3D9* g_d3d; static IDirect3DDevice9* g_device;
static int g_width, g_height, g_fps = 30; static bool g_drawing = true; static ULONG_PTR g_gdip;
static std::map<std::wstring, IDirect3DTexture9*> g_imageCache;
struct CachedFont { PrivateFontCollection* collection; FontFamily* family; };
static std::map<std::wstring, CachedFont*> g_fontCache;

// Cache for pre-rendered text, keyed by caller-supplied id.
struct CachedText {
    std::wstring text;
    std::wstring fontFile;
    float w, h;
    unsigned int color;
    int size;
    IDirect3DTexture9* tex;
};
static std::map<int, CachedText> g_textCache;

static D3DPRESENT_PARAMETERS g_pp;
static bool g_lost = false;
// Set when the initial device creation fails. This remains set until the
// process exits so a missing/broken graphics driver cannot trigger retries.
static bool g_graphicsInitFailed = false;

static void reportGraphicsFailure(HRESULT hr) {
    if (g_graphicsInitFailed) return;
    g_graphicsInitFailed = true;
    wchar_t message[256];
    wsprintfW(message, L"Couldn\u2019t initialize graphics (0x%08X). A graphics driver may be missing.",
        (unsigned int)hr);
    MessageBoxW(g_hwnd, message, L"Renderer", MB_OK | MB_ICONERROR);
}

static void release(IDirect3DTexture9*& t) { if (t) { t->Release(); t = 0; } }
static void clearImageCache() {
    for (std::map<std::wstring, IDirect3DTexture9*>::iterator it = g_imageCache.begin(); it != g_imageCache.end(); ++it) {
        release(it->second);
    }
    g_imageCache.clear();
}
static void clearTextCache() {
    for (std::map<int, CachedText>::iterator it = g_textCache.begin(); it != g_textCache.end(); ++it) {
        release(it->second.tex);
    }
    g_textCache.clear();
}
static void clearFontCache() {
    for (std::map<std::wstring, CachedFont*>::iterator it = g_fontCache.begin(); it != g_fontCache.end(); ++it) {
        delete [] it->second->family;
        delete it->second->collection;
        delete it->second;
    }
    g_fontCache.clear();
}
static FontFamily* getCachedFont(const wchar_t* fontFile) {
    if (!fontFile || !fontFile[0]) return 0;
    std::wstring path(fontFile);
    std::map<std::wstring, CachedFont*>::iterator cached = g_fontCache.find(path);
    if (cached != g_fontCache.end()) return cached->second->family;
    CachedFont* font = new CachedFont();
    font->collection = new PrivateFontCollection();
    if (font->collection->AddFontFile(fontFile) != Ok) { delete font->collection; delete font; return 0; }
    INT count = 0;
    font->family = new FontFamily[1];
    if (font->collection->GetFamilies(1, font->family, &count) != Ok || count == 0) {
        delete [] font->family; delete font->collection; delete font; return 0;
    }
    g_fontCache[path] = font;
    return font->family;
}
static void fillPP(int w, int h) {
    ZeroMemory(&g_pp, sizeof(g_pp));
    g_pp.Windowed = TRUE;
    g_pp.SwapEffect = D3DSWAPEFFECT_DISCARD;
    g_pp.hDeviceWindow = g_hwnd;
    g_pp.BackBufferFormat = D3DFMT_X8R8G8B8;
    g_pp.BackBufferWidth = (UINT)max(1, w);
    g_pp.BackBufferHeight = (UINT)max(1, h);
    g_pp.PresentationInterval = D3DPRESENT_INTERVAL_IMMEDIATE;
}
static bool createDevice() {
    if (g_graphicsInitFailed) return false;
    g_d3d = Direct3DCreate9(D3D_SDK_VERSION);
    if (!g_d3d) {
        reportGraphicsFailure(E_FAIL);
        return false;
    }
    fillPP(g_width, g_height);
    HRESULT hr = g_d3d->CreateDevice(D3DADAPTER_DEFAULT, D3DDEVTYPE_HAL, g_hwnd,
        D3DCREATE_SOFTWARE_VERTEXPROCESSING, &g_pp, &g_device);
    if (FAILED(hr)) {
        reportGraphicsFailure(hr);
        if (g_device) { g_device->Release(); g_device = 0; }
        g_d3d->Release(); g_d3d = 0;
        return false;
    }
    return true;
}
static bool checkDevice() {
    if (g_graphicsInitFailed || !g_device) return false;
    HRESULT hr = g_device->TestCooperativeLevel();
    if (hr == D3D_OK) { g_lost = false; return true; }
    g_lost = true;
    if (hr == D3DERR_DEVICENOTRESET) {
        fillPP(g_width, g_height);
        HRESULT resetHr = g_device->Reset(&g_pp);
        if (SUCCEEDED(resetHr)) g_lost = false;
        else reportGraphicsFailure(resetHr);
    }
    return !g_lost;
}
static void drawQuad(float x, float y, float w, float h, D3DCOLOR color, IDirect3DTexture9* texture, float u2 = 1, float v2 = 1, bool premul = true) {
    if (!g_device || !g_drawing) return;
    Vertex q[4] = {{x-.5f,y-.5f,0,1,color,0,0},{x+w-.5f,y-.5f,0,1,color,u2,0},{x-.5f,y+h-.5f,0,1,color,0,v2},{x+w-.5f,y+h-.5f,0,1,color,u2,v2}};
    g_device->SetRenderState(D3DRS_ALPHABLENDENABLE, TRUE);
    g_device->SetRenderState(D3DRS_SRCBLEND, premul ? D3DBLEND_ONE : D3DBLEND_SRCALPHA);
    g_device->SetRenderState(D3DRS_DESTBLEND, D3DBLEND_INVSRCALPHA);
    g_device->SetSamplerState(0, D3DSAMP_MINFILTER, D3DTEXF_LINEAR);
    g_device->SetSamplerState(0, D3DSAMP_MAGFILTER, D3DTEXF_LINEAR);
    g_device->SetTexture(0, texture); g_device->SetFVF(FVF); g_device->DrawPrimitiveUP(D3DPT_TRIANGLESTRIP, 2, q, sizeof(Vertex));
}
static bool bitmapTexture(Bitmap* bitmap, IDirect3DTexture9** out) {
    if (!g_device || !bitmap || bitmap->GetWidth() == 0 || bitmap->GetHeight() == 0) return false;
    UINT w = bitmap->GetWidth(), h = bitmap->GetHeight();
    if (FAILED(g_device->CreateTexture(w, h, 1, 0, D3DFMT_A8R8G8B8, D3DPOOL_MANAGED, out, 0))) return false;
    D3DLOCKED_RECT lr; if (FAILED((*out)->LockRect(0, &lr, 0, 0))) { release(*out); return false; }
    BitmapData bd; Rect r(0,0,w,h); if (bitmap->LockBits(&r, ImageLockModeRead, PixelFormat32bppPARGB, &bd) != Ok) { (*out)->UnlockRect(0); release(*out); return false; }
    for (UINT y=0; y<h; ++y) memcpy((BYTE*)lr.pBits + y*lr.Pitch, (BYTE*)bd.Scan0 + y*bd.Stride, w*4);
    bitmap->UnlockBits(&bd); (*out)->UnlockRect(0); return true;
}
static D3DCOLOR argb(unsigned int c) { return D3DCOLOR_ARGB((c>>24)&255,(c>>16)&255,(c>>8)&255,c&255); }

static IDirect3DTexture9* makeTextTexture(const wchar_t* text, float w, float h, const FontFamily* family, unsigned int color, int size) {
    Bitmap b((UINT)max(1,(int)w), (UINT)max(1,(int)h), PixelFormat32bppPARGB);
    {
        Graphics gr(&b);
        gr.SetTextRenderingHint(TextRenderingHintAntiAlias);
        SolidBrush brush(argb(color));
        Font font(family, (REAL)size, FontStyleRegular, UnitPoint);
        RectF r(0, 0, w, h);
        gr.DrawString(text, -1, &font, r, 0, &brush);
    }
    IDirect3DTexture9* t = 0;
    if (!bitmapTexture(&b, &t)) return 0;
    return t;
}

// Shared implementation for the cached text functions. fontFile may be null/empty for default Arial.
static void drawTextCachedImpl(const wchar_t* text, float x, float y, float w, float h, const wchar_t* fontFile, unsigned int color, int size, int id) {
    if (!g_drawing || !text || !g_device) return;

    std::wstring fontPath = (fontFile && fontFile[0]) ? fontFile : L"";
    IDirect3DTexture9* tex = 0;

    std::map<int, CachedText>::iterator it = g_textCache.find(id);
    if (it != g_textCache.end()) {
        CachedText& c = it->second;
        if (c.tex && c.w == w && c.h == h && c.color == color && c.size == size &&
            c.text == text && c.fontFile == fontPath) {
            tex = c.tex;
        }
    }

    if (!tex) {
        const FontFamily* family = 0;
        FontFamily arial(L"Arial");
        if (fontPath.empty()) family = &arial;
        else family = getCachedFont(fontPath.c_str());

        if (it != g_textCache.end()) { release(it->second.tex); g_textCache.erase(it); }
        if (!family) return;

        tex = makeTextTexture(text, w, h, family, color, size);
        if (!tex) return;

        CachedText c;
        c.text = text; c.fontFile = fontPath; c.w = w; c.h = h; c.color = color; c.size = size; c.tex = tex;
        g_textCache[id] = c;
    }

    drawQuad(x, y, w, h, D3DCOLOR_XRGB(255,255,255), tex);
}

// ---------------------------------------------------------------------------
// Debug cache viewer. Only compiled in Debug builds (_DEBUG / DEBUG defined).
// Opens a window listing the text, image and font caches with thumbnails
// and memory usage. It refreshes every 500 ms. The window lives on the thread
// that calls renderer_debugwindow(), so that thread must pump messages
// (your host window's message loop already does).
// ---------------------------------------------------------------------------
#if defined(_DEBUG) || defined(DEBUG)
#define RENDERER_DEBUG_UI 1
#endif

#ifdef RENDERER_DEBUG_UI
#include <cstdarg>
#include <cwchar>

static HWND g_dbgWnd = 0;
static HFONT g_dbgFont = 0;
static int g_dbgScroll = 0, g_dbgContentH = 0;
static const int DBG_THUMB_W = 200, DBG_THUMB_H = 64, DBG_ROW_H = 76, DBG_FONT_ROW_H = 40, DBG_PAD = 8;

static size_t dbgTexBytes(IDirect3DTexture9* t) {
    if (!t) return 0;
    D3DSURFACE_DESC d;
    if (FAILED(t->GetLevelDesc(0, &d))) return 0;
    return (size_t)d.Width * d.Height * 4; // A8R8G8B8, 1 mip level
}
static size_t dbgFileSize(const std::wstring& path) {
    WIN32_FILE_ATTRIBUTE_DATA fa;
    if (!GetFileAttributesExW(path.c_str(), GetFileExInfoStandard, &fa)) return 0;
    return (size_t)(((unsigned long long)fa.nFileSizeHigh << 32) | fa.nFileSizeLow);
}
static void dbgKiB(wchar_t* buf, size_t bytes) { _snwprintf(buf, 31, L"%.1f KiB", bytes / 1024.0); buf[31] = 0; }
static void dbgf(HDC dc, int x, int y, COLORREF c, const wchar_t* fmt, ...) {
    wchar_t buf[512];
    va_list ap; va_start(ap, fmt);
    _vsnwprintf(buf, 511, fmt, ap);
    va_end(ap);
    buf[511] = 0;
    SetTextColor(dc, c);
    TextOutW(dc, x, y, buf, (int)wcslen(buf));
}

// Draws a texture scaled down to fit the thumbnail box (never upscaled), over a checkerboard.
static void dbgThumb(HDC dc, IDirect3DTexture9* t, int x, int y) {
    HBRUSH fb = CreateSolidBrush(RGB(90, 90, 90));
    RECT fr = { x - 1, y - 1, x + DBG_THUMB_W + 1, y + DBG_THUMB_H + 1 };
    FrameRect(dc, &fr, fb); DeleteObject(fb);
    if (!t) return;
    D3DSURFACE_DESC d;
    if (FAILED(t->GetLevelDesc(0, &d)) || !d.Width || !d.Height) return;
    D3DLOCKED_RECT lr;
    if (FAILED(t->LockRect(0, &lr, 0, D3DLOCK_READONLY))) return;

    float sx = (float)DBG_THUMB_W / d.Width, sy = (float)DBG_THUMB_H / d.Height, s = 1.0f;
    if (sx < s) s = sx;
    if (sy < s) s = sy;
    int dw = (int)(d.Width * s), dh = (int)(d.Height * s);
    if (dw < 1) dw = 1;
    if (dh < 1) dh = 1;

    std::vector<DWORD> px((size_t)dw * dh);
    for (int j = 0; j < dh; ++j) {
        int srcY = (int)((long long)j * d.Height / dh);
        const DWORD* row = (const DWORD*)((const BYTE*)lr.pBits + (size_t)srcY * lr.Pitch);
        for (int i = 0; i < dw; ++i) {
            int srcX = (int)((long long)i * d.Width / dw);
            DWORD p = row[srcX];
            DWORD inv = 255 - (p >> 24);
            DWORD bg = (((i >> 3) + (j >> 3)) & 1) ? 0x50 : 0x38;
            DWORD r = ((p >> 16) & 255) + bg * inv / 255;
            DWORD g = ((p >> 8) & 255) + bg * inv / 255;
            DWORD b = (p & 255) + bg * inv / 255;
            if (r > 255) r = 255;
            if (g > 255) g = 255;
            if (b > 255) b = 255;
            px[(size_t)j * dw + i] = (r << 16) | (g << 8) | b;
        }
    }
    t->UnlockRect(0);

    BITMAPINFO bi; ZeroMemory(&bi, sizeof(bi));
    bi.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
    bi.bmiHeader.biWidth = dw;
    bi.bmiHeader.biHeight = -dh; // top-down
    bi.bmiHeader.biPlanes = 1;
    bi.bmiHeader.biBitCount = 32;
    bi.bmiHeader.biCompression = BI_RGB;
    SetDIBitsToDevice(dc, x, y, dw, dh, 0, 0, 0, dh, &px[0], &bi, DIB_RGB_COLORS);
}

// Paints everything into dc, returns total content height.
static int dbgPaint(HDC dc, int cw, int ch, int scroll) {
    HBRUSH bg = CreateSolidBrush(RGB(28, 28, 28));
    RECT all = { 0, 0, cw, ch };
    FillRect(dc, &all, bg); DeleteObject(bg);
    SetBkMode(dc, TRANSPARENT);
    HGDIOBJ oldFont = SelectObject(dc, g_dbgFont);

    const COLORREF WHITE = RGB(235, 235, 235), BLUE = RGB(120, 180, 255), GRAY = RGB(150, 150, 150), YEL = RGB(230, 210, 120);
    wchar_t mem[32];

    // Totals
    size_t textBytes = 0, imgBytes = 0, fontBytes = 0;
    for (std::map<int, CachedText>::iterator it = g_textCache.begin(); it != g_textCache.end(); ++it)
        textBytes += dbgTexBytes(it->second.tex);
    for (std::map<std::wstring, IDirect3DTexture9*>::iterator it = g_imageCache.begin(); it != g_imageCache.end(); ++it)
        imgBytes += dbgTexBytes(it->second);
    for (std::map<std::wstring, CachedFont*>::iterator it = g_fontCache.begin(); it != g_fontCache.end(); ++it)
        fontBytes += dbgFileSize(it->first);

    int y = DBG_PAD - scroll;
    dbgKiB(mem, textBytes + imgBytes + fontBytes);
    dbgf(dc, DBG_PAD, y, WHITE, L"TOTAL: %ls   (text %d, images %d, fonts %d)",
        mem, (int)g_textCache.size(), (int)g_imageCache.size(), (int)g_fontCache.size());
    y += 20;
    dbgf(dc, DBG_PAD, y, GRAY, L"Texture sizes are raw pixel data (w*h*4). Font size = font file size on disk.");
    y += 28;

    const int textX = DBG_PAD + DBG_THUMB_W + 14;

    // Text cache
    dbgKiB(mem, textBytes);
    dbgf(dc, DBG_PAD, y, BLUE, L"=== TEXT CACHE: %d entries, %ls ===", (int)g_textCache.size(), mem);
    y += 24;
    if (g_textCache.empty()) { dbgf(dc, DBG_PAD, y, GRAY, L"(empty)"); y += 22; }
    for (std::map<int, CachedText>::iterator it = g_textCache.begin(); it != g_textCache.end(); ++it) {
        const CachedText& c = it->second;
        if (y + DBG_ROW_H > 0 && y < ch) {
            dbgThumb(dc, c.tex, DBG_PAD, y + 4);
            wchar_t prev[52]; size_t n = 0;
            const wchar_t* s = c.text.c_str();
            for (; s[n] && n < 48; ++n) prev[n] = (s[n] == L'\r' || s[n] == L'\n') ? L' ' : s[n];
            prev[n] = 0;
            dbgKiB(mem, dbgTexBytes(c.tex));
            dbgf(dc, textX, y + 4, WHITE, L"id %d   \"%ls%ls\"", it->first, prev, c.text.size() > 48 ? L"..." : L"");
            dbgf(dc, textX, y + 22, YEL, L"size %d   color 0x%08X   box %.0fx%.0f   mem %ls",
                c.size, c.color, c.w, c.h, mem);
            dbgf(dc, textX, y + 40, GRAY, L"font: %ls", c.fontFile.empty() ? L"Arial (default)" : c.fontFile.c_str());
        }
        y += DBG_ROW_H;
    }
    y += 10;

    // Image cache
    dbgKiB(mem, imgBytes);
    dbgf(dc, DBG_PAD, y, BLUE, L"=== IMAGE CACHE: %d entries, %ls ===", (int)g_imageCache.size(), mem);
    y += 24;
    if (g_imageCache.empty()) { dbgf(dc, DBG_PAD, y, GRAY, L"(empty)"); y += 22; }
    for (std::map<std::wstring, IDirect3DTexture9*>::iterator it = g_imageCache.begin(); it != g_imageCache.end(); ++it) {
        if (y + DBG_ROW_H > 0 && y < ch) {
            dbgThumb(dc, it->second, DBG_PAD, y + 4);
            D3DSURFACE_DESC d; ZeroMemory(&d, sizeof(d));
            if (it->second) it->second->GetLevelDesc(0, &d);
            dbgKiB(mem, dbgTexBytes(it->second));
            dbgf(dc, textX, y + 4, WHITE, L"%ls", it->first.c_str());
            dbgf(dc, textX, y + 22, YEL, L"%ux%u   mem %ls", d.Width, d.Height, mem);
        }
        y += DBG_ROW_H;
    }
    y += 10;

    // Font cache
    dbgKiB(mem, fontBytes);
    dbgf(dc, DBG_PAD, y, BLUE, L"=== FONT CACHE: %d entries, %ls ===", (int)g_fontCache.size(), mem);
    y += 24;
    if (g_fontCache.empty()) { dbgf(dc, DBG_PAD, y, GRAY, L"(empty)"); y += 22; }
    for (std::map<std::wstring, CachedFont*>::iterator it = g_fontCache.begin(); it != g_fontCache.end(); ++it) {
        if (y + DBG_FONT_ROW_H > 0 && y < ch) {
            WCHAR name[LF_FACESIZE]; name[0] = 0;
            if (it->second && it->second->family) it->second->family->GetFamilyName(name);
            dbgKiB(mem, dbgFileSize(it->first));
            dbgf(dc, DBG_PAD, y, WHITE, L"%ls", it->first.c_str());
            dbgf(dc, DBG_PAD, y + 18, YEL, L"family \"%ls\"   file %ls", name, mem);
        }
        y += DBG_FONT_ROW_H;
    }
    y += DBG_PAD;

    SelectObject(dc, oldFont);
    return y + scroll;
}

static void dbgClampScroll(HWND hwnd) {
    RECT rc; GetClientRect(hwnd, &rc);
    int maxScroll = g_dbgContentH - (rc.bottom - rc.top);
    if (maxScroll < 0) maxScroll = 0;
    if (g_dbgScroll > maxScroll) g_dbgScroll = maxScroll;
    if (g_dbgScroll < 0) g_dbgScroll = 0;
}

static LRESULT CALLBACK dbgWndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    switch (msg) {
    case WM_TIMER:
        InvalidateRect(hwnd, 0, FALSE);
        return 0;
    case WM_SIZE:
        InvalidateRect(hwnd, 0, FALSE);
        return 0;
    case WM_ERASEBKGND:
        return 1;
    case WM_MOUSEWHEEL:
        g_dbgScroll -= GET_WHEEL_DELTA_WPARAM(wp) * 40 / WHEEL_DELTA;
        dbgClampScroll(hwnd);
        InvalidateRect(hwnd, 0, FALSE);
        return 0;
    case WM_VSCROLL: {
        SCROLLINFO si; ZeroMemory(&si, sizeof(si));
        si.cbSize = sizeof(si); si.fMask = SIF_ALL;
        GetScrollInfo(hwnd, SB_VERT, &si);
        switch (LOWORD(wp)) {
        case SB_LINEUP: g_dbgScroll -= 30; break;
        case SB_LINEDOWN: g_dbgScroll += 30; break;
        case SB_PAGEUP: g_dbgScroll -= (int)si.nPage; break;
        case SB_PAGEDOWN: g_dbgScroll += (int)si.nPage; break;
        case SB_THUMBTRACK: g_dbgScroll = si.nTrackPos; break;
        }
        dbgClampScroll(hwnd);
        InvalidateRect(hwnd, 0, FALSE);
        return 0;
    }
    case WM_PAINT: {
        PAINTSTRUCT ps;
        HDC hdc = BeginPaint(hwnd, &ps);
        RECT rc; GetClientRect(hwnd, &rc);
        int w = rc.right - rc.left, h = rc.bottom - rc.top;
        if (w > 0 && h > 0) {
            HDC mdc = CreateCompatibleDC(hdc);
            HBITMAP bmp = CreateCompatibleBitmap(hdc, w, h);
            HGDIOBJ old = SelectObject(mdc, bmp);
            g_dbgContentH = dbgPaint(mdc, w, h, g_dbgScroll);
            BitBlt(hdc, 0, 0, w, h, mdc, 0, 0, SRCCOPY);
            SelectObject(mdc, old); DeleteObject(bmp); DeleteDC(mdc);

            dbgClampScroll(hwnd);
            SCROLLINFO si; ZeroMemory(&si, sizeof(si));
            si.cbSize = sizeof(si);
            si.fMask = SIF_RANGE | SIF_PAGE | SIF_POS;
            si.nMin = 0; si.nMax = g_dbgContentH > 0 ? g_dbgContentH - 1 : 0;
            si.nPage = h; si.nPos = g_dbgScroll;
            SetScrollInfo(hwnd, SB_VERT, &si, TRUE);
        }
        EndPaint(hwnd, &ps);
        return 0;
    }
    case WM_DESTROY:
        KillTimer(hwnd, 1);
        if (g_dbgFont) { DeleteObject(g_dbgFont); g_dbgFont = 0; }
        g_dbgWnd = 0;
        return 0;
    }
    return DefWindowProcW(hwnd, msg, wp, lp);
}

// Opens (or focuses) the cache debug window. Debug builds only.
extern "C" __declspec(dllexport) void __stdcall renderer_debugwindow() {
    if (g_dbgWnd) { ShowWindow(g_dbgWnd, SW_RESTORE); SetForegroundWindow(g_dbgWnd); return; }
    static bool registered = false;
    HINSTANCE hi = GetModuleHandleW(0);
    if (!registered) {
        WNDCLASSEXW wc; ZeroMemory(&wc, sizeof(wc));
        wc.cbSize = sizeof(wc);
        wc.style = CS_HREDRAW | CS_VREDRAW;
        wc.lpfnWndProc = dbgWndProc;
        wc.hInstance = hi;
        wc.hCursor = LoadCursor(0, IDC_ARROW);
        wc.lpszClassName = L"RendererDebugCacheWnd";
        if (!RegisterClassExW(&wc)) return;
        registered = true;
    }
    g_dbgFont = CreateFontW(-14, 0, 0, 0, FW_NORMAL, 0, 0, 0, DEFAULT_CHARSET, OUT_DEFAULT_PRECIS,
        CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY, FIXED_PITCH | FF_MODERN, L"Consolas");
    g_dbgScroll = 0; g_dbgContentH = 0;
    g_dbgWnd = CreateWindowExW(0, L"RendererDebugCacheWnd", L"Renderer cache debug",
        WS_OVERLAPPEDWINDOW | WS_VSCROLL, CW_USEDEFAULT, CW_USEDEFAULT, 920, 640, 0, 0, hi, 0);
    if (!g_dbgWnd) { DeleteObject(g_dbgFont); g_dbgFont = 0; return; }
    SetTimer(g_dbgWnd, 1, 500, 0);
    ShowWindow(g_dbgWnd, SW_SHOW);
    UpdateWindow(g_dbgWnd);
}
static void debugWindowShutdown() { if (g_dbgWnd) DestroyWindow(g_dbgWnd); }
#else
// Release builds: no viewer, but keep the export so hosts that bind it by name still load.
extern "C" __declspec(dllexport) void __stdcall renderer_debugwindow() {}
static void debugWindowShutdown() {}
#endif

extern "C" __declspec(dllexport) bool __stdcall renderer_init(HWND hwnd, int width, int height) {
    g_hwnd=hwnd; g_width=width; g_height=height; GdiplusStartupInput input; GdiplusStartup(&g_gdip,&input,0); return createDevice();
}
extern "C" __declspec(dllexport) void __stdcall renderer_shutdown() { clearImageCache(); clearTextCache(); clearFontCache(); if(g_device) g_device->Release(); if(g_d3d) g_d3d->Release(); g_device=0; g_d3d=0; GdiplusShutdown(g_gdip); }
extern "C" __declspec(dllexport) void __stdcall renderer_resize(int width, int height) {
    g_width = width; g_height = height;
    if (g_graphicsInitFailed || !g_device) return;
    fillPP(width, height);
    HRESULT hr = g_device->Reset(&g_pp);
    if (FAILED(hr)) { g_lost = true; reportGraphicsFailure(hr); }
}
extern "C" __declspec(dllexport) void __stdcall renderer_setfps(int fps) { if(fps > 0) g_fps=fps; }
extern "C" __declspec(dllexport) int __stdcall renderer_getfps() { return g_fps; }
extern "C" __declspec(dllexport) void __stdcall renderer_stopdraw() { g_drawing=false; }
extern "C" __declspec(dllexport) void __stdcall renderer_resumedraw() { g_drawing=true; }
extern "C" __declspec(dllexport) bool __stdcall renderer_isdrawing() { return g_drawing; }
static bool g_sceneOpen = false;

extern "C" __declspec(dllexport) void __stdcall renderer_begin() {
    g_sceneOpen = false;
    if (!g_drawing || !checkDevice()) return;
    g_device->Clear(0, 0, D3DCLEAR_TARGET, D3DCOLOR_XRGB(0,0,0), 1, 0);
    g_sceneOpen = SUCCEEDED(g_device->BeginScene());
}

extern "C" __declspec(dllexport) void __stdcall renderer_end() {
    if (!g_drawing || !g_device || !g_sceneOpen) return;
    g_device->EndScene();
    g_sceneOpen = false;
    HRESULT hr = g_device->Present(0, 0, 0, 0);
    if (hr == D3DERR_DEVICELOST) g_lost = true;
}
extern "C" __declspec(dllexport) void __stdcall renderer_clear(unsigned int color) { if(g_device && g_drawing) g_device->Clear(0,0,D3DCLEAR_TARGET,argb(color),1,0); }
extern "C" __declspec(dllexport) void __stdcall renderer_fillrect(float x,float y,float w,float h,unsigned int color) { drawQuad(x,y,w,h,argb(color),0); }
extern "C" __declspec(dllexport) void __stdcall renderer_drawimage(const wchar_t* file,float x,float y,float w,float h,unsigned int tint) {
    if(!g_drawing || !file || !g_device) return;

    std::wstring path(file);
    IDirect3DTexture9* t = 0;
    std::map<std::wstring, IDirect3DTexture9*>::iterator cached = g_imageCache.find(path);
    if (cached != g_imageCache.end()) {
        t = cached->second;
    } else {
        Bitmap b(file);
        if (!bitmapTexture(&b, &t)) return;
        g_imageCache[path] = t;
    }

    drawQuad(x,y,w,h,D3DCOLOR_ARGB((tint>>24)&255,(tint>>16)&255,(tint>>8)&255,tint&255),t,1,1,false);
}
extern "C" __declspec(dllexport) void __stdcall renderer_drawbitmap(HBITMAP hb,float x,float y,float w,float h,unsigned int tint) {
    if(!g_drawing || !hb) return; Bitmap b(hb,0); IDirect3DTexture9* t=0; if(bitmapTexture(&b,&t)){drawQuad(x,y,w,h,argb(tint),t,1,1,false);release(t);}
}
extern "C" __declspec(dllexport) void __stdcall renderer_drawtext(const wchar_t* text,float x,float y,float w,float h,unsigned int color,int size) {
    if(!g_drawing || !text) return; Bitmap b((UINT)max(1,(int)w),(UINT)max(1,(int)h),PixelFormat32bppPARGB); Graphics gr(&b); gr.SetTextRenderingHint(TextRenderingHintAntiAlias); SolidBrush brush(argb(color)); FontFamily ff(L"Arial"); Font font(&ff,(REAL)size,FontStyleRegular,UnitPoint); RectF r(0,0,w,h); gr.DrawString(text,-1,&font,r,0,&brush); IDirect3DTexture9* t=0; if(bitmapTexture(&b,&t)){drawQuad(x,y,w,h,D3DCOLOR_XRGB(255,255,255),t);release(t);}
}
extern "C" __declspec(dllexport) void __stdcall renderer_drawtextwithfont(const wchar_t* text,float x,float y,float w,float h,const wchar_t* fontFile,unsigned int color,int size) {
    if(!g_drawing || !text || !fontFile) return;
    FontFamily* family = getCachedFont(fontFile); if (!family) return;
    Bitmap b((UINT)max(1,(int)w),(UINT)max(1,(int)h),PixelFormat32bppPARGB); Graphics gr(&b); gr.SetTextRenderingHint(TextRenderingHintAntiAlias); SolidBrush brush(argb(color)); Font font(family,(REAL)size,FontStyleRegular,UnitPoint); RectF r(0,0,w,h); gr.DrawString(text,-1,&font,r,0,&brush); IDirect3DTexture9* t=0; if(bitmapTexture(&b,&t)){drawQuad(x,y,w,h,D3DCOLOR_XRGB(255,255,255),t);release(t);}
}
extern "C" __declspec(dllexport) void __stdcall renderer_drawtextcached(const wchar_t* text,float x,float y,float w,float h,unsigned int color,int size,int id) {
    drawTextCachedImpl(text, x, y, w, h, 0, color, size, id);
}
extern "C" __declspec(dllexport) void __stdcall renderer_drawtextwithfontcached(const wchar_t* text,float x,float y,float w,float h,const wchar_t* fontFile,unsigned int color,int size,int id) {
    if(!fontFile || !fontFile[0]) return;
    drawTextCachedImpl(text, x, y, w, h, fontFile, color, size, id);
}
extern "C" __declspec(dllexport) bool __stdcall renderer_measurefont(const wchar_t* text,int size,const wchar_t* fontFile,float* width,float* height) {
    if(!text || !fontFile || !width || !height || size <= 0) return false;
    FontFamily* family = getCachedFont(fontFile); if (!family) return false;
    Bitmap b(1,1,PixelFormat32bppPARGB); Graphics gr(&b); Font font(family,(REAL)size,FontStyleRegular,UnitPoint); RectF bounds;
    if(gr.MeasureString(text,-1,&font,PointF(0,0),&bounds) != Ok) return false;
    *width=bounds.Width; *height=bounds.Height; return true;
}
