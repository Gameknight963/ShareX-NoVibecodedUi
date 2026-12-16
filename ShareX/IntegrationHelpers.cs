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
using ShareX.Properties;
using System;
using System.IO;
using System.Windows.Forms;

namespace ShareX
{
    public static class IntegrationHelpers
    {
        private static readonly ShellMenuEntry UploadMenu = new(Program.AppName, Resources.IntegrationHelpers_UploadWithShareX,
            Application.ExecutablePath, [], ShellMenuTarget.FilesAndFolders);
        private static readonly ShellMenuEntry EditMenu = new("ShareXImageEditor", Resources.IntegrationHelpers_EditWithShareX,
            Application.ExecutablePath, ["-ImageEditor"], ShellMenuTarget.Images);
        private static readonly FileAssociation CustomUploaderAssociation = new(".sxcu", "ShareX.sxcu", "ShareX custom uploader",
            "application/x-sharex-custom-uploader", Application.ExecutablePath, ["-CustomUploader"])
        {
            Icon = FileHelpers.GetAbsolutePath("ShareX_File_Icon.ico")
        };
        private static readonly FileAssociation ImageEffectAssociation = new(".sxie", "ShareX.sxie", "ShareX image effect",
            "application/x-sharex-image-effect", Application.ExecutablePath, ["-ImageEffect"])
        {
            Icon = FileHelpers.GetAbsolutePath("ShareX_File_Icon.ico")
        };
        private static readonly BrowserHost ChromeHost = new(BrowserFamily.Chromium, "com.getsharex.sharex",
            FileHelpers.GetAbsolutePath("host-manifest-chrome.json"), FileHelpers.GetAbsolutePath("ShareX_NativeMessagingHost.exe"));
        private static readonly BrowserHost FirefoxHost = new(BrowserFamily.Firefox, "ShareX",
            FileHelpers.GetAbsolutePath("host-manifest-firefox.json"), FileHelpers.GetAbsolutePath("ShareX_NativeMessagingHost.exe"));

        public static bool CheckShellContextMenuButton() => CheckShellMenu(UploadMenu);

        public static void CreateShellContextMenuButton(bool create) => SetShellMenu(UploadMenu, create);

        public static bool CheckEditShellContextMenuButton() => CheckShellMenu(EditMenu);

        public static void CreateEditShellContextMenuButton(bool create) => SetShellMenu(EditMenu, create);

        private static bool CheckShellMenu(ShellMenuEntry entry)
        {
            try
            {
                return PlatformServices.Current.ShellIntegration.IsRegistered(entry);
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
                return false;
            }
        }

        private static void SetShellMenu(ShellMenuEntry entry, bool enabled)
        {
            try
            {
                IShellIntegrationService integration = PlatformServices.Current.ShellIntegration;
                if (enabled)
                {
                    integration.Register(entry);
                }
                else
                {
                    integration.Unregister(entry);
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
            }
        }

        public static bool CheckCustomUploaderExtension() => CheckFileAssociation(CustomUploaderAssociation);

        public static void CreateCustomUploaderExtension(bool create) => SetFileAssociation(CustomUploaderAssociation, create);

        public static bool CheckImageEffectExtension() => CheckFileAssociation(ImageEffectAssociation);

        public static void CreateImageEffectExtension(bool create) => SetFileAssociation(ImageEffectAssociation, create);

        private static bool CheckFileAssociation(FileAssociation association)
        {
            try
            {
                return PlatformServices.Current.ShellIntegration.IsAssociated(association);
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
                return false;
            }
        }

        private static void SetFileAssociation(FileAssociation association, bool enabled)
        {
            try
            {
                IShellIntegrationService integration = PlatformServices.Current.ShellIntegration;
                if (enabled)
                {
                    integration.Associate(association);
                }
                else
                {
                    integration.RemoveAssociation(association);
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
            }
        }

        public static bool CheckChromeExtensionSupport() => CheckBrowserHost(ChromeHost);

        public static void CreateChromeExtensionSupport(bool create) => SetBrowserHost(ChromeHost, create);

        public static bool CheckFirefoxAddonSupport() => CheckBrowserHost(FirefoxHost);

        public static void CreateFirefoxAddonSupport(bool create) => SetBrowserHost(FirefoxHost, create);

        private static bool CheckBrowserHost(BrowserHost host)
        {
            try
            {
                return PlatformServices.Current.ShellIntegration.IsBrowserHostRegistered(host);
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
                return false;
            }
        }

        private static void SetBrowserHost(BrowserHost host, bool enabled)
        {
            try
            {
                IShellIntegrationService integration = PlatformServices.Current.ShellIntegration;
                if (enabled)
                {
                    integration.RegisterBrowserHost(host);
                }
                else
                {
                    integration.UnregisterBrowserHost(host);
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
            }
        }

        public static bool CheckSendToMenuButton()
        {
            try
            {
                return PlatformServices.Current.ShellIntegration.IsInSendTo(Program.AppName, Application.ExecutablePath);
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
                return false;
            }
        }

        public static bool CreateSendToMenuButton(bool create)
        {
            try
            {
                IShellIntegrationService integration = PlatformServices.Current.ShellIntegration;
                integration.SetInSendTo(Program.AppName, Application.ExecutablePath, create);
                return integration.IsInSendTo(Program.AppName, Application.ExecutablePath) == create;
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
                e.ShowError();
                return false;
            }
        }

        public static bool CheckSteamShowInApp()
        {
            return File.Exists(Program.SteamInAppFilePath);
        }

        public static void SteamShowInApp(bool showInApp)
        {
            string path = Program.SteamInAppFilePath;

            try
            {
                if (showInApp)
                {
                    FileHelpers.CreateEmptyFile(path);
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
                e.ShowError();
                return;
            }

            MessageBox.Show(Resources.ApplicationSettingsForm_cbSteamShowInApp_CheckedChanged_For_settings_to_take_effect_ShareX_needs_to_be_reopened_from_Steam_,
                "ShareX-NVU", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Uninstall()
        {
            StartupManager.State = StartupState.Disabled;
            CreateShellContextMenuButton(false);
            CreateEditShellContextMenuButton(false);
            CreateCustomUploaderExtension(false);
            CreateImageEffectExtension(false);
            CreateSendToMenuButton(false);
            CreateChromeExtensionSupport(false);
            CreateFirefoxAddonSupport(false);
        }
    }
}