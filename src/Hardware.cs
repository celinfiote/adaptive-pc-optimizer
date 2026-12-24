using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AdaptivePCOptimizer
{
    class PerfilHardware
    {
        public string Cpu = "Desconhecida";
        public int Threads = Environment.ProcessorCount;
        public string Gpu = "Desconhecida";
        public string FabricanteGpu = "";   // "NVIDIA" | "AMD" | "Intel" | ""
        public bool SuportaHags;
        public bool HagsAtivo;              // estado do driver agora, não o que está no Registro
        public double RamGB;
        public int Build;
    }

    class Gpu
    {
        public readonly string Nome;
        public readonly string Fabricante;

        public Gpu(string nome, string idPnp)
        {
            Nome = nome;
            // Pelo barramento PCI, não pelo nome: logo depois de formatar, a placa aparece como
            // "Microsoft Basic Display Adapter".
            string id = (idPnp ?? "").ToUpperInvariant();
            Fabricante = id.Contains("VEN_10DE") ? "NVIDIA" : id.Contains("VEN_1002") ? "AMD" : id.Contains("VEN_8086") ? "Intel" : "";
        }
    }

    static class Hardware
    {
        public static PerfilHardware Detectar()
        {
            PerfilHardware hw = new PerfilHardware();

            using (RegistryKey k = Registry.LocalMachine.OpenSubKey("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0"))
                if (k != null) hw.Cpu = Convert.ToString(k.GetValue("ProcessorNameString", hw.Cpu)).Trim();

            // Environment.OSVersion mente (6.2) em programas sem manifesto de compatibilidade.
            using (RegistryKey k = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion"))
                if (k != null) int.TryParse(Convert.ToString(k.GetValue("CurrentBuildNumber")), out hw.Build);

            hw.RamGB = RamInstalada();

            Gpu gpu = EscolherGpu(ListarGpus());
            hw.Gpu = gpu.Nome;
            hw.FabricanteGpu = gpu.Fabricante;

            LerHags(out hw.SuportaHags, out hw.HagsAtivo);
            return hw;
        }

        // Memória INSTALADA. Bug corrigido: a memória visível ao Windows é sempre um pouco menor
        // (15,9 num PC de 16 GB, ou menos com vídeo integrado), então a condição "16 GB ou mais"
        // nunca valia justamente nas máquinas de 16 GB.
        static double RamInstalada()
        {
            long kb;
            if (GetPhysicallyInstalledSystemMemory(out kb)) return Math.Round(kb / 1024.0 / 1024.0, 1);
            // Máquina virtual sem tabela SMBIOS: resta a memória visível.
            MemoryStatusEx m = new MemoryStatusEx();
            m.Tamanho = (uint)Marshal.SizeOf(typeof(MemoryStatusEx));
            return GlobalMemoryStatusEx(ref m) ? Math.Round(m.TotalFisica / 1024.0 / 1024.0 / 1024.0, 1) : 0;
        }

        static List<Gpu> ListarGpus()
        {
            List<Gpu> gpus = new List<Gpu>();
            try
            {
                using (ManagementObjectSearcher b = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_VideoController"))
                    foreach (ManagementObject o in b.Get()) gpus.Add(new Gpu(Convert.ToString(o["Name"]), Convert.ToString(o["PNPDeviceID"])));
            }
            catch (ManagementException) { }
            catch (COMException) { }
            return gpus;
        }

        // Placa dedicada antes da integrada: "Radeon RX" e "Arc A/B" são dedicadas,
        // "Radeon(TM) Graphics" e "Intel UHD" são integradas.
        public static Gpu EscolherGpu(IEnumerable<Gpu> gpus)
        {
            Gpu melhor = new Gpu("Desconhecida", "");
            int nota = 0;
            foreach (Gpu g in gpus)
            {
                int n = g.Fabricante == "NVIDIA" ? 3
                      : Regex.IsMatch(g.Nome, "Radeon RX|Radeon Pro|Arc(\\(TM\\))? [AB]\\d", RegexOptions.IgnoreCase) ? 3
                      : g.Fabricante != "" ? 2 : 1;
                if (n > nota) { nota = n; melhor = g; }
            }
            return melhor;
        }

        // Executáveis do Godot nas pastas dadas (até 3 níveis abaixo). O Windows aplica
        // prioridade pelo NOME do executável, que no Godot muda a cada versão.
        public static string[] ProcurarGodot(IEnumerable<string> pastas)
        {
            SortedSet<string> nomes = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string p in pastas) ProcurarGodot(p, 3, nomes);
            string[] r = new string[nomes.Count];
            nomes.CopyTo(r);
            return r;
        }

        static void ProcurarGodot(string pasta, int niveis, SortedSet<string> nomes)
        {
            try
            {
                foreach (string f in Directory.GetFiles(pasta, "Godot*.exe")) nomes.Add(Path.GetFileName(f));
                if (niveis == 0) return;
                foreach (string d in Directory.GetDirectories(pasta))
                    if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0) ProcurarGodot(d, niveis - 1, nomes);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
            catch (ArgumentException) { }   // caminho inválido (ex.: entrada torta no PATH)
        }

        // Onde o Godot costuma ficar: ele não tem instalador, é um .exe solto.
        public static string[] PastasDoGodot(string sidUsuario)
        {
            List<string> pastas = new List<string>();
            string perfil = null;
            using (RegistryKey k = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\ProfileList\\" + sidUsuario))
                if (k != null) perfil = Convert.ToString(k.GetValue("ProfileImagePath"));
            if (!string.IsNullOrEmpty(perfil))
                foreach (string s in new string[] { "Desktop", "Downloads", "Documents", "Godot", "scoop\\apps", "AppData\\Local\\Programs", "AppData\\Local\\Microsoft\\WinGet\\Packages" })
                    pastas.Add(Path.Combine(perfil, s));
            foreach (Environment.SpecialFolder f in new Environment.SpecialFolder[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
            {
                string pf = Environment.GetFolderPath(f);
                pastas.Add(Path.Combine(pf, "Godot"));
                pastas.Add(Path.Combine(pf, "Steam\\steamapps\\common\\Godot Engine"));
            }
            pastas.Add("C:\\Godot");
            return pastas.ToArray();
        }

        // ------------------------------------------------------------------
        // HAGS: pergunta ao próprio kernel gráfico. Bug corrigido: a lista por nome procurava
        // "RX 6000" e "RX 7000" ao pé da letra, então nenhuma RX 6600, 6700 XT ou 7800 XT era
        // reconhecida, e qualquer NVIDIA antiga era dada como compatível.
        // ------------------------------------------------------------------
        const int WDDM_2_7_CAPS = 70;   // KMTQAITYPE_WDDM_2_7_CAPS: bit 0 = suporta, bit 1 = ligado

        static void LerHags(out bool suporta, out bool ativo)
        {
            suporta = false;
            ativo = false;
            int tamanho = Marshal.SizeOf(typeof(InfoAdaptador));
            EnumAdaptadores e = new EnumAdaptadores();
            e.Quantidade = 32;
            e.Adaptadores = Marshal.AllocHGlobal(tamanho * 32);
            IntPtr caps = Marshal.AllocHGlobal(4);
            try
            {
                if (D3DKMTEnumAdapters2(ref e) != 0) return;
                for (int i = 0; i < e.Quantidade; i++)
                {
                    InfoAdaptador a = (InfoAdaptador)Marshal.PtrToStructure(new IntPtr(e.Adaptadores.ToInt64() + i * tamanho), typeof(InfoAdaptador));
                    ConsultaAdaptador c = new ConsultaAdaptador();
                    c.Adaptador = a.Adaptador;
                    c.Tipo = WDDM_2_7_CAPS;
                    c.Dados = caps;
                    c.Tamanho = 4;
                    Marshal.WriteInt32(caps, 0);
                    if (D3DKMTQueryAdapterInfo(ref c) == 0)
                    {
                        int bits = Marshal.ReadInt32(caps);
                        suporta |= (bits & 1) != 0;
                        ativo |= (bits & 2) != 0;
                    }
                    D3DKMTCloseAdapter(ref a.Adaptador);
                }
            }
            catch (EntryPointNotFoundException) { }   // Windows anterior ao HAGS
            finally
            {
                Marshal.FreeHGlobal(e.Adaptadores);
                Marshal.FreeHGlobal(caps);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct InfoAdaptador { public uint Adaptador; public uint LuidBaixo; public int LuidAlto; public uint Fontes; public int RegioesPrecisas; }

        [StructLayout(LayoutKind.Sequential)]
        struct EnumAdaptadores { public uint Quantidade; public IntPtr Adaptadores; }

        [StructLayout(LayoutKind.Sequential)]
        struct ConsultaAdaptador { public uint Adaptador; public int Tipo; public IntPtr Dados; public uint Tamanho; }

        [StructLayout(LayoutKind.Sequential)]
        struct MemoryStatusEx
        {
            public uint Tamanho; public uint Uso; public ulong TotalFisica; public ulong LivreFisica;
            public ulong TotalPagina; public ulong LivrePagina; public ulong TotalVirtual; public ulong LivreVirtual; public ulong LivreEstendida;
        }

        [DllImport("gdi32.dll")] static extern int D3DKMTEnumAdapters2(ref EnumAdaptadores e);
        [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref ConsultaAdaptador c);
        [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref uint adaptador);
        [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static extern bool GetPhysicallyInstalledSystemMemory(out long kb);
        [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx m);
    }
}
