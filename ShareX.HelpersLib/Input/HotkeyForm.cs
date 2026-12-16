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
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

namespace ShareX.HelpersLib
{
    public class HotkeyForm : Form
    {
        public delegate void HotkeyEventHandler(ushort id, Keys key, Modifiers modifier);

        public event HotkeyEventHandler HotkeyPress;

        public int HotkeyRepeatLimit { get; set; } = 1000;

        private const ushort MaximumHotkeyId = 0xBFFF;
        private static readonly object IdLock = new();
        private static readonly HashSet<ushort> AllocatedIds = [];
        private static ushort nextId;

        private readonly Dictionary<ushort, HotkeyInfo> registeredHotkeys = [];
        private readonly Stopwatch repeatLimitTimer = Stopwatch.StartNew();
        private IHotkeyService hotkeyService;

        public void RegisterHotkey(HotkeyInfo hotkeyInfo)
        {
            if (hotkeyInfo == null || hotkeyInfo.Status == HotkeyStatus.Registered) return;

            if (!hotkeyInfo.IsValidHotkey)
            {
                hotkeyInfo.Status = HotkeyStatus.NotConfigured;
                return;
            }

            if (registeredHotkeys.TryGetValue(hotkeyInfo.ID, out HotkeyInfo existing) &&
                ReferenceEquals(existing, hotkeyInfo) && !UnregisterHotkey(hotkeyInfo)) return;

            ushort id = AllocateHotkeyId(hotkeyInfo.ID);
            if (id == 0)
            {
                hotkeyInfo.ID = 0;
                hotkeyInfo.Status = HotkeyStatus.Failed;
                DebugHelper.WriteLine("Unable to generate unique hotkey ID: " + hotkeyInfo);
                return;
            }

            try
            {
                if (!IsHandleCreated) _ = Handle;
                if (hotkeyService == null)
                {
                    hotkeyService = PlatformServices.Current.Hotkeys;
                    hotkeyService.HotkeyPressed += HotkeyService_HotkeyPressed;
                }

                PlatformHotkey hotkey = new((int)hotkeyInfo.KeyCode, (HotkeyModifiers)hotkeyInfo.ModifiersEnum);
                HotkeyRegistrationStatus status = hotkeyService.Register(id, hotkey);
                if (status != HotkeyRegistrationStatus.Registered)
                {
                    ReleaseHotkeyId(id);
                    hotkeyInfo.ID = 0;
                    hotkeyInfo.Status = HotkeyStatus.Failed;
                    DebugHelper.WriteLine($"Unable to register hotkey ({status}): {hotkeyInfo}");
                    return;
                }

                hotkeyInfo.ID = id;
                hotkeyInfo.Status = HotkeyStatus.Registered;
                registeredHotkeys.Add(id, hotkeyInfo);
            }
            catch
            {
                ReleaseHotkeyId(id);
                hotkeyInfo.ID = 0;
                hotkeyInfo.Status = HotkeyStatus.Failed;
                throw;
            }
        }

        public bool UnregisterHotkey(HotkeyInfo hotkeyInfo)
        {
            if (hotkeyInfo == null) return false;

            if (hotkeyInfo.ID > 0 && registeredHotkeys.TryGetValue(hotkeyInfo.ID, out HotkeyInfo registered) &&
                ReferenceEquals(registered, hotkeyInfo) && hotkeyService.Unregister(hotkeyInfo.ID))
            {
                registeredHotkeys.Remove(hotkeyInfo.ID);
                ReleaseHotkeyId(hotkeyInfo.ID);
                hotkeyInfo.ID = 0;
                hotkeyInfo.Status = HotkeyStatus.NotConfigured;
                return true;
            }

            hotkeyInfo.Status = HotkeyStatus.Failed;
            return false;
        }

        private static ushort AllocateHotkeyId(ushort requestedId)
        {
            lock (IdLock)
            {
                if (requestedId != 0)
                {
                    return requestedId <= MaximumHotkeyId && AllocatedIds.Add(requestedId) ? requestedId : (ushort)0;
                }

                for (int attempt = 0; attempt < MaximumHotkeyId; attempt++)
                {
                    nextId = nextId == MaximumHotkeyId ? (ushort)1 : (ushort)(nextId + 1);
                    if (AllocatedIds.Add(nextId)) return nextId;
                }

                return 0;
            }
        }

        private static void ReleaseHotkeyId(ushort id)
        {
            lock (IdLock)
            {
                AllocatedIds.Remove(id);
            }
        }

        private void HotkeyService_HotkeyPressed(object sender, HotkeyPressedEventArgs e)
        {
            if (IsDisposed || Disposing || !IsHandleCreated) return;

            try
            {
                BeginInvoke(new Action<HotkeyPressedEventArgs>(DispatchHotkey), e);
            }
            catch (InvalidOperationException) when (IsDisposed || Disposing || !IsHandleCreated)
            {
            }
        }

        private void DispatchHotkey(HotkeyPressedEventArgs e)
        {
            if (IsDisposed || Disposing || e.Id <= 0 || e.Id > MaximumHotkeyId) return;

            ushort id = (ushort)e.Id;
            if (registeredHotkeys.TryGetValue(id, out HotkeyInfo hotkeyInfo) && hotkeyInfo.Status == HotkeyStatus.Registered &&
                e.Hotkey.KeyCode == (int)hotkeyInfo.KeyCode && e.Hotkey.Modifiers == (HotkeyModifiers)hotkeyInfo.ModifiersEnum &&
                CheckRepeatLimitTime())
            {
                OnKeyPressed(id, hotkeyInfo.KeyCode, hotkeyInfo.ModifiersEnum);
            }
        }

        protected void OnKeyPressed(ushort id, Keys key, Modifiers modifier)
        {
            HotkeyPress?.Invoke(id, key, modifier);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && hotkeyService != null)
            {
                hotkeyService.HotkeyPressed -= HotkeyService_HotkeyPressed;
                foreach (HotkeyInfo hotkey in registeredHotkeys.Values.ToArray())
                {
                    UnregisterHotkey(hotkey);
                }
            }

            base.Dispose(disposing);
        }

        private bool CheckRepeatLimitTime()
        {
            if (HotkeyRepeatLimit > 0)
            {
                if (repeatLimitTimer.ElapsedMilliseconds < HotkeyRepeatLimit) return false;
                repeatLimitTimer.Restart();
            }

            return true;
        }
    }
}
