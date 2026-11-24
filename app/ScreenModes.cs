using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;

namespace RejoinFps
{
    internal sealed class DisplayMode
    {
        internal readonly int Width, Height, RefreshRate;

        internal DisplayMode(int width, int height, int refreshRate)
        {
            Width = width;
            Height = height;
            RefreshRate = refreshRate;
        }

        internal bool Matches(DisplayMode other)
        {
            return other != null && Width == other.Width && Height == other.Height && RefreshRate == other.RefreshRate;
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}×{1} · {2} Гц", Width, Height, RefreshRate);
        }
    }

    internal static class ScreenModes
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DeviceMode
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string DeviceName;
            internal ushort SpecVersion, DriverVersion, Size, DriverExtra;
            internal uint Fields;
            internal int PositionX, PositionY;
            internal uint DisplayOrientation, DisplayFixedOutput;
            internal short Color, Duplex, YResolution, TTOption, Collate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string FormName;
            internal ushort LogPixels;
            internal uint BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency;
            internal uint ICMMethod, ICMIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
        }

        [DllImport("user32.dll", EntryPoint = "EnumDisplaySettingsW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNumber, ref DeviceMode mode);

        internal static List<DisplayMode> Read(string deviceName)
        {
            var result = new List<DisplayMode>();
            for (int index = 0; ; index++)
            {
                var mode = new DeviceMode { Size = (ushort)Marshal.SizeOf(typeof(DeviceMode)) };
                if (!EnumDisplaySettings(deviceName, index, ref mode)) break;
                if (mode.BitsPerPel != 32 || (mode.DisplayFlags & 2) != 0 ||
                    mode.PelsWidth < 800 || mode.PelsHeight < 600 || mode.DisplayFrequency < 24) continue;
                var available = new DisplayMode((int)mode.PelsWidth, (int)mode.PelsHeight, (int)mode.DisplayFrequency);
                if (!result.Any(item => item.Matches(available))) result.Add(available);
            }
            return result;
        }

        internal static List<DisplayMode> ForAspect(IEnumerable<DisplayMode> modes, int horizontal, int vertical,
            int desktopWidth, int desktopHeight, int preferredRate)
        {
            return modes.Where(mode => mode.Width * vertical == mode.Height * horizontal)
                .OrderByDescending(mode => mode.Width <= desktopWidth && mode.Height <= desktopHeight)
                .ThenBy(mode => Math.Abs(mode.RefreshRate - preferredRate))
                .ThenByDescending(mode => (long)mode.Width * mode.Height)
                .ThenByDescending(mode => mode.RefreshRate)
                .ToList();
        }
    }
}
