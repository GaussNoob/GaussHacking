using System;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using GaussHacking.Infrastructure.Interop;

namespace GaussHacking.Infrastructure.Platform
{
    /// <summary>
    /// Extrai o ícone de maior resolução de um executável e o codifica em PNG.
    /// Devolve <c>null</c> em qualquer falha: o ícone é opcional para a biblioteca.
    /// </summary>
    internal static class ExecutableIconExtractor
    {
        private const int BytesPerPixel = 4;
        private const int AlphaOffset = 3;

        public static byte[]? TryExtractPng(string executablePath, int size)
        {
            if (!OperatingSystem.IsWindows() || !File.Exists(executablePath))
                return null;

            try
            {
                IntPtr icon = ExtractLargestIcon(executablePath, size);

                if (icon == IntPtr.Zero)
                    return null;

                try
                {
                    byte[]? pixels = RenderIconToBgra(icon, size);
                    return pixels is null ? null : EncodePng(pixels, size);
                }
                finally
                {
                    IconNativeMethods.DestroyIcon(icon);
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static IntPtr ExtractLargestIcon(string executablePath, int size)
        {
            IntPtr[] icons = new IntPtr[1];
            int[] iconIds = new int[1];

            int extracted = IconNativeMethods.PrivateExtractIcons(
                executablePath,
                iconIndex: 0,
                desiredWidth: size,
                desiredHeight: size,
                icons,
                iconIds,
                iconCount: 1,
                flags: 0);

            return extracted > 0 ? icons[0] : IntPtr.Zero;
        }

        /// <summary>Desenha o ícone em uma DIB de 32 bits e devolve os pixels em BGRA.</summary>
        private static byte[]? RenderIconToBgra(IntPtr icon, int size)
        {
            var bitmapInfo = new BitmapInfo
            {
                Header = new BitmapInfoHeader
                {
                    Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                    Width = size,
                    Height = -size, // negativo = linhas de cima para baixo, como o Avalonia espera
                    Planes = 1,
                    BitCount = 32,
                    Compression = 0,
                },
            };

            IntPtr deviceContext = IconNativeMethods.CreateCompatibleDC(IntPtr.Zero);

            if (deviceContext == IntPtr.Zero)
                return null;

            IntPtr bitmap = IntPtr.Zero;

            try
            {
                bitmap = IconNativeMethods.CreateDIBSection(
                    deviceContext,
                    ref bitmapInfo,
                    IconNativeMethods.DibRgbColors,
                    out IntPtr bits,
                    IntPtr.Zero,
                    0);

                if (bitmap == IntPtr.Zero || bits == IntPtr.Zero)
                    return null;

                IntPtr previous = IconNativeMethods.SelectObject(deviceContext, bitmap);

                bool drawn = IconNativeMethods.DrawIconEx(
                    deviceContext,
                    0,
                    0,
                    icon,
                    size,
                    size,
                    0,
                    IntPtr.Zero,
                    IconNativeMethods.DrawIconNormal);

                IconNativeMethods.SelectObject(deviceContext, previous);

                if (!drawn)
                    return null;

                byte[] pixels = new byte[size * size * BytesPerPixel];
                Marshal.Copy(bits, pixels, 0, pixels.Length);

                MakeOpaqueIfIconHasNoAlpha(pixels);
                return pixels;
            }
            finally
            {
                if (bitmap != IntPtr.Zero)
                    IconNativeMethods.DeleteObject(bitmap);

                IconNativeMethods.DeleteDC(deviceContext);
            }
        }

        /// <summary>Ícones antigos não têm canal alfa; sem esse ajuste eles ficariam invisíveis.</summary>
        private static void MakeOpaqueIfIconHasNoAlpha(byte[] pixels)
        {
            for (int index = AlphaOffset; index < pixels.Length; index += BytesPerPixel)
            {
                if (pixels[index] != 0)
                    return;
            }

            for (int index = AlphaOffset; index < pixels.Length; index += BytesPerPixel)
                pixels[index] = byte.MaxValue;
        }

        private static byte[] EncodePng(byte[] bgraPixels, int size)
        {
            var bitmap = new WriteableBitmap(
                new PixelSize(size, size),
                new Vector(96, 96),
                PixelFormats.Bgra8888,
                AlphaFormat.Unpremul);

            using (ILockedFramebuffer framebuffer = bitmap.Lock())
            {
                int sourceStride = size * BytesPerPixel;

                for (int row = 0; row < size; row++)
                {
                    Marshal.Copy(
                        bgraPixels,
                        row * sourceStride,
                        framebuffer.Address + (row * framebuffer.RowBytes),
                        sourceStride);
                }
            }

            using var stream = new MemoryStream();
            bitmap.Save(stream, new PngBitmapEncoderOptions());
            return stream.ToArray();
        }
    }
}
