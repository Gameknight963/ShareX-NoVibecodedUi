#region License Information (GPL v3)

/*
    ShareX - A program that allows you to take screenshots and share any file type
    Copyright (c) 2007-2026 ShareX Team
    Modifications copyright (c) 2026 Gameknight963

    This program is free software; you can redistribute it and/or
    modify it under the terms of the GNU General Public License
    as published by the Free Software Foundation; either version 2
    of the License, or (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program; if not, write to the Free Software
    Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.

    Optionally you can also view the license at <http://www.gnu.org/licenses/>.
*/

#endregion License Information (GPL v3)

using ShareX.HelpersLib;
using ShareX.Platform;
using System;
using System.Drawing;
using System.IO;

namespace ShareX.ScreenCaptureLib
{
    public partial class Screenshot
    {
        public bool CaptureCursor { get; set; } = false;
        public bool CaptureClientArea { get; set; } = false;
        public bool RemoveOutsideScreenArea { get; set; } = true;
        public bool CaptureShadow { get; set; } = false;
        public int ShadowOffset { get; set; } = 20;
        public bool AutoHideTaskbar { get; set; } = false;

        public Bitmap CaptureRectangle(Rectangle rect)
        {
            if (RemoveOutsideScreenArea)
            {
                rect = Rectangle.Intersect(CaptureHelpers.GetScreenBounds(), rect);
            }

            if (rect.Width <= 0 || rect.Height <= 0) return null;

            ScreenCaptureRequest request = new()
            {
                Mode = ScreenCaptureMode.Region,
                Region = new(rect.X, rect.Y, rect.Width, rect.Height),
                IncludeCursor = CaptureCursor,
                ClipToScreens = RemoveOutsideScreenArea
            };
            return Capture(request);
        }

        public Bitmap CaptureFullscreen()
        {
            return CaptureRectangle(CaptureHelpers.GetScreenBounds());
        }

        public Bitmap CaptureWindow(IntPtr handle)
        {
            return CaptureWindow(handle, false);
        }

        private Bitmap CaptureWindow(IntPtr handle, bool transparent)
        {
            if (handle == IntPtr.Zero) return null;

            ScreenCaptureRequest request = new()
            {
                Mode = ScreenCaptureMode.Window,
                WindowHandle = handle.ToInt64(),
                IncludeCursor = CaptureCursor,
                ClipToScreens = RemoveOutsideScreenArea,
                Window = new()
                {
                    ClientAreaOnly = !transparent && CaptureClientArea,
                    Transparent = transparent,
                    IncludeShadow = transparent && CaptureShadow,
                    ShadowOffset = ShadowOffset,
                    HideTaskbar = AutoHideTaskbar
                }
            };
            return Capture(request);
        }

        public Bitmap CaptureActiveWindow()
        {
            return CaptureWindow(new IntPtr(PlatformServices.Current.Windows.GetActiveWindowHandle()));
        }

        public Bitmap CaptureActiveMonitor()
        {
            return CaptureRectangle(CaptureHelpers.GetActiveScreenBounds());
        }

        private static Bitmap Capture(ScreenCaptureRequest request)
        {
            IScreenCaptureService capture = PlatformServices.Current.ScreenCapture;
            if (!capture.Support.IsSupported) throw new NotSupportedException(capture.Support.Reason);

            ScreenCaptureResult result = capture.CaptureAsync(request).GetAwaiter().GetResult();
            if (result.Pixels != null) return ImageHelpers.FromPixelBuffer(result.Pixels);

            using MemoryStream stream = new(result.Png);
            using Bitmap bitmap = new(stream);
            return new(bitmap);
        }
    }
}