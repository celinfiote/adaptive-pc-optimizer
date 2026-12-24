using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;

namespace AdaptivePCOptimizer
{
    // Interface: menu, linha de comando e textos. As decisões ficam nos outros arquivos de src\.
    //
    // Códigos de saída: 0 = feito, 1 = falhou ou ficou incompleto, 2 = uso incorreto,
    // 3 = cancelado por quem está usando.
    static class Program
    {
        const int Feito = 0, Falhou = 1, UsoIncorreto = 2, Cancelado = 3;
        static Opcoes opcoes;

        static int Main(string[] args)
        {
            // Sem isto o console usa a página de código antiga: emojis viram "??" e o "•" vira o
            // caractere 7, que faz o computador APITAR a cada linha. O valor volta ao que era na
            // saída, porque o console continua aberto depois do programa.
            Encoding anterior = Console.OutputEncoding;
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch (IOException) { }
            try { return Rodar(args); }
            finally { try { Console.OutputEncoding = anterior; } catch (IOException) { } }
        }

        static int Rodar(string[] args)
        {
            opcoes = Opcoes.Interpretar(args);
            if (opcoes.Erro != null)
            {
                Cor(ConsoleColor.Red, "❌ " + opcoes.Erro);
                Ajuda();
                return UsoIncorreto;
            }
            if (opcoes.Comando == Comando.Menu && Console.IsInputRedirected)
            {
                Cor(ConsoleColor.Red, "❌ O menu precisa de um teclado. Sem ele, use uma das opções abaixo.");
                Ajuda();
                return UsoIncorreto;
            }
            if (opcoes.PrecisaAdmin && !EhAdministrador()) return AbrirComoAdministrador(args);
            if (opcoes.SidUsuario == null) opcoes.SidUsuario = WindowsIdentity.GetCurrent().User.Value;

            int codigo = opcoes.Comando == Comando.Menu ? Menu() : Executar(opcoes.Comando);
            if (opcoes.Pausar) EsperarTecla("\nPressione qualquer tecla para fechar...");
            return codigo;
        }

        // ------------------------------------------------------------ administrador

        public static bool EhAdministrador()
        {
            return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        }

        static int AbrirComoAdministrador(string[] args)
        {
            Cor(ConsoleColor.Yellow, "Pedindo permissão de Administrador (necessária para alterar o Windows)...");
            bool menu = opcoes.Comando == Comando.Menu;
            List<string> a = new List<string>(args);
            // Os ajustes "do usuário" precisam ir para quem está usando o PC, mesmo que a senha
            // digitada no UAC seja de outra conta.
            a.Add("--usuario-sid");
            a.Add(WindowsIdentity.GetCurrent().User.Value);
            // A janela elevada é outra: sem a pausa ela fecharia antes de alguém ler o resultado.
            if (!menu && !opcoes.Pausar) a.Add("--pausar");

            ProcessStartInfo psi = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, string.Join(" ", a.ToArray()));
            psi.UseShellExecute = true;
            psi.Verb = "runas";
            try
            {
                using (Process p = Process.Start(psi))
                {
                    if (menu) return Feito;
                    p.WaitForExit();
                    return p.ExitCode;
                }
            }
            catch (Win32Exception ex)
            {
                Cor(ConsoleColor.Red, "❌ Sem a permissão, nada foi feito: " + ex.Message);
                if (menu || opcoes.Pausar) EsperarTecla("Pressione qualquer tecla para sair...");
                return Cancelado;
            }
        }

        // ------------------------------------------------------------ menu

        static int Menu()
        {
            try { Console.Title = "Adaptive PC Optimizer " + Compilacao.Versao; } catch (IOException) { }
            while (true)
            {
                Console.Clear();
                Cor(ConsoleColor.Cyan, "ADAPTIVE PC OPTIMIZER " + Compilacao.Versao);
                Console.WriteLine("Otimização reversível do Windows, drivers e runtimes oficiais\n");
                // Sem emojis dentro da moldura: a largura deles muda de um console para outro.
                Cor(ConsoleColor.Green,
                    "┌──────────────────────────────────────────────────────────────┐\n" +
                    "│                        MENU DE OPÇÕES                        │\n" +
                    "├──────────────────────────────────────────────────────────────┤\n" +
                    "│  [1] OTIMIZAR MEU PC                                         │\n" +
                    "│  [2] FORMATEI MEU PC AGORA (instalar drivers e runtimes)     │\n" +
                    "│  [3] VERIFICAR HARDWARE E AJUSTES ATIVOS                     │\n" +
                    "│  [4] DESFAZER OTIMIZAÇÃO (restaurar valores originais)       │\n" +
                    "│  [5] VERIFICAR SE HÁ DRIVERS NOVOS (sem instalar)            │\n" +
                    "│  [0] SAIR                                                    │\n" +
                    "└──────────────────────────────────────────────────────────────┘");
                Console.Write("\nEscolha uma opção [0-5]: ");
                char tecla = Console.ReadKey(true).KeyChar;
                Console.WriteLine(tecla + "\n");
                if (tecla == '0') return Feito;

                Comando[] comandos = { Comando.Otimizar, Comando.Drivers, Comando.Status, Comando.Desfazer, Comando.VerificarDrivers };
                if (tecla < '1' || tecla > '5')
                {
                    Cor(ConsoleColor.Red, "Opção inválida.");
                    System.Threading.Thread.Sleep(1000);
                    continue;
                }
                Executar(comandos[tecla - '1']);
                EsperarTecla("\nPressione qualquer tecla para voltar ao menu...");
            }
        }

        static int Executar(Comando c)
        {
            switch (c)
            {
                case Comando.Versao:
                    Console.WriteLine("Adaptive PC Optimizer " + Compilacao.Versao);
                    Console.WriteLine("fonte sha256: " + Compilacao.HashFonte);
                    return Feito;
                case Comando.Ajuda: Ajuda(); return Feito;
                case Comando.VerificarDrivers: return Drivers.Verificar();
                case Comando.Drivers: return Drivers.Instalar(Hardware.Detectar());
                case Comando.Status: return Status();
                case Comando.Desfazer: return Desfazer();
                default: return Otimizar();
            }
        }

        static void Ajuda()
        {
            Console.WriteLine("\nUso: AdaptivePCOptimizer.exe [opção]     (sem opção: abre o menu)");
            Console.WriteLine("  --apply           otimiza o PC");
            Console.WriteLine("  --restore         desfaz a otimização");
            Console.WriteLine("  --status          mostra o hardware e o estado de cada ajuste (só leitura)");
            Console.WriteLine("  --drivers         instala drivers e runtimes oficiais");
            Console.WriteLine("  --check-drivers   mostra se há drivers novos (só leitura)");
            Console.WriteLine("  --version         versão e impressão digital do código-fonte");
            Console.WriteLine("Para scripts:");
            Console.WriteLine("  --sem-perguntas           nenhuma pergunta; a resposta é sempre \"não\"");
            Console.WriteLine("  --sem-ponto-restauracao   com --apply: não cria o Ponto de Restauração do Windows");
            Console.WriteLine("  --pausar                  espera uma tecla antes de fechar");
        }

        // ------------------------------------------------------------ ações

        static Registro NovoRegistro() { return new Registro(null, opcoes.SidUsuario); }

        static Otimizador NovoOtimizador(Registro reg)
        {
            return new Otimizador(reg, new Rede(), PastaDeDiarios(), Environment.MachineName);
        }

