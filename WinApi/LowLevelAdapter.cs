/**
 *   DotSwitcher: a simple keyboard layout switcher
 *   Copyright (C) 2014-2019 Kirill Mokhovtsev / kurumpa
 *   Contact: kiev.programmer@gmail.com
 *
 *   This program is free software: you can redistribute it and/or modify
 *   it under the terms of the GNU General Public License as published by
 *   the Free Software Foundation, either version 3 of the License, or
 *   (at your option) any later version.
 *
 *   This program is distributed in the hope that it will be useful,
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *   GNU General Public License for more details.
 *
 *   You should have received a copy of the GNU General Public License
 *   along with this program.  If not, see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.ComponentModel;
using IWshRuntimeLibrary;
using System.Reflection;
using System.Windows.Automation;
using System.Collections.Generic;

namespace dotSwitcher.WinApi
{
    public static partial class LowLevelAdapter
    {

        public static IntPtr SetHook(int type, HookProc callback)
        {
            var process = Process.GetCurrentProcess();
            var module = process.MainModule;
            var handle = GetModuleHandle(module.ModuleName);
            return SetWindowsHookEx(type, callback, handle, 0);
        }
        public static void ReleaseHook(IntPtr id)
        {
            UnhookWindowsHookEx(id);
        }
        public static IntPtr NextHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        public static bool KeyPressed(Keys keyCode)
        {
            return (GetKeyState((int)keyCode) & 0x8000) == 0x8000;
        }

        public static IntPtr GetCurrentLayout()
        {
            var wndThreadId = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
            return GetKeyboardLayout(wndThreadId);
        }


        public static void SetNextKeyboardLayout()
        {
            var foregroundWindow = GetForegroundWindow();
            if (foregroundWindow == IntPtr.Zero) { return; }
            PostMessage(foregroundWindow, WM_INPUTLANGCHANGEREQUEST, (IntPtr)INPUTLANGCHANGE_FORWARD, (IntPtr)HKL_NEXT);
        }

        public static void SendCopy()
        {
            var ctrlDown = MakeKeyInput(Keys.LControlKey, true);
            var ctrlUp = MakeKeyInput(Keys.LControlKey, false);
            var cDown = MakeKeyInput(Keys.C, true);
            var cUp = MakeKeyInput(Keys.C, false);
            SendInput(2, new INPUT[2] { ctrlDown, cDown }, Marshal.SizeOf(typeof(INPUT)));
            Thread.Sleep(20);
            SendInput(2, new INPUT[2] { ctrlUp, cUp }, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void SendKeyPresses(IEnumerable<Keys> keys)
        {
            var inputs = new List<INPUT>();
            foreach (var key in keys)
            {
                var vkCode = key & Keys.KeyCode;
                var shift = (key & Keys.Shift) != Keys.None;
                if (shift) { inputs.Add(MakeKeyInput(Keys.ShiftKey, true)); }
                inputs.Add(MakeKeyInput(vkCode, true));
                inputs.Add(MakeKeyInput(vkCode, false));
                if (shift) { inputs.Add(MakeKeyInput(Keys.ShiftKey, false)); }
            }
            if (inputs.Count == 0) { return; }
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
        }

        public static void ReleasePressedFnKeys()
        {
            // temp solution
            //ReleasePressedKey(Keys.LMenu, true),
            //ReleasePressedKey(Keys.RMenu, true),
            //ReleasePressedKey(Keys.LWin, true),
            //ReleasePressedKey(Keys.RWin, true),
            ReleasePressedKey(Keys.RControlKey, false);
            ReleasePressedKey(Keys.LControlKey, false);
            ReleasePressedKey(Keys.LShiftKey, false);
            ReleasePressedKey(Keys.RShiftKey, false);
        }

        public static bool ReleasePressedKey(Keys keyCode, bool releaseTwice)
        {
            if (!KeyPressed(keyCode)) { return false; }
            //Debug.WriteLine("{0} was down", keyCode);
            var keyUp = MakeKeyInput(keyCode, false);
            if (releaseTwice)
            {
                var secondDown = MakeKeyInput(keyCode, true);
                var secondUp = MakeKeyInput(keyCode, false);
                SendInput(3, new INPUT[3] { keyUp, secondDown, secondUp }, Marshal.SizeOf(typeof(INPUT)));
            }
            else
            {
                SendInput(1, new INPUT[1] { keyUp }, Marshal.SizeOf(typeof(INPUT)));
            }
            return true;
        }

        public static void SendShowSettingsMessage()
        {
            PostMessage((IntPtr)HWND_BROADCAST, WM_SHOW_SETTINGS, IntPtr.Zero, IntPtr.Zero);
        }


        private static string GetAutorunPath()
        {
            return System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                "dotSwitcher.lnk");
        }
        public static void CreateAutorunShortcut()
        {
            var currentPath = Assembly.GetExecutingAssembly().Location;
            var shortcutLocation = GetAutorunPath();
            var description = "Simple keyboard layout switcher";
            if (System.IO.File.Exists(shortcutLocation))
            {
                return;
            }
            WshShell shell = new WshShell();
            IWshShortcut shortcut = (IWshShortcut)shell.CreateShortcut(shortcutLocation);
            shortcut.Description = description;
            shortcut.TargetPath = currentPath;
            shortcut.Save();
        }
        public static void DeleteAutorunShortcut()
        {
            System.IO.File.Delete(GetAutorunPath());
        }

        //static Dictionary<string, object> lBackup = new Dictionary<string, object>();
        //static IDataObject lDataObject = null;
        //static string[] lFormats = new string[] {};

        public static uint GetClipboardVersion()
        {
            return GetClipboardSequenceNumber();
        }

        public static Keys ToKey(char ch, IntPtr layout)
        {
            short keyNumber = VkKeyScanEx(ch, layout);
            if (keyNumber == -1)
            {
                return System.Windows.Forms.Keys.None;
            }
            return (System.Windows.Forms.Keys)(((keyNumber & 0xFF00) << 8) | (keyNumber & 0xFF));
        }
        public static void BackupClipboard()
        {
            //lDataObject = Clipboard.GetDataObject();
            //if (lDataObject == null) 
            //{
            //    return;
            //}
            //lFormats = lDataObject.GetFormats(false);
            //lBackup = new Dictionary<string, object>();
            //foreach(var lFormat in lFormats)
            //{
            //  lBackup.Add(lFormat, lDataObject.GetData(lFormat, false));
            //}
            //Debug.WriteLine(lDataObject);
            //Debug.WriteLine(lFormats);
        }

        public static void RestoreClipboard()
        {
            //Debug.WriteLine(lDataObject);
            //Debug.WriteLine(lFormats);
            //if (lDataObject == null)
            //{
            //    return;
            //}
            //foreach (var lFormat in lFormats)
            //{
            //    lDataObject.SetData(lBackup[lFormat]);
            //}
            //Clipboard.SetDataObject(lDataObject);
        }

    }
}