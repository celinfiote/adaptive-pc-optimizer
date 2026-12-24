using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;

namespace AdaptivePCOptimizer
{
    static class Drivers
    {
        // Pasta de trabalho exclusiva desta execução. Elevado, só Administradores e o sistema
        // entram nela: é de lá que saem o motor de drivers e os instaladores baixados, e numa
        // pasta comum outro programa poderia trocar o arquivo entre a conferência da
        // assinatura e a execução.
        public static string CriarPastaDeTrabalho()
        {
            string pasta = Path.Combine(Path.GetTempPath(), "AdaptivePCOptimizer_" + Guid.NewGuid().ToString("N"));
            if (!Program.EhAdministrador()) return Directory.CreateDirectory(pasta).FullName;

            DirectorySecurity s = new DirectorySecurity();
            s.SetAccessRuleProtection(true, false);
            foreach (WellKnownSidType quem in new WellKnownSidType[] { WellKnownSidType.BuiltinAdministratorsSid, WellKnownSidType.LocalSystemSid })
                s.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(quem, null), FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            return Directory.CreateDirectory(pasta, s).FullName;
        }

        // Motor de drivers (src\drivers_engine.ps1, embutido no .exe). Roda no mesmo console,
        // com saída ao vivo. Devolve o código dele: 0 = tudo certo, 3 = alguma fonte falhou.
        static int RodarMotor(bool somenteVerificar)
        {
            string pasta = CriarPastaDeTrabalho();
            try
            {
                string script = Path.Combine(pasta, "drivers_engine.ps1");
                using (Stream recurso = Assembly.GetExecutingAssembly().GetManifestResourceStream("drivers_engine.ps1"))
                using (FileStream f = File.Create(script)) recurso.CopyTo(f);

                ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + script +
                    "\" -Pasta \"" + Path.Combine(pasta, "downloads") + "\"" + (somenteVerificar ? " -SomenteVerificar" : ""));
                psi.UseShellExecute = false;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit();
                    return p.ExitCode;
                }
            }
            catch (Win32Exception ex)
            {
                Console.WriteLine("  ⚠️ O PowerShell não pôde ser iniciado: " + ex.Message);
                return -1;
            }
            finally
            {
                try { Directory.Delete(pasta, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public static int Verificar()
        {
            Console.WriteLine("🔎 VERIFICAR DRIVERS — compara o instalado com a versão oficial (não baixa nem instala nada)");
            int codigo = RodarMotor(true);
            Console.WriteLine(codigo == 0 ? "\n💡 Para instalar o que estiver desatualizado, use a opção [2]."
                                          : "\n⚠️ A verificação ficou incompleta: veja acima o que não respondeu.");
            return codigo == 0 ? 0 : 1;
        }

        public static int Instalar(PerfilHardware hw)
        {
            Console.WriteLine("🔄 CENTRAL PÓS-FORMATAÇÃO — DRIVERS E RUNTIMES OFICIAIS");
            Console.WriteLine("================================================================");

            Console.WriteLine("\n[1/3] Procurando dispositivos novos (pnputil)...");
            Console.WriteLine(Processos.Executar("pnputil.exe", "/scan-devices", 120000).Ok
                ? "  ✅ Dispositivos conferidos." : "  ⚠️ O Windows não concluiu a busca de dispositivos.");

            Console.WriteLine("\n[2/3] Drivers: fonte oficial, com a assinatura do fabricante conferida antes de instalar");
            int motor = RodarMotor(false);
            bool driversOk = motor == 0;
            // Com código 3, o motor já explicou o que faltou e abriu a página certa.
            if (motor != 0 && motor != 3)
            {
                Console.WriteLine("\n  ⚠️ O motor de drivers não terminou (código " + motor + ").");
                Console.WriteLine("     Abrindo as páginas oficiais para completar à mão:");
                Abrir(PaginaDoFabricante(hw.FabricanteGpu));
                Abrir("ms-settings:windowsupdate-optionalupdates");
            }

            Console.WriteLine("\n[3/3] Runtimes da Microsoft (winget)");
            bool runtimesOk = InstalarRuntimes();

            Console.WriteLine("\n================================================================");
            Console.WriteLine(driversOk && runtimesOk ? "✅ Central pós-formatação concluída." : "⚠️ Concluída com pendências: veja os avisos acima.");
            Console.WriteLine("   Se algum driver foi instalado, reinicie o PC antes de jogar.");
            return driversOk && runtimesOk ? 0 : 1;
        }

        static string PaginaDoFabricante(string fabricante)
        {
            switch (fabricante)
            {
                case "NVIDIA": return "https://www.nvidia.com/Download/index.aspx";
                case "AMD": return "https://www.amd.com/en/support";
                case "Intel": return "https://www.intel.com/content/www/us/en/support/detect.html";
                default: return null;
            }
        }

        static void Abrir(string endereco)
        {
            if (endereco == null) return;
            Console.WriteLine("     " + endereco);
            try { using (Process.Start(endereco)) { } }
            catch (Win32Exception) { Console.WriteLine("     (não consegui abrir sozinho; copie o endereço acima)"); }
        }

        static readonly string[][] Runtimes = {
            new string[] { "Visual C++ 2015 ou mais novo (x64)", "Microsoft.VCRedist.2015+.x64" },
            new string[] { "Visual C++ 2015 ou mais novo (x86)", "Microsoft.VCRedist.2015+.x86" },
            new string[] { "DirectX End-User Runtime", "Microsoft.DirectX" },
            // O 8 saiu de suporte em novembro de 2026, mas programas feitos para ele não rodam no 10.
            new string[] { ".NET Desktop Runtime 8", "Microsoft.DotNet.DesktopRuntime.8" },
            new string[] { ".NET Desktop Runtime 10", "Microsoft.DotNet.DesktopRuntime.10" } };

        // Pelo código de saída (0 = instalado). O aceite dos termos da fonte é necessário aqui
        // também: num Windows recém-formatado o primeiro uso do winget pergunta por eles.
        static bool Instalado(string id)
        {
            return Processos.Executar("winget.exe", "list --id " + id + " --exact --accept-source-agreements", 120000).Ok;
        }

        static bool InstalarRuntimes()
        {
            if (!Processos.Executar("winget.exe", "--version", 30000).Encontrado)
            {
                Console.WriteLine("  ⚠️ O winget não existe neste Windows; os runtimes NÃO foram instalados.");
                Console.WriteLine("     Instale o \"Instalador de Aplicativo\" pela Microsoft Store e rode esta opção de novo,");
                Console.WriteLine("     ou baixe à mão: https://aka.ms/vs/17/release/vc_redist.x64.exe");
                Console.WriteLine("     e https://www.microsoft.com/en-us/download/details.aspx?id=35 (DirectX)");
                return false;
            }

            int prontos = 0;
            foreach (string[] r in Runtimes)
            {
                if (Instalado(r[1]))
                {
                    Console.WriteLine("  ✅ " + r[0] + ": já instalado.");
                    prontos++;
                    continue;
                }
                Console.WriteLine("  ⬇️ " + r[0] + ": instalando...");
                ResultadoProcesso p = Processos.Executar("winget.exe", "install --id " + r[1] +
                    " --exact --silent --accept-package-agreements --accept-source-agreements --source winget", 20 * 60 * 1000, false);
                if (Instalado(r[1])) { Console.WriteLine("     ✅ instalado e conferido."); prontos++; }
                else if (p.TempoEsgotado) Console.WriteLine("     ⚠️ ainda não terminou depois de 20 minutos; confira mais tarde.");
                else Console.WriteLine("     ⚠️ não instalou (código 0x" + p.Codigo.ToString("X8") + "); confira a internet e tente de novo.");
            }
            Console.WriteLine("  Resultado: " + prontos + " de " + Runtimes.Length + " runtimes presentes.");
            return prontos == Runtimes.Length;
        }
    }
}
