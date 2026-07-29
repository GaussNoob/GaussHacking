using System;
using System.Runtime.InteropServices;

namespace GaussHacking.Infrastructure.Interop
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint ImageSize;
        public int HorizontalResolution;
        public int VerticalResolution;
        public uint UsedColors;
        public uint ImportantColors;
    }

    /// <summary>Cabeçalho seguido do espaço reservado para a tabela de cores, exigido pela GDI.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct BitmapInfo
    {
        public BitmapInfoHeader Header;
        public uint RedMask;
        public uint GreenMask;
        public uint BlueMask;
    }

    /// <summary>Funções de user32.dll e gdi32.dll usadas para extrair o ícone de um executável.</summary>
    internal static class IconNativeMethods
    {
        internal const uint DibRgbColors = 0;
        internal const uint DrawIconNormal = 0x0003;

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "PrivateExtractIconsW")]
        internal static extern int PrivateExtractIcons(
            string fileName,
            int iconIndex,
            int desiredWidth,
            int desiredHeight,
            IntPtr[] icons,
            int[] iconIds,
            int iconCount,
            uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DestroyIcon(IntPtr icon);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DrawIconEx(
            IntPtr deviceContext,
            int left,
            int top,
            IntPtr icon,
            int width,
            int height,
            uint animationStep,
            IntPtr flickerFreeBrush,
            uint flags);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr CreateCompatibleDC(IntPtr deviceContext);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr CreateDIBSection(
            IntPtr deviceContext,
            ref BitmapInfo bitmapInfo,
            uint usage,
            out IntPtr bits,
            IntPtr section,
            uint offset);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr SelectObject(IntPtr deviceContext, IntPtr handle);

        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DeleteObject(IntPtr handle);

        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DeleteDC(IntPtr deviceContext);
    }
}
