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
using ShareX.Platform.Windows;
using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ShareX.NativeMessagingHost
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            WindowsPlatformServices platformServices = new();
            PlatformServices.Initialize(platformServices);

            try
            {
                Run(args);
            }
            finally
            {
                PlatformServices.Shutdown();
            }
        }

        private static void Run(string[] args)
        {
            if (args.Length > 0)
            {
                try
                {
                    HelpersLib.NativeMessagingHost host = new HelpersLib.NativeMessagingHost();
                    string input = host.Read();

                    if (!string.IsNullOrEmpty(input))
                    {
                        host.Write(input);

                        IApplicationLaunchService applicationLaunch = PlatformServices.Current.ApplicationLaunch;
                        string filePath = applicationLaunch.GetExecutablePath(AppContext.BaseDirectory, "ShareX");
                        string tempFilePath = FileHelpers.GetTempFilePath("json");
                        File.WriteAllText(tempFilePath, input, Encoding.UTF8);
                        applicationLaunch.LaunchDetached(filePath, ["-NativeMessagingInput", tempFilePath]);
                    }
                }
                catch (Exception e)
                {
                    e.ShowError();
                }
            }
            else
            {
                MessageBox.Show("This executable is used to receive data from browser addon and send it to ShareX-NVU.",
                    "ShareX-NVU NativeMessagingHost", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
