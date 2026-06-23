using AutoHotkey.Interop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace wykrywanie_otworkow_test
{
    public static class AutoHotKey // wysyłanie numeru seryjnego do kolejnej aplikacji (określone jest to w odpalanej funkcji, potrzebny do tego jest program darmowy AHK)
    {
        private static AutoHotkey.Interop.AutoHotkeyEngine ahk = AutoHotkeyEngine.Instance;
        public static void AHKLoadFile()
        {
            ahk.LoadFile("functions.ahk"); //odpalana funkcja functions.ahk
        }

        public static void SendStringWithEnter(string StringToSend)
        {
            ahk.ExecFunction("WyslijStringDoRDP", StringToSend);//odpalana funkcja WyslijStringDoRDP

        }
    }
}
