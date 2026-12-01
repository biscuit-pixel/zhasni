using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Zhasni
{
    public enum PowerAction { Sleep, Hibernate, Shutdown }

    public static class Power
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct TokenPrivileges { public int Count; public long Luid; public int Attributes; }

        [DllImport("powrprof.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        static extern bool SetSuspendState(
            [MarshalAs(UnmanagedType.U1)] bool hibernate,
            [MarshalAs(UnmanagedType.U1)] bool force,
            [MarshalAs(UnmanagedType.U1)] bool disableWakeEvents);

        [DllImport("powrprof.dll")]
        [return: MarshalAs(UnmanagedType.U1)]
        static extern bool IsPwrSuspendAllowed();

        [DllImport("powrprof.dll")]
        [return: MarshalAs(UnmanagedType.U1)]
        static extern bool IsPwrHibernateAllowed();

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool ExitWindowsEx(uint flags, uint reason);

        [DllImport("kernel32.dll")]
        static extern uint SetThreadExecutionState(uint flags);

        [DllImport("kernel32.dll")]
        static extern bool QueryUnbiasedInterruptTime(out ulong time);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr handle);

        [DllImport("advapi32.dll", SetLastError = true)]
        static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool LookupPrivilegeValue(string system, string name, out long luid);

        [DllImport("advapi32.dll", SetLastError = true)]
        static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll, ref TokenPrivileges state,
            int length, IntPtr previous, IntPtr returnLength);

        const uint ES_CONTINUOUS = 0x80000000, ES_SYSTEM_REQUIRED = 0x1;
        const uint EWX_POWEROFF = 0x8, EWX_FORCE = 0x4, EWX_FORCEIFHUNG = 0x10;
        const uint REASON_PLANNED = 0x80000000;

        public static bool IsAvailable(PowerAction action)
        {
            if (action == PowerAction.Sleep) return IsPwrSuspendAllowed();
            if (action == PowerAction.Hibernate) return IsPwrHibernateAllowed();
            return true;
        }

        /// <summary>Čas behu bez spánku a hibernácie.</summary>
        public static TimeSpan AwakeTime()
        {
            ulong t;
            QueryUnbiasedInterruptTime(out t);
            return TimeSpan.FromTicks((long)t);
        }

        /// <summary>Kým beží odpočet, nedovolí Windowsu zaspať z nečinnosti. Monitor zhasnúť môže.</summary>
        public static void KeepAwake(bool on)
        {
            SetThreadExecutionState(on ? ES_CONTINUOUS | ES_SYSTEM_REQUIRED : ES_CONTINUOUS);
        }

        /// <summary>
        /// Pri spánku a hibernácii sa vráti až po zobudení. Pri chybe vyhodí Win32Exception.
        /// </summary>
        public static void Execute(PowerAction action, bool force)
        {
            EnableShutdownPrivilege();
            bool ok;
            if (action == PowerAction.Shutdown)
                // ExitWindowsEx funguje aj na zamknutej obrazovke, shutdown.exe bez /f nemusí.
                ok = ExitWindowsEx(EWX_POWEROFF | (force ? EWX_FORCE : EWX_FORCEIFHUNG), REASON_PLANNED);
            else
                ok = SetSuspendState(action == PowerAction.Hibernate, false, false);

            if (!ok) throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        /// <summary>Verejné kvôli testu: právo sa dá získať aj bez toho, aby sa niečo vyplo.</summary>
        public static void EnableShutdownPrivilege()
        {
            IntPtr token;
            if (!OpenProcessToken(GetCurrentProcess(), 0x20 | 0x8, out token))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                TokenPrivileges tp = new TokenPrivileges { Count = 1, Attributes = 2 };
                if (!LookupPrivilegeValue(null, "SeShutdownPrivilege", out tp.Luid))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                // Vráti true aj keď právo nepridelí, pravdu povie až GetLastError.
                bool ok = AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
                int error = Marshal.GetLastWin32Error();
                if (!ok || error != 0) throw new Win32Exception(error);
            }
            finally { CloseHandle(token); }
        }
    }
}
