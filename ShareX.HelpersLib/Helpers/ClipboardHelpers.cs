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
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ShareX.HelpersLib
{
    public static class ClipboardHelpers
    {
        public const string FORMAT_PNG = "PNG";
        public const string FORMAT_17 = "Format17";

        private const int RetryTimes = 20;
        private const int RetryDelay = 100;

        private static readonly object ClipboardLock = new object();

        private static bool CopyData(IDataObject data, bool copy = true)
        {
            if (data != null)
            {
                lock (ClipboardLock)
                {
                    Clipboard.SetDataObject(data, copy, RetryTimes, RetryDelay);
                }

                return true;
            }

            return false;
        }

        public static bool Clear()
        {
            try
            {
                lock (ClipboardLock)
                {
                    return PlatformServices.Current.Clipboard.ClearAsync().GetAwaiter().GetResult();
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e, "Clipboard clear failed.");
            }

            return false;
        }

        public static bool CopyText(string text)
        {
            if (!string.IsNullOrEmpty(text))
            {
                try
                {
                    lock (ClipboardLock)
                    {
                        return PlatformServices.Current.Clipboard.SetTextAsync(text).GetAwaiter().GetResult();
                    }
                }
                catch (Exception e)
                {
                    DebugHelper.WriteException(e, "Clipboard copy text failed.");
                }
            }

            return false;
        }

        public static bool CopyImage(Image img, string fileName = null)
        {
            if (img != null)
            {
                try
                {
                    if (HelpersOptions.UseAlternativeClipboardCopyImage)
                    {
                        return CopyImageAlternative2(img, fileName);
                    }

                    if (HelpersOptions.DefaultCopyImageFillBackground)
                    {
                        return CopyImageDefaultFillBackground(img, Color.White);
                    }

                    return CopyImageDefault(img);
                }
                catch (Exception e)
                {
                    DebugHelper.WriteException(e, "Clipboard copy image failed.");
                }
            }

            return false;
        }

        private static bool CopyImageDefault(Image img)
        {
            if (PlatformServices.Current.Clipboard.PreferredForWriting)
            {
                return CopyPlatformImage(img);
            }

            IDataObject dataObject = new DataObject();
            dataObject.SetData(DataFormats.Bitmap, true, img);

            return CopyData(dataObject);
        }

        private static bool CopyPlatformImage(Image img)
        {
            using MemoryStream stream = new();
            img.Save(stream, ImageFormat.Png);

            lock (ClipboardLock)
            {
                return PlatformServices.Current.Clipboard.SetImageAsync(stream.ToArray()).GetAwaiter().GetResult();
            }
        }

        private static bool CopyImageDefaultFillBackground(Image img, Color background)
        {
            using Bitmap bmp = img.CreateEmptyBitmap(PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(background);
                g.DrawImage(img, 0, 0, img.Width, img.Height);
            }

            return CopyImageDefault(bmp);
        }

        private static bool CopyImageAlternative2(Image img, string fileName = null)
        {
            if (PlatformServices.Current.Clipboard.PreferredForWriting)
            {
                return CopyPlatformImage(img);
            }

            using (Bitmap bmpNonTransparent = img.CreateEmptyBitmap(PixelFormat.Format24bppRgb))
            using (MemoryStream msPNG = new MemoryStream())
            using (MemoryStream msDIB = new MemoryStream())
            {
                IDataObject dataObject = new DataObject();

                using (Graphics g = Graphics.FromImage(bmpNonTransparent))
                {
                    g.Clear(Color.White);
                    g.DrawImage(img, 0, 0, img.Width, img.Height);
                }

                dataObject.SetData(DataFormats.Bitmap, true, bmpNonTransparent);

                img.Save(msPNG, ImageFormat.Png);
                dataObject.SetData(FORMAT_PNG, false, msPNG);

                byte[] dibData = ClipboardHelpersEx.ConvertToDib(img);
                msDIB.Write(dibData, 0, dibData.Length);
                dataObject.SetData(DataFormats.Dib, false, msDIB);

                if (!string.IsNullOrEmpty(fileName))
                {
                    string htmlFragment = GenerateHTMLFragment($"<img src=\"{fileName}\"/>");
                    dataObject.SetData(DataFormats.Html, htmlFragment);
                }

                return CopyData(dataObject);
            }
        }

        public static bool CopyFile(string path)
        {
            if (!string.IsNullOrEmpty(path))
            {
                return CopyFile(new string[] { path });
            }

            return false;
        }

        public static bool CopyFile(string[] paths)
        {
            if (paths != null && paths.Length > 0)
            {
                try
                {
                    lock (ClipboardLock)
                    {
                        return PlatformServices.Current.Clipboard.SetFilesAsync(paths).GetAwaiter().GetResult();
                    }
                }
                catch (Exception e)
                {
                    DebugHelper.WriteException(e, "Clipboard copy file failed.");
                }
            }

            return false;
        }

        public static bool CopyImageFromFile(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    using (Bitmap bmp = ImageHelpers.LoadImage(path))
                    {
                        string fileName = Path.GetFileName(path);
                        return CopyImage(bmp, fileName);
                    }
                }
                catch (Exception e)
                {
                    DebugHelper.WriteException(e, "Clipboard copy image from file failed.");
                }
            }

            return false;
        }

        public static bool CopyTextFromFile(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    return CopyText(text);
                }
                catch (Exception e)
                {
                    DebugHelper.WriteException(e, "Clipboard copy text from file failed.");
                }
            }

            return false;
        }

        public static Bitmap GetImage(bool checkContainsImage = false)
        {
            try
            {
                lock (ClipboardLock)
                {
                    if (!checkContainsImage || ContainsImage())
                    {
                        if (PlatformServices.Current.Clipboard.PreferredForWriting)
                        {
                            return GetPlatformImage();
                        }

                        if (HelpersOptions.UseAlternativeClipboardGetImage)
                        {
                            return GetImageAlternative2();
                        }

                        return (Bitmap)Clipboard.GetImage();
                    }
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e, "Clipboard get image failed.");
            }

            return null;
        }

        public static Bitmap GetImageAlternative2()
        {
            lock (ClipboardLock)
            {
                IClipboardService clipboard = PlatformServices.Current.Clipboard;
                IReadOnlyList<string> formats = clipboard.GetFormatsAsync().GetAwaiter().GetResult();

                if (formats.Contains(clipboard.FormatNames.Png))
                {
                    return DecodePlatformImage(clipboard.GetDataAsync(clipboard.FormatNames.Png).GetAwaiter().GetResult());
                }

                if (formats.Contains(DataFormats.Dib))
                {
                    byte[] dib = clipboard.GetDataAsync(DataFormats.Dib).GetAwaiter().GetResult();
                    return dib != null ? ClipboardHelpersEx.ImageFromClipboardDib(dib) : null;
                }

                if (formats.Contains(FORMAT_17))
                {
                    byte[] dib = clipboard.GetDataAsync(FORMAT_17).GetAwaiter().GetResult();
                    return dib != null ? ClipboardHelpersEx.DIBV5ToBitmap(dib) : null;
                }

                return clipboard.PreferredForWriting ? GetPlatformImage() : (Bitmap)Clipboard.GetImage();
            }
        }

        private static Bitmap GetPlatformImage()
        {
            byte[] png = PlatformServices.Current.Clipboard.GetImageAsync().GetAwaiter().GetResult();
            return DecodePlatformImage(png);
        }

        private static Bitmap DecodePlatformImage(byte[] png)
        {
            if (png == null) return null;

            using MemoryStream stream = new(png);
            using Bitmap bitmap = new(stream);
            return ClipboardHelpersEx.CloneImage(bitmap);
        }
        public static string GetText(bool checkContainsText = false)
        {
            try
            {
                lock (ClipboardLock)
                {
                    if (!checkContainsText || ContainsText())
                    {
                        return PlatformServices.Current.Clipboard.GetTextAsync().GetAwaiter().GetResult() ?? "";
                    }
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e, "Clipboard get text failed.");
            }

            return null;
        }

        public static string[] GetFileDropList(bool checkContainsFileDropList = false)
        {
            try
            {
                lock (ClipboardLock)
                {
                    if (!checkContainsFileDropList || ContainsFileDropList())
                    {
                        return PlatformServices.Current.Clipboard.GetFilesAsync().GetAwaiter().GetResult().ToArray();
                    }
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e, "Clipboard get file drop list failed.");
            }

            return null;
        }

        public static Bitmap TryGetImage()
        {
            if (ContainsImage())
            {
                return GetImage();
            }
            else if (ContainsFileDropList())
            {
                string[] files = GetFileDropList();

                if (files != null)
                {
                    string imageFilePath = files.FirstOrDefault(x => FileHelpers.IsImageFile(x));

                    if (!string.IsNullOrEmpty(imageFilePath))
                    {
                        return ImageHelpers.LoadImage(imageFilePath);
                    }
                }
            }

            return null;
        }

        private static string GenerateHTMLFragment(string html)
        {
            return PlatformServices.Current.Clipboard.EncodeHtml(html);
        }
        public static bool ContainsImage()
        {
            try
            {
                IClipboardService clipboard = PlatformServices.Current.Clipboard;
                if (!clipboard.PreferredForWriting) return Clipboard.ContainsImage();

                lock (ClipboardLock)
                {
                    return clipboard.GetFormatsAsync().GetAwaiter().GetResult().Contains(clipboard.FormatNames.Png);
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
            }

            return false;
        }

        public static bool ContainsText()
        {
            try
            {
                lock (ClipboardLock)
                {
                    IReadOnlyList<string> formats = PlatformServices.Current.Clipboard.GetFormatsAsync().GetAwaiter().GetResult();
                    foreach (string format in formats)
                    {
                        if (format == DataFormats.UnicodeText || format == DataFormats.Text || format == DataFormats.OemText ||
                            format.StartsWith("text/plain", StringComparison.OrdinalIgnoreCase) ||
                            format == "UTF8_STRING" || format == "STRING" || format == "public.utf8-plain-text") return true;
                    }

                    return false;
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
            }

            return false;
        }

        public static bool ContainsFileDropList()
        {
            try
            {
                lock (ClipboardLock)
                {
                    return PlatformServices.Current.Clipboard.GetFilesAsync().GetAwaiter().GetResult().Count > 0;
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
            }

            return false;
        }
    }
}
