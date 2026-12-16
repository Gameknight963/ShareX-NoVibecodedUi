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

using ShareX.Platform;
using ShareX.Platform.Imaging;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ShareX.HelpersLib
{
    public static class CaptureHelpers
    {
        public static Rectangle GetScreenBounds()
        {
            return CombineScreens(false);
        }

        public static Rectangle GetScreenWorkingArea()
        {
            return CombineScreens(true);
        }

        private static Rectangle CombineScreens(bool workingArea)
        {
            Rectangle result = Rectangle.Empty;
            foreach (ScreenInfo screen in PlatformServices.Current.ScreenCapture.GetScreens())
            {
                Rectangle bounds = ToRectangle(workingArea ? screen.WorkingArea : screen.Bounds);
                if (!bounds.IsEmpty) result = result.IsEmpty ? bounds : Rectangle.Union(result, bounds);
            }
            return result;
        }

        public static Rectangle GetActiveScreenBounds()
        {
            ScreenInfo screen = GetScreenForRectangle(new Rectangle(GetCursorPosition(), new Size(1, 1)));
            return screen != null ? ToRectangle(screen.Bounds) : Rectangle.Empty;
        }

        public static Rectangle GetActiveScreenWorkingArea()
        {
            ScreenInfo screen = GetScreenForRectangle(new Rectangle(GetCursorPosition(), new Size(1, 1)));
            return screen != null ? ToRectangle(screen.WorkingArea) : Rectangle.Empty;
        }

        public static Rectangle GetPrimaryScreenBounds()
        {
            ScreenInfo screen = GetPrimaryScreen();
            return screen != null ? ToRectangle(screen.Bounds) : Rectangle.Empty;
        }

        public static Rectangle GetPrimaryScreenWorkingArea()
        {
            ScreenInfo screen = GetPrimaryScreen();
            return screen != null ? ToRectangle(screen.WorkingArea) : Rectangle.Empty;
        }

        public static Rectangle[] GetScreenBoundsList()
        {
            return PlatformServices.Current.ScreenCapture.GetScreens().Select(screen => ToRectangle(screen.Bounds)).ToArray();
        }

        private static ScreenInfo GetPrimaryScreen()
        {
            IReadOnlyList<ScreenInfo> screens = PlatformServices.Current.ScreenCapture.GetScreens();
            return screens.FirstOrDefault(screen => screen.IsPrimary) ?? screens.FirstOrDefault();
        }

        private static ScreenInfo GetScreenForRectangle(Rectangle area)
        {
            ScreenInfo result = null;
            long bestIntersection = -1;
            long nearestDistance = long.MaxValue;
            foreach (ScreenInfo screen in PlatformServices.Current.ScreenCapture.GetScreens())
            {
                Rectangle bounds = ToRectangle(screen.Bounds);
                Rectangle intersection = Rectangle.Intersect(bounds, area);
                long overlap = Math.Max(0, intersection.Width) * (long)Math.Max(0, intersection.Height);
                long distanceX = Math.Max(0, Math.Max((long)bounds.Left - area.Right, (long)area.Left - bounds.Right));
                long distanceY = Math.Max(0, Math.Max((long)bounds.Top - area.Bottom, (long)area.Top - bounds.Bottom));
                long distance = distanceX * distanceX + distanceY * distanceY;
                if (overlap > bestIntersection || (overlap == bestIntersection && distance < nearestDistance))
                {
                    result = screen;
                    bestIntersection = overlap;
                    nearestDistance = distance;
                }
            }
            return result;
        }

        private static Rectangle ToRectangle(PlatformRectangle bounds)
        {
            return new(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        }

        public static Point ScreenToClient(Point p)
        {
            Rectangle bounds = GetScreenBounds();
            return new(p.X - bounds.X, p.Y - bounds.Y);
        }

        public static Rectangle ScreenToClient(Rectangle r)
        {
            return new(ScreenToClient(r.Location), r.Size);
        }

        public static Point ClientToScreen(Point p)
        {
            Rectangle bounds = GetScreenBounds();
            return new(p.X + bounds.X, p.Y + bounds.Y);
        }

        public static Rectangle ClientToScreen(Rectangle r)
        {
            return new(ClientToScreen(r.Location), r.Size);
        }

        public static Point GetCursorPosition()
        {
            PlatformPoint? position = PlatformServices.Current.Windows.GetCursorPosition();
            return position.HasValue ? new(position.Value.X, position.Value.Y) : Point.Empty;
        }
        public static void SetCursorPosition(int x, int y)
        {
            PlatformServices.Current.Windows.SetCursorPosition(new(x, y));
        }

        public static void SetCursorPosition(Point position)
        {
            SetCursorPosition(position.X, position.Y);
        }

        public static Color GetPixelColor()
        {
            return GetPixelColor(GetCursorPosition());
        }

        public static Color GetPixelColor(int x, int y)
        {
            using IScreenPixelSampler sampler = PlatformServices.Current.ScreenCapture.CreatePixelSamplerAsync().GetAwaiter().GetResult();
            PixelBuffer pixels = sampler.Read(new(x, y, 1, 1));
            if (pixels == null || pixels.Pixels[3] == 0) return Color.FromArgb(255, 255, 255);

            return Color.FromArgb(pixels.Pixels[2], pixels.Pixels[1], pixels.Pixels[0]);
        }

        public static Color GetPixelColor(Point position)
        {
            return GetPixelColor(position.X, position.Y);
        }

        public static bool CheckPixelColor(int x, int y, Color color)
        {
            Color targetColor = GetPixelColor(x, y);

            return targetColor.R == color.R && targetColor.G == color.G && targetColor.B == color.B;
        }

        public static bool CheckPixelColor(int x, int y, Color color, byte variation)
        {
            Color targetColor = GetPixelColor(x, y);

            return targetColor.R.IsBetween((byte)(color.R - variation), (byte)(color.R + variation)) &&
                targetColor.G.IsBetween((byte)(color.G - variation), (byte)(color.G + variation)) &&
                targetColor.B.IsBetween((byte)(color.B - variation), (byte)(color.B + variation));
        }

        public static Rectangle CreateRectangle(int x, int y, int x2, int y2)
        {
            int width, height;

            if (x <= x2)
            {
                width = x2 - x + 1;
            }
            else
            {
                width = x - x2 + 1;
                x = x2;
            }

            if (y <= y2)
            {
                height = y2 - y + 1;
            }
            else
            {
                height = y - y2 + 1;
                y = y2;
            }

            return new Rectangle(x, y, width, height);
        }

        public static Rectangle CreateRectangle(Point pos, Point pos2)
        {
            return CreateRectangle(pos.X, pos.Y, pos2.X, pos2.Y);
        }

        public static RectangleF CreateRectangle(float x, float y, float x2, float y2)
        {
            float width, height;

            if (x <= x2)
            {
                width = x2 - x + 1;
            }
            else
            {
                width = x - x2 + 1;
                x = x2;
            }

            if (y <= y2)
            {
                height = y2 - y + 1;
            }
            else
            {
                height = y - y2 + 1;
                y = y2;
            }

            return new RectangleF(x, y, width, height);
        }

        public static RectangleF CreateRectangle(PointF pos, PointF pos2)
        {
            return CreateRectangle(pos.X, pos.Y, pos2.X, pos2.Y);
        }

        public static Point ProportionalPosition(Point pos, Point pos2)
        {
            Point newPosition = Point.Empty;
            int min;

            if (pos.X < pos2.X)
            {
                if (pos.Y < pos2.Y)
                {
                    min = Math.Min(pos2.X - pos.X, pos2.Y - pos.Y);
                    newPosition.X = pos.X + min;
                    newPosition.Y = pos.Y + min;
                }
                else
                {
                    min = Math.Min(pos2.X - pos.X, pos.Y - pos2.Y);
                    newPosition.X = pos.X + min;
                    newPosition.Y = pos.Y - min;
                }
            }
            else
            {
                if (pos.Y > pos2.Y)
                {
                    min = Math.Min(pos.X - pos2.X, pos.Y - pos2.Y);
                    newPosition.X = pos.X - min;
                    newPosition.Y = pos.Y - min;
                }
                else
                {
                    min = Math.Min(pos.X - pos2.X, pos2.Y - pos.Y);
                    newPosition.X = pos.X - min;
                    newPosition.Y = pos.Y + min;
                }
            }

            return newPosition;
        }

        public static PointF SnapPositionToDegree(PointF pos, PointF pos2, float degree, float startDegree)
        {
            float angle = MathHelpers.LookAtRadian(pos, pos2);
            float startAngle = MathHelpers.DegreeToRadian(startDegree);
            float snapAngle = MathHelpers.DegreeToRadian(degree);
            float newAngle = ((float)Math.Round((angle + startAngle) / snapAngle) * snapAngle) - startAngle;
            float distance = MathHelpers.Distance(pos, pos2);
            return pos.Add((PointF)MathHelpers.RadianToVector2(newAngle, distance));
        }

        public static PointF CalculateNewPosition(PointF posOnClick, PointF posCurrent, Size size)
        {
            if (posCurrent.X > posOnClick.X)
            {
                if (posCurrent.Y > posOnClick.Y)
                {
                    return new PointF(posOnClick.X + size.Width - 1, posOnClick.Y + size.Height - 1);
                }
                else
                {
                    return new PointF(posOnClick.X + size.Width - 1, posOnClick.Y - size.Height + 1);
                }
            }
            else
            {
                if (posCurrent.Y > posOnClick.Y)
                {
                    return new PointF(posOnClick.X - size.Width + 1, posOnClick.Y + size.Height - 1);
                }
                else
                {
                    return new PointF(posOnClick.X - size.Width + 1, posOnClick.Y - size.Height + 1);
                }
            }
        }

        public static RectangleF CalculateNewRectangle(PointF posOnClick, PointF posCurrent, Size size)
        {
            PointF newPosition = CalculateNewPosition(posOnClick, posCurrent, size);
            return CreateRectangle(posOnClick, newPosition);
        }

        public static Rectangle GetWindowRectangle(IntPtr handle)
        {
            PlatformRectangle? bounds = PlatformServices.Current.Windows.GetWindowBounds(handle.ToInt64());
            return bounds.HasValue ? ToRectangle(bounds.Value) : Rectangle.Empty;
        }

        public static Rectangle GetActiveWindowRectangle()
        {
            return GetWindowRectangle(new IntPtr(PlatformServices.Current.Windows.GetActiveWindowHandle()));
        }

        public static Rectangle GetActiveWindowClientRectangle()
        {
            IWindowService windows = PlatformServices.Current.Windows;
            PlatformRectangle? bounds = windows.GetClientBounds(windows.GetActiveWindowHandle());
            return bounds.HasValue ? ToRectangle(bounds.Value) : Rectangle.Empty;
        }

        public static bool IsActiveWindowFullscreen()
        {
            long handle = PlatformServices.Current.Windows.GetActiveWindowHandle();
            if (handle == 0) return false;

            WindowDetails window = PlatformServices.Current.WindowManagement.GetDetails(handle);
            if (window == null || string.Equals(window.ClassName, "Progman", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(window.ClassName, "WorkerW", StringComparison.OrdinalIgnoreCase)) return false;

            Rectangle bounds = ToRectangle(window.Bounds);
            ScreenInfo screen = GetScreenForRectangle(bounds);
            return screen != null && bounds == ToRectangle(screen.Bounds);
        }
        public static Rectangle EvenRectangleSize(Rectangle rect)
        {
            rect.Width -= rect.Width & 1;
            rect.Height -= rect.Height & 1;
            return rect;
        }
    }
}
