using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ServidorScreenPanel
{
    /// <summary>
    /// Reduz uso de memória forçando Windows a mover páginas para swap
    /// Baseado em TrimAppMemorySize do Delphi
    /// </summary>
    public static class MemoryOptimizer
    {
        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr proc, int min, int max);

        /// <summary>
        /// Força Windows a mover páginas para swap, reduzindo RAM visível
        /// </summary>
        public static void TrimMemory()
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();

                if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                {
                    SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, -1, -1);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MEMORY] Erro ao fazer trim: {ex.Message}");
            }
        }

        /// <summary>
        /// Retorna uso atual de memória em MB
        /// </summary>
        public static long GetMemoryUsageMB()
        {
            return Process.GetCurrentProcess().WorkingSet64 / 1024 / 1024;
        }
    }
}