        static string PastaDeDiarios() { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backups"); }

        static List<Ajuste> MontarAjustes(PerfilHardware hw, Registro reg)
        {
            return Ajustes.Montar(hw, reg, Hardware.ProcurarGodot(Hardware.PastasDoGodot(opcoes.SidUsuario)));
        }

        static void MostrarHardware(PerfilHardware hw)
        {
            Console.WriteLine("  Processador:   " + hw.Cpu + " (" + hw.Threads + " threads)");
            Console.WriteLine("  Placa de vídeo: " + hw.Gpu + (hw.SuportaHags ? " (HAGS " + (hw.HagsAtivo ? "ligado agora" : "disponível, desligado agora") + ")" : " (sem HAGS)"));
            Console.WriteLine("  Memória RAM:   " + hw.RamGB + " GB instalados");
            Console.WriteLine("  Windows:       compilação " + hw.Build + "\n");
        }

        static int Status()
        {
            PerfilHardware hw = Hardware.Detectar();
            Registro reg = NovoRegistro();
            Otimizador o = NovoOtimizador(reg);
            Console.WriteLine("📊 HARDWARE E AJUSTES — lidos agora, nada é alterado\n");
            MostrarHardware(hw);

            ResultadoAplicacao r = new ResultadoAplicacao();
            Dictionary<Ajuste, string> atuais = new Dictionary<Ajuste, string>();
            foreach (Ajuste a in MontarAjustes(hw, reg))
            {
                ValorRegistro v = o.LerAtual(a);
                (v != null && v.Igual(a.Alvo) ? r.JaEstavam : r.Falhas).Add(a);
                atuais[a] = v == null ? "sem permissão para ler" : v.Existe ? "agora: " + v.ParaDiario() : "padrão do Windows";
            }
            Dictionary<string, string> rede = new Rede().Ler();
            foreach (KeyValuePair<string, string> alvo in Rede.Alvos)
            {
                Ajuste a = Otimizador.AjusteDeRede(alvo.Key, alvo.Value);
                string v;
                bool lido = rede.TryGetValue(alvo.Key, out v);
                (lido && v == alvo.Value ? r.JaEstavam : r.Falhas).Add(a);
                atuais[a] = lido ? "agora: " + v : "não foi possível ler";
            }

            List<Linha> linhas = Agrupar(r, atuais);
            int ativos = 0;
            foreach (Linha l in linhas) if (l.Certos == l.Total) ativos++;
            MostrarLinhas(linhas, "[ativo]  ", "[inativo]");
            Console.WriteLine("\n  " + ativos + " de " + linhas.Count + " ajustes ativos.");
            int pendentes = Diario.Pendentes(PastaDeDiarios()).Length;
            Console.WriteLine(pendentes > 0 ? "  Há otimização para desfazer pela opção [4] (" + pendentes + " diário(s))."
                                            : "  Não há diário de alterações nesta pasta (nada para a opção [4] desfazer).");
            return Feito;
        }

        static int Otimizar()
        {
            PerfilHardware hw = Hardware.Detectar();
            Registro reg = NovoRegistro();
            Otimizador o = NovoOtimizador(reg);
            List<Ajuste> ajustes = MontarAjustes(hw, reg);
            Console.WriteLine("⚡ OTIMIZAR MEU PC\n");
            MostrarHardware(hw);

            if (!opcoes.SemPontoRestauracao)
            {
                Console.WriteLine("Criando o Ponto de Restauração do Windows (até alguns minutos)...");
                if (CriarPontoDeRestauracao()) Cor(ConsoleColor.Green, "✅ Ponto de Restauração criado.");
                else
                {
                    Cor(ConsoleColor.Yellow, "⚠️ O Windows não criou o Ponto de Restauração (Proteção do Sistema bloqueada ou sem espaço).");
                    Console.WriteLine("   O diário do programa ainda permite desfazer cada ajuste pela opção [4].");
                    if (!Perguntar("   Continuar sem o Ponto de Restauração? (S/N): "))
                    {
                        Console.WriteLine("\nCancelado. Nada foi alterado.");
                        return Cancelado;
                    }
                }
            }

            Console.WriteLine("\nAplicando...");
            ResultadoAplicacao r = o.Aplicar(ajustes);
            MostrarLinhas(Agrupar(r, null), "[ok]    ", "[FALHOU]");
            foreach (string p in r.RedeIgnorada) Console.WriteLine("  [não alterado] TCP global: " + p + " (não foi possível ler o valor atual)");

            Console.WriteLine();
            if (r.ErroDiario != null)
            {
                Cor(ConsoleColor.Red, "❌ Parei porque não consegui gravar o diário de alterações: " + r.ErroDiario);
                Console.WriteLine("   Alterados antes da parada: " + r.Aplicados.Count + ". Copie o programa para uma pasta em que se possa gravar.");
                return Falhou;
            }
            string conta = r.Aplicados.Count + " alterados agora, " + r.JaEstavam.Count + " já estavam ativos";
            if (r.Falhas.Count > 0) Cor(ConsoleColor.Yellow, "⚠️ OTIMIZAÇÃO PARCIAL: " + conta + ", " + r.Falhas.Count + " falharam.");
            else if (r.Aplicados.Count == 0) Cor(ConsoleColor.Green, "✅ Nada a fazer: todos os ajustes já estavam ativos.");
            else Cor(ConsoleColor.Green, "✅ OTIMIZAÇÃO CONCLUÍDA: " + conta + ".");
            if (r.Diario != null)
            {
                Console.WriteLine("   Diário para desfazer (opção [4]): " + r.Diario);
                Console.WriteLine("   Reinicie o computador para todos os ajustes valerem.");
            }
            return r.Falhas.Count == 0 ? Feito : Falhou;
        }

        static int Desfazer()
        {
            Console.WriteLine("🛡️ DESFAZER OTIMIZAÇÃO\n");
            ResultadoRestauracao r = NovoOtimizador(NovoRegistro()).Desfazer();

            foreach (string m in r.Recusados) Cor(ConsoleColor.Red, "❌ Diário recusado, nada dele foi aplicado — " + m);
            if (r.Diarios > 0 && r.Falhas.Count == 0)
            {
                Cor(ConsoleColor.Green, "✅ " + r.Restaurados + " valores voltaram ao estado original.");
                Console.WriteLine("   Reinicie o computador para tudo valer.");
            }
            else if (r.Diarios > 0)
            {
                Cor(ConsoleColor.Yellow, "⚠️ " + r.Restaurados + " valores restaurados; " + r.Falhas.Count + " falharam (dá para tentar de novo):");
                foreach (string f in r.Falhas) Console.WriteLine("   - " + f);
            }
            else if (r.Recusados.Count == 0)
            {
                Console.WriteLine(File.Exists(Path.Combine(PastaDeDiarios(), "latest_backup.json"))
                    ? "⚠️ Só há backup no formato antigo, que não identifica o que foi alterado. Use o Ponto de Restauração."
                    : "Não há nada para desfazer: nenhum diário pendente em " + PastaDeDiarios());
            }

            bool completo = r.Falhas.Count == 0 && r.Recusados.Count == 0;
            if (!completo || r.Diarios == 0)
            {
                Console.WriteLine("\n💡 O Ponto de Restauração \"Adaptive PC Optimizer\" também desfaz tudo, pela Restauração do Sistema.");
                if (Perguntar("   Abrir a Restauração do Sistema agora? (S/N): "))
                {
                    try { using (Process.Start("rstrui.exe")) { } }
                    catch (Win32Exception ex) { Console.WriteLine("   ⚠️ Não abriu: " + ex.Message); }
                }
            }
            return completo ? Feito : Falhou;
        }

        // Compara o maior SequenceNumber, não a contagem: sem espaço, o Windows apaga um ponto
        // antigo ao criar o novo e a contagem fica igual. A frequência vai a zero por um instante
        // porque o Windows ignora em silêncio um segundo ponto nas mesmas 24 horas.
        static bool CriarPontoDeRestauracao()
        {
            const string script = @"
$ErrorActionPreference = 'SilentlyContinue'
$antes = [int](Get-ComputerRestorePoint | Measure-Object SequenceNumber -Maximum).Maximum
Enable-ComputerRestore -Drive ($env:SystemDrive + '\')
$k = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore'
$n = 'SystemRestorePointCreationFrequency'
$velho = (Get-ItemProperty $k -Name $n).$n
try {
  Set-ItemProperty $k -Name $n -Value 0 -Type DWord
  Checkpoint-Computer -Description 'Adaptive PC Optimizer' -RestorePointType MODIFY_SETTINGS
} finally {
  if ($null -eq $velho) { Remove-ItemProperty $k -Name $n } else { Set-ItemProperty $k -Name $n -Value $velho -Type DWord }
}
$depois = [int](Get-ComputerRestorePoint | Measure-Object SequenceNumber -Maximum).Maximum
if ($depois -gt $antes) { 'PONTO_CRIADO' }";
            return Processos.PowerShell(script, 300000).Saida.Contains("PONTO_CRIADO");
        }

        // ------------------------------------------------------------ tela

        // Ajustes iguais em vários lugares (um por interface de rede) viram uma linha só.
        class Linha { public string Grupo, Texto, Atual; public int Certos, Total; }

        static List<Linha> Agrupar(ResultadoAplicacao r, Dictionary<Ajuste, string> atuais)
        {
            List<Linha> linhas = new List<Linha>();
            foreach (List<Ajuste> lista in new List<Ajuste>[] { r.Aplicados, r.JaEstavam, r.Falhas })
                foreach (Ajuste a in lista)
                {
                    Linha l = linhas.Find(x => x.Grupo == a.Grupo && x.Texto == a.Descricao);
                    if (l == null) linhas.Add(l = new Linha { Grupo = a.Grupo, Texto = a.Descricao });
                    l.Total++;
                    if (lista != r.Falhas) l.Certos++;
                    else if (atuais != null) l.Atual = atuais[a];
                }
            return linhas;
        }

        static void MostrarLinhas(List<Linha> linhas, string certo, string errado)
        {
            List<string> grupos = new List<string>();
            foreach (Linha l in linhas) if (!grupos.Contains(l.Grupo)) grupos.Add(l.Grupo);
            foreach (string g in grupos)
            {
                Cor(ConsoleColor.Cyan, "  " + g);
                foreach (Linha l in linhas.FindAll(x => x.Grupo == g))
                {
                    string partes = l.Total > 1 ? " (" + l.Certos + " de " + l.Total + ")" : "";
                    Console.WriteLine("    " + (l.Certos == l.Total ? certo : errado) + " " + l.Texto + partes + (l.Atual != null ? " — " + l.Atual : ""));
                }
            }
        }

        static void Cor(ConsoleColor cor, string texto)
        {
            Console.ForegroundColor = cor;
            Console.WriteLine(texto);
            Console.ResetColor();
        }

        static bool Perguntar(string pergunta)
        {
            if (opcoes.SemPerguntas || Console.IsInputRedirected) return false;
            Console.Write(pergunta);
            while (true)
            {
                char c = char.ToUpperInvariant(Console.ReadKey(true).KeyChar);
                if (c == 'S' || c == 'Y') { Console.WriteLine("S"); return true; }
                if (c == 'N') { Console.WriteLine("N"); return false; }
            }
        }

        static void EsperarTecla(string texto)
        {
            if (Console.IsInputRedirected) return;
            Console.WriteLine(texto);
            Console.ReadKey(true);
        }
    }
}
