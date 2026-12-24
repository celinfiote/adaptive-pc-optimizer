using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace AdaptivePCOptimizer
{
    class ResultadoProcesso
    {
        public bool Encontrado;      // o programa existe nesta máquina
        public bool TempoEsgotado;
        public int Codigo = -1;
        public string Saida = "";
        public bool Ok { get { return Encontrado && !TempoEsgotado && Codigo == 0; } }
    }

    static class Processos
    {
        // Lê a saída enquanto o processo roda. Bug corrigido: antes a saída era redirecionada
        // e nunca lida — um programa falante (winget com barra de progresso) enchia o buffer
        // do pipe e ficava parado até o tempo limite, e a instalação aparecia como falha.
        public static ResultadoProcesso Executar(string exe, string argumentos, int limiteMs, bool encerrarNoLimite = true)
        {
            ResultadoProcesso r = new ResultadoProcesso();
            StringBuilder saida = new StringBuilder();
            ManualResetEvent fimDaSaida = new ManualResetEvent(false);

            using (Process p = new Process())
            {
                p.StartInfo = new ProcessStartInfo(exe, argumentos);
                p.StartInfo.UseShellExecute = false;
                p.StartInfo.CreateNoWindow = true;
                p.StartInfo.RedirectStandardInput = true;
                p.StartInfo.RedirectStandardOutput = true;
                p.StartInfo.RedirectStandardError = true;
                p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) { fimDaSaida.Set(); return; }
                    lock (saida) saida.AppendLine(e.Data);
                };
                p.ErrorDataReceived += delegate { };

                try { p.Start(); }
                catch (Win32Exception) { return r; }

                r.Encontrado = true;
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.StandardInput.Close();   // quem perguntar algo recebe fim de entrada, não espera

                if (!p.WaitForExit(limiteMs))
                {
                    r.TempoEsgotado = true;
                    if (encerrarNoLimite) Encerrar(p);
                    return r;
                }
                // Espera a saída acabar, mas com limite: um neto do processo pode herdar o
                // pipe e mantê-lo aberto muito depois de o programa ter terminado.
                fimDaSaida.WaitOne(5000);
                r.Codigo = p.ExitCode;
            }
            lock (saida) r.Saida = saida.ToString();
            return r;
        }

        static void Encerrar(Process p)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("taskkill.exe", "/T /F /PID " + p.Id);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process k = Process.Start(psi)) k.WaitForExit(10000);
            }
            catch (Win32Exception) { }
        }

        // -EncodedCommand (UTF-16LE em base64) evita qualquer problema de aspas e quebras de linha.
        public static ResultadoProcesso PowerShell(string script, int limiteMs)
        {
            string codigo = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            return Executar("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + codigo, limiteMs);
        }
    }
}
