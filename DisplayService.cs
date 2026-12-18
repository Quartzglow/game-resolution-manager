using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GameResolutionManager
{
    public class DisplayService
    {
        private const int ENUM_CURRENT_SETTINGS = -1;
        private const uint DM_BITSPERPEL = 0x00040000;
        private const uint DM_PELSWIDTH = 0x00080000;
        private const uint DM_PELSHEIGHT = 0x00100000;
        private const uint DM_DISPLAYFREQUENCY = 0x00400000;
        private const uint CDS_TEST = 0x00000002;
        private const uint CDS_FULLSCREEN = 0x00000004;
        private const int DISPLAY_DEVICE_ATTACHED_TO_DESKTOP = 0x00000001;
        private const int DISPLAY_DEVICE_PRIMARY_DEVICE = 0x00000004;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool EnumDisplaySettingsW(string deviceName, int modeNum, ref DEVMODE devMode);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool EnumDisplayDevicesW(string device, uint devNum, ref DISPLAY_DEVICE displayDevice, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int ChangeDisplaySettingsExW(string deviceName, ref DEVMODE devMode, IntPtr hwnd, uint flags, IntPtr lParam);

        public List<DisplayDeviceInfo> GetDisplays()
        {
            List<DisplayDeviceInfo> result = new List<DisplayDeviceInfo>();
            DISPLAY_DEVICE dd = new DISPLAY_DEVICE();
            dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
            uint index = 0;
            while (EnumDisplayDevicesW(null, index, ref dd, 0))
            {
                if ((dd.StateFlags & DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) != 0)
                {
                    DisplayDeviceInfo info = new DisplayDeviceInfo();
                    info.DeviceName = dd.DeviceName;
                    info.Description = string.IsNullOrEmpty(dd.DeviceString) ? dd.DeviceName : dd.DeviceString;
                    info.Primary = (dd.StateFlags & DISPLAY_DEVICE_PRIMARY_DEVICE) != 0;
                    result.Add(info);
                }
                dd = new DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                index++;
            }
            if (result.Count == 0)
            {
                DisplayDeviceInfo fallback = new DisplayDeviceInfo();
                fallback.DeviceName = @"\\.\DISPLAY1";
                fallback.Description = "Основной экран";
                fallback.Primary = true;
                result.Add(fallback);
            }
            return result;
        }

        public string GetPrimaryDevice()
        {
            List<DisplayDeviceInfo> displays = GetDisplays();
            foreach (DisplayDeviceInfo display in displays)
                if (display.Primary) return display.DeviceName;
            return displays.Count > 0 ? displays[0].DeviceName : @"\\.\DISPLAY1";
        }

        public List<DisplayMode> GetModes(string device)
        {
            List<DisplayMode> modes = new List<DisplayMode>();
            HashSet<string> seen = new HashSet<string>();
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            for (int i = 0; EnumDisplaySettingsW(device, i, ref dm); i++)
            {
                if (dm.dmBitsPerPel < 32) continue;
                if (dm.dmPelsWidth < 640 || dm.dmPelsHeight < 480) continue;
                string key = dm.dmPelsWidth + "x" + dm.dmPelsHeight + "@" + dm.dmDisplayFrequency;
                if (!seen.Add(key)) continue;
                DisplayMode mode = new DisplayMode();
                mode.Device = device;
                mode.Width = dm.dmPelsWidth;
                mode.Height = dm.dmPelsHeight;
                mode.Refresh = dm.dmDisplayFrequency;
                mode.Bits = dm.dmBitsPerPel;
                modes.Add(mode);
            }
            modes.Sort(delegate(DisplayMode a, DisplayMode b)
            {
                int c = a.Width.CompareTo(b.Width);
                if (c != 0) return c;
                c = a.Height.CompareTo(b.Height);
                if (c != 0) return c;
                return a.Refresh.CompareTo(b.Refresh);
            });
            if (modes.Count == 0)
            {
                DisplayMode current = GetCurrent(device);
                if (current != null) modes.Add(current);
            }
            return modes;
        }

        public DisplayMode GetCurrent(string device)
        {
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            if (!EnumDisplaySettingsW(device, ENUM_CURRENT_SETTINGS, ref dm)) return null;
            DisplayMode mode = new DisplayMode();
            mode.Device = device;
            mode.Width = dm.dmPelsWidth;
            mode.Height = dm.dmPelsHeight;
            mode.Refresh = dm.dmDisplayFrequency;
            mode.Bits = dm.dmBitsPerPel;
            return mode;
        }

        public string SetMode(string device, int width, int height, int refresh)
        {
            List<DisplayMode> modes = GetModes(device);
            DisplayMode best = null;
            int bestDiff = int.MaxValue;
            foreach (DisplayMode mode in modes)
            {
                if (mode.Width != width || mode.Height != height) continue;
                int diff = Math.Abs(mode.Refresh - refresh);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = mode;
                }
            }
            if (best == null || bestDiff > 2)
                return "режим не найден";
            return ApplyMode(device, best.Width, best.Height, best.Refresh, best.Bits);
        }

        public string ApplyMode(string device, int width, int height, int refresh, int bits)
        {
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            dm.dmFields = (int)(DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY | DM_BITSPERPEL);
            dm.dmPelsWidth = width;
            dm.dmPelsHeight = height;
            dm.dmDisplayFrequency = refresh;
            dm.dmBitsPerPel = bits > 0 ? bits : 32;

            int test = ChangeDisplaySettingsExW(device, ref dm, IntPtr.Zero, CDS_FULLSCREEN | CDS_TEST, IntPtr.Zero);
            if (test != 0) return "тест не пройден (код " + test + ")";
            int result = ChangeDisplaySettingsExW(device, ref dm, IntPtr.Zero, CDS_FULLSCREEN, IntPtr.Zero);
            if (result != 0) return "ошибка (код " + result + ")";
            return "OK";
        }
    }
}
