using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AdaptivePCOptimizer
{
    class Ajuste
    {
        public string Grupo;
        public string Descricao;
        public string Chave;
        public string Valor;
        public ValorRegistro Alvo;
        public string LidoPor;   // componente do Windows (em System32) que consome o valor
    }

    // Lista única dos ajustes de Registro. Aplicar, status e desfazer usam esta mesma lista,
    // então o status nunca fica devendo um ajuste que a otimização faz.
    //
    // Regra pra entrar aqui: algum componente do Windows precisa LER o valor (campo LidoPor,
    // conferido pelos testes). Saíram na versão 1.1, porque nenhum binário do Windows 11 os lê
    // ou porque gravavam o que já é o padrão:
    //   DirectXShaderCacheSize, Direct3D\MaxFrameLatency, LargeSystemCache, "GPU Priority",
    //   "SFIO Priority", TCPNoDelay (só o MSMQ/MSDTC lê), DWM Composition/EnableAeroPeek e a
    //   prioridade do csrss.exe (que já roda em prioridade Alta).
    static class Ajustes
    {
        const string Controle = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\";
        const string Mmcss = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile";
        const string Interfaces = "HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces";
        const string Memoria = Controle + "Session Manager\\Memory Management";
        const string Mouse = "HKCU\\Control Panel\\Mouse";
        const string Teclado = "HKCU\\Control Panel\\Keyboard";
        const string GameDvr = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\GameDVR";
        const string GameDvrPolitica = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR";
        const string GameConfig = "HKCU\\System\\GameConfigStore";
        public const string Ifeo = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Image File Execution Options";

        public static List<Ajuste> Montar(PerfilHardware hw, Registro reg, string[] executaveisGodot)
        {
            List<Ajuste> l = new List<Ajuste>();

            string g = "CPU e escalonador";
            Dword(l, g, "Prioridade 3:1 ao programa em primeiro plano, com fatias curtas de CPU", Controle + "PriorityControl", "Win32PrioritySeparation", 0x26, "ntoskrnl.exe");
            Dword(l, g, "Sem limite de pacotes de rede durante áudio e vídeo", Mmcss, "NetworkThrottlingIndex", 0xFFFFFFFF, "drivers\\mmcss.sys");
            Dword(l, g, "Reserva de CPU para tarefas de fundo reduzida de 20% para 10%", Mmcss, "SystemResponsiveness", 10, "drivers\\mmcss.sys");
            Dword(l, g, "Perfil Games do Windows: prioridade 6", Mmcss + "\\Tasks\\Games", "Priority", 6, "drivers\\mmcss.sys");
            Texto(l, g, "Perfil Games do Windows: categoria alta", Mmcss + "\\Tasks\\Games", "Scheduling Category", "High", "drivers\\mmcss.sys");

            if (hw.SuportaHags)
                Dword(l, "Placa de vídeo", "Agendamento de GPU acelerado por hardware (HAGS)", Controle + "GraphicsDrivers", "HwSchMode", 2, "drivers\\dxgkrnl.sys");

            g = "Mouse e teclado";
            Texto(l, g, "Mouse sem aceleração", Mouse, "MouseSpeed", "0", "win32kbase.sys");
            Texto(l, g, "Mouse sem aceleração (1º limiar)", Mouse, "MouseThreshold1", "0", "win32kbase.sys");
            Texto(l, g, "Mouse sem aceleração (2º limiar)", Mouse, "MouseThreshold2", "0", "win32kbase.sys");
            Texto(l, g, "Velocidade do ponteiro no ponto neutro (6/11)", Mouse, "MouseSensitivity", "10", "win32kbase.sys");
            Texto(l, g, "Teclado: menor espera antes de repetir", Teclado, "KeyboardDelay", "0", "win32kbase.sys");
            Texto(l, g, "Teclado: repetição na velocidade máxima", Teclado, "KeyboardSpeed", "31", "win32kbase.sys");

            g = "Disco e memória";
            Dword(l, g, "NTFS: mais memória para o cache de metadados", Controle + "FileSystem", "NtfsMemoryUsage", 2, "drivers\\ntfs.sys");
            Dword(l, g, "NTFS: não grava a data de último acesso a cada leitura", Controle + "FileSystem", "NtfsDisableLastAccessUpdate", 1, "drivers\\ntfs.sys");
            if (hw.RamGB >= 16)
                Dword(l, g, "Kernel e drivers sempre na memória RAM (16 GB ou mais)", Memoria, "DisablePagingExecutive", 1, "ntoskrnl.exe");

            g = "Rede";
            foreach (string id in reg.Subchaves(Interfaces))
            {
                Dword(l, g, "Confirma cada pacote TCP na hora", Interfaces + "\\" + id, "TcpAckFrequency", 1, "drivers\\tcpip.sys");
                Dword(l, g, "Sem espera para confirmar pacotes TCP", Interfaces + "\\" + id, "TcpDelAckTicks", 0, "drivers\\tcpip.sys");
            }

            g = "Jogos e desenvolvimento";
            foreach (string exe in executaveisGodot)
            {
                Dword(l, g, exe + ": prioridade de CPU alta", Ifeo + "\\" + exe + "\\PerfOptions", "CpuPriorityClass", 3, "ntoskrnl.exe");
                Dword(l, g, exe + ": prioridade de disco alta", Ifeo + "\\" + exe + "\\PerfOptions", "IoPriority", 3, "ntoskrnl.exe");
            }
            Dword(l, g, "Gravação de jogos em segundo plano desligada", GameConfig, "GameDVR_Enabled", 0, "ResourcePolicyServer.dll");
            Dword(l, g, "Captura da Xbox Game Bar desligada", GameDvr, "AppCaptureEnabled", 0, "bcastdvruserservice.dll");
            Dword(l, g, "Captura da Xbox Game Bar desligada (política do PC)", GameDvrPolitica, "AllowGameDVR", 0, "bcastdvruserservice.dll");
            return l;
        }

        static void Dword(List<Ajuste> l, string grupo, string descricao, string chave, string valor, uint alvo, string lidoPor)
        {
            Incluir(l, grupo, descricao, chave, valor, ValorRegistro.Dword(alvo), lidoPor);
        }

        static void Texto(List<Ajuste> l, string grupo, string descricao, string chave, string valor, string alvo, string lidoPor)
        {
            Incluir(l, grupo, descricao, chave, valor, ValorRegistro.Texto(alvo), lidoPor);
        }

        static void Incluir(List<Ajuste> l, string grupo, string descricao, string chave, string valor, ValorRegistro alvo, string lidoPor)
        {
            Ajuste a = new Ajuste();
            a.Grupo = grupo; a.Descricao = descricao; a.Chave = chave; a.Valor = valor; a.Alvo = alvo; a.LidoPor = lidoPor;
            l.Add(a);
        }

        // ------------------------------------------------------------------
        // O que um diário pode mandar desfazer. O arquivo fica numa pasta que qualquer programa
        // do usuário consegue editar e é aplicado como Administrador: sem esta lista, um diário
        // adulterado gravaria em qualquer lugar do Registro. Inclui o que a versão 1.0 alterava.
        // ------------------------------------------------------------------
        static readonly string[] Desfaziveis = {
            Controle + "PriorityControl|Win32PrioritySeparation",
            Controle + "GraphicsDrivers|HwSchMode",
            Controle + "FileSystem|NtfsMemoryUsage|NtfsDisableLastAccessUpdate",
            Memoria + "|DisablePagingExecutive|LargeSystemCache",
            Mmcss + "|NetworkThrottlingIndex|SystemResponsiveness",
            Mmcss + "\\Tasks\\Games|Priority|Scheduling Category|GPU Priority|SFIO Priority",
            Mouse + "|MouseSpeed|MouseThreshold1|MouseThreshold2|MouseSensitivity",
            Teclado + "|KeyboardDelay|KeyboardSpeed",
            Interfaces + "\\*|TcpAckFrequency|TcpDelAckTicks|TCPNoDelay",
            Ifeo + "\\Godot*.exe\\PerfOptions|CpuPriorityClass|IoPriority",
            Ifeo + "\\csrss.exe\\PerfOptions|CpuPriorityClass",
            GameConfig + "|GameDVR_Enabled",
            GameDvr + "|AppCaptureEnabled",
            GameDvrPolitica + "|AllowGameDVR",
            "HKCU\\Software\\Microsoft\\Direct3D|MaxFrameLatency",
            "HKLM\\SOFTWARE\\Microsoft\\Direct3D|MaxFrameLatency",
            "HKCU\\Software\\Microsoft\\DirectX\\UserGpuPreferences|DirectXShaderCacheSize",
            "HKCU\\Software\\Microsoft\\Windows\\DWM|Composition|EnableAeroPeek" };

        static string SemUsuario(string chave) { return Regex.Replace(chave, "^HKU\\\\S-[0-9-]+\\\\", "HKCU\\", RegexOptions.IgnoreCase); }

        // '*' vale por um trecho sem barra.
        static bool Casa(string modelo, string chave, string final)
        {
            string padrao = "^" + Regex.Escape(modelo).Replace("\\*", "[^\\\\]+") + final;
            return Regex.IsMatch(chave, padrao, RegexOptions.IgnoreCase);
        }

        public static bool PodeDesfazer(string chave, string valor)
        {
            chave = SemUsuario(chave);
            foreach (string d in Desfaziveis)
            {
                string[] p = d.Split('|');
                if (Casa(p[0], chave, "$") && Array.FindIndex(p, 1, v => v.Equals(valor, StringComparison.OrdinalIgnoreCase)) > 0) return true;
            }
            return false;
        }

        // Chave criada pelo programa: a do ajuste ou uma acima dela no caminho.
        public static bool PodeApagarChave(string chave)
        {
            string[] alvo = SemUsuario(chave).Split('\\');
            foreach (string d in Desfaziveis)
            {
                string[] modelo = d.Split('|')[0].Split('\\');
                if (alvo.Length <= modelo.Length && Casa(string.Join("\\", modelo, 0, alvo.Length), string.Join("\\", alvo), "$")) return true;
            }
            return false;
        }
    }
}
