using AutoHotkey.Interop;
using EvBoxScrewdrivers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace wykrywanie_otworkow_test
{
    internal static class SendKeyboard
    {


        public static Process _myProcess = Process.GetCurrentProcess();
        const int GWL_STYLE = (-16);

        const UInt32 WS_POPUP = 0x80000000;
        const UInt32 WS_CHILD = 0x40000000;

        [DllImport("user32.dll", SetLastError = true)]
        static extern Int32 GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, uint nCmdShow);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool BringWindowToTop(HandleRef hWnd);


        private const uint WS_MINIMIZE = 0x20000000;

        private const uint SW_SHOW = 0x05;
        private const uint SW_MINIMIZE = 0x06;
        private const int SW_RESTORE = 0x09;


        public static void FocusWindow(IntPtr focusOnWindowHandle)
        {
            // IntPtr focusOnWindowHandle = FindWindow(null, "Untitled - Notepad");

            int style = GetWindowLong(focusOnWindowHandle, GWL_STYLE);

            //  Minimize and restore to be able to make it active.
            if ((style & WS_MINIMIZE) == WS_MINIMIZE)
            {
                ShowWindow(focusOnWindowHandle, SW_RESTORE);
            }
            //  Thread.Sleep(2200);
            uint pid;

            uint currentlyFocusedWindowProcessId = GetWindowThreadProcessId(GetForegroundWindow(), out pid);

            //foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcesses())
            //{
            //    if (p.Id == pid)
            //    {
            //        MessageBox.Show(p.ProcessName);
            //    }
            //}

            uint appThread = GetCurrentThreadId();

            AttachThreadInput(currentlyFocusedWindowProcessId, appThread, true);
            BringWindowToTop(focusOnWindowHandle);
            ShowWindow(focusOnWindowHandle, SW_SHOW);
            AttachThreadInput(currentlyFocusedWindowProcessId, appThread, false);

            if (currentlyFocusedWindowProcessId == appThread)
            {
                BringWindowToTop(focusOnWindowHandle);
                ShowWindow(focusOnWindowHandle, SW_SHOW);
            }

            //if (currentlyFocusedWindowProcessId != appThread)
            //{
            //    AttachThreadInput(currentlyFocusedWindowProcessId, appThread, true);
            //    BringWindowToTop(focusOnWindowHandle);
            //    ShowWindow(focusOnWindowHandle, SW_SHOW);
            //    AttachThreadInput(currentlyFocusedWindowProcessId, appThread, false);
            //}

            //else
            //{
            //    BringWindowToTop(focusOnWindowHandle);
            //    ShowWindow(focusOnWindowHandle, SW_SHOW);
            //}
        }

        [DllImport("USER32.DLL", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("USER32.DLL")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        //   const uint WM_KEYDOWN = 0x100;
        private const int WM_KEYUP = 0x101;
        const uint Key_Down = 0x0001;
        const uint Key_Up = 0x0002;


        private const int WM_SETTEXT = 0x000c;

        private const int WM_KEYDOWN = 0x0100;
   //     private const int WM_CHAR = 0x102;





        const Int32 WM_CHAR = 0x0102;
        const Int32 VK_RETURN = 0x0D;
        const int VK_ENTER = 0x0D;


        public static void GetFocusToApp2AndSendBarcode()
        {
            
            try
            {
                 
                IntPtr calcWindow2 = FindWindow(null, "Aplikacja2");
                FocusWindow(calcWindow2);



                if (SetForegroundWindow(calcWindow2))
                {
                    AutoHotKey.SendStringWithEnter(MainWindow.Barcode);
                }
                else
                    ;//  MessageBox.Show("Problem z wysyłanie na Labelstation");


            }
            catch (ArgumentException ex)
            {
                ;//   MessageBox.Show("CATCH ERR Problem z wysyłanie na Labelstation:" + ex);
            }
        }





    }
}
