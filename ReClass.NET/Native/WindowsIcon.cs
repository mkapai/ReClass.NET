using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ReClassNET.Native;

// Draw the shell's small HICON into a top-down BGRA DIB and copy it before releasing the GDI handles.
internal static class WindowsIcon
{
    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, ImageSize;
        public int XPelsPerMeter, YPelsPerMeter;
        public uint ColorsUsed, ColorsImportant;
    }

    [DllImport("gdi32")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr pixels, IntPtr section, uint offset);
    [DllImport("gdi32")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr bitmap);
    [DllImport("gdi32")] private static extern bool DeleteObject(IntPtr bitmap);
    [DllImport("gdi32")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32")] private static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int width, int height, uint step, IntPtr brush, uint flags);

    internal static Bitmap Read(IntPtr icon)
    {
        const int size = 16;
        var info = new BitmapInfo { Size = (uint)Marshal.SizeOf<BitmapInfo>(), Width = size, Height = -size, Planes = 1, BitCount = 32 };
        var dc = CreateCompatibleDC(IntPtr.Zero);
        if (dc == IntPtr.Zero) return null;
        try
        {
            var bitmap = CreateDIBSection(dc, ref info, 0, out var pixels, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero) return null;
            var previous = SelectObject(dc, bitmap);
            try
            {
                return DrawIconEx(dc, 0, 0, icon, size, size, 0, IntPtr.Zero, 3)
                    ? new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Premul, pixels, new PixelSize(size, size), new Vector(96, 96), size * 4)
                    : null;
            }
            finally { SelectObject(dc, previous); DeleteObject(bitmap); }
        }
        finally { DeleteDC(dc); }
    }
}
