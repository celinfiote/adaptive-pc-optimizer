using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace AdaptivePCOptimizer
{
    // Testes do código de produção (compilados junto com src\*.cs por tests\testar.ps1).
    //
    // Nada aqui toca as configurações reais do Windows: o Registro usado é uma subárvore
    // descartável em HKCU\Software\AdaptivePCOptimizer_Teste_<guid>, onde HKLM\... e HKCU\...
    // são espelhados. Leituras, gravações, permissões e exclusões são do Registro de verdade.
    static class Testes
    {
        static int passaram = 0;
        static readonly List<string> falhas = new List<string>();

        static int Main(string[] args)
        {
            string eu = Assembly.GetExecutingAssembly().Location;
            if (Path.GetFileNameWithoutExtension(eu) == "winget") return WingetFalso(Path.GetDirectoryName(eu), args);
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }

            Teste("Registro: grava e lê cada tipo sem perder nada", RegistroTipos);
            Teste("Registro: valor inexistente não é confundido com vazio", RegistroAusente);

            Teste("Ciclo completo: aplicar e desfazer devolve o Registro idêntico", CicloCompleto);
            Teste("Otimizar duas vezes e desfazer volta ao original de antes da primeira", AplicarDuasVezes);
            Teste("Otimizar de novo sem nada a mudar não cria outro diário", SegundaVezSemMudanca);
            Teste("Diário vai pro disco antes da escrita (queda no meio é recuperável)", QuedaNoMeio);
            Teste("Sem conseguir gravar o diário, nada é alterado", DiarioImpossivel);
            Teste("Permissão negada aparece como falha, não como sucesso", PermissaoNegada);
            Teste("Falha ao desfazer mantém o diário pra tentar de novo", RestauracaoParcial);
            Teste("Diário já desfeito não é aplicado outra vez", NaoReaplica);
            Teste("Chave criada pelo programa mas usada por outro não é apagada", ChaveCompartilhada);
            Teste("Perfil de usuário não carregado é falha, nunca sucesso", PerfilNaoCarregado);
            Teste("Diário de outro computador é recusado", OutroComputador);
            Teste("Diário corrompido ou truncado é recusado inteiro", DiarioCorrompido);
            Teste("Diário adulterado não escreve fora dos ajustes do programa", DiarioAdulterado);
            Teste("Diário da versão 1.0 ainda é desfeito", DiarioVersaoAnterior);

            Teste("Rede: altera só o que difere e devolve o valor anterior", RedeCiclo);
            Teste("Rede: valor desconhecido não é tocado", RedeDesconhecida);
            Teste("Rede: falha do netsh aparece como falha", RedeFalha);

            Teste("Ajustes seguem o hardware detectado", AjustesPorHardware);
            Teste("Ajustes do Godot só existem quando há Godot", AjustesGodot);
            Teste("Todo ajuste é lido por um componente do Windows", AjustesTemConsumidor);
            Teste("Todo ajuste aplicado pode ser desfeito", AjustesConhecidos);

            Teste("GPU: escolhe a dedicada e reconhece placa ainda sem driver", EscolhaGpu);
            Teste("Hardware desta máquina é detectado", HardwareReal);

            Teste("Processo com muita saída não trava", ProcessoSaidaGrande);
            Teste("Processo que não termina é encerrado no tempo limite", ProcessoTempoLimite);
            Teste("Programa ausente é diferente de programa que falhou", ProcessoAusente);

            Teste("Runtimes: sem winget avisa e não conta como instalado", RuntimesSemWinget);
            Teste("Runtimes: instala só o que falta e confere depois", RuntimesInstala);
            Teste("Runtimes: sem internet aparece como falha", RuntimesSemInternet);
            Teste("Runtimes: winget que diz sucesso sem instalar é falha", RuntimesConfereDepois);

            Teste("Linha de comando: cada opção faz só o que diz", LinhaDeComando);

            Console.WriteLine();
            Console.WriteLine("RESULTADO: " + passaram + " passaram, " + falhas.Count + " falharam");
            foreach (string f in falhas) Console.WriteLine("  FALHOU: " + f);
            return falhas.Count == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------ infraestrutura

        static void Teste(string nome, Action corpo)
        {
            try
            {
                corpo();
                passaram++;
                Console.WriteLine("[ok]     " + nome);
            }
            catch (Exception ex)
            {
                falhas.Add(nome + " -> " + ex.Message);
                Console.WriteLine("[FALHOU] " + nome + "\n         " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        static void Confere(bool condicao, string mensagem)
        {
            if (!condicao) throw new Exception(mensagem);
        }

        static void Igual(object esperado, object obtido, string oque)
        {
            if (!object.Equals(esperado, obtido))
                throw new Exception(oque + ": esperado <" + (esperado ?? "nulo") + ">, obtido <" + (obtido ?? "nulo") + ">");
        }

        // Registro + pasta de diários descartáveis, apagados no Dispose.
        class Bancada : IDisposable
        {
            public readonly string Raiz = "Software\\AdaptivePCOptimizer_Teste_" + Guid.NewGuid().ToString("N");
            public readonly string Pasta = Path.Combine(Path.GetTempPath(), "apo_teste_" + Guid.NewGuid().ToString("N"));
            public readonly Registro Reg;
            public readonly RedeFalsa Rede = new RedeFalsa();
            public string Maquina = "PC-TESTE";
            public readonly List<string> Negadas = new List<string>();   // chaves com escrita bloqueada

            public Bancada()
            {
                Registry.CurrentUser.CreateSubKey(Raiz + "\\HKU\\S-1-5-21-1-2-3-1001").Close();   // perfil carregado
                Directory.CreateDirectory(Pasta);
                Reg = new Registro(Raiz, "S-1-5-21-1-2-3-1001");
            }

            public Otimizador Novo() { return new Otimizador(Reg, Rede, Pasta, Maquina); }

            public void Dispose()
            {
                foreach (string chave in Negadas.ToArray()) Negar(this, chave, false);
                Registry.CurrentUser.DeleteSubKeyTree(Raiz, false);
                Directory.Delete(Pasta, true);
            }

            // Fotografia de toda a subárvore: chaves (inclusive vazias), nomes, tipos e dados.
            public string Foto()
            {
                StringBuilder sb = new StringBuilder();
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Raiz)) Fotografar(k, "", sb);
                return sb.ToString();
            }

            static void Fotografar(RegistryKey k, string caminho, StringBuilder sb)
            {
                sb.Append('[').Append(caminho).Append("]\n");
                string[] nomes = k.GetValueNames();
                Array.Sort(nomes, StringComparer.Ordinal);
                foreach (string n in nomes)
                {
                    object v = k.GetValue(n, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    string texto = v is byte[] ? BitConverter.ToString((byte[])v)
                                 : v is string[] ? string.Join("|", (string[])v) : Convert.ToString(v);
                    sb.Append(n).Append('=').Append(k.GetValueKind(n)).Append(':').Append(texto).Append('\n');
                }
                string[] subs = k.GetSubKeyNames();
                Array.Sort(subs, StringComparer.Ordinal);
                foreach (string s in subs)
                    using (RegistryKey f = k.OpenSubKey(s)) Fotografar(f, caminho + "\\" + s, sb);
            }

            public string[] Diarios() { return Directory.GetFiles(Pasta, "journal_*.txt"); }
        }

        // Só o netsh é simulado: ele muda a rede do computador inteiro e não aceita uma
        // raiz de teste. O ciclo com o netsh real roda em tests\e2e.ps1, na máquina
        // descartável do GitHub Actions.
        class RedeFalsa : Rede
        {
            public Dictionary<string, string> Estado = new Dictionary<string, string> {
                { "autotuninglevel", "normal" }, { "rss", "enabled" }, { "timestamps", "disabled" }, { "ecncapability", "disabled" } };
            public List<string> Chamadas = new List<string>();
            public bool Recusar = false;

            public override Dictionary<string, string> Ler() { return new Dictionary<string, string>(Estado); }
            public override bool Definir(string parametro, string valor)
            {
                Chamadas.Add(parametro + "=" + valor);
                if (Recusar) return false;
                Estado[parametro] = valor;
                return true;
            }
        }

        // Interrompe na enésima gravação, como uma queda de energia entre o diário e a escrita.
        class RegistroQueCai : Registro
        {
            int restantes;
            public RegistroQueCai(Bancada b, int gravacoes) : base(b.Raiz, "S-1-5-21-1-2-3-1001") { restantes = gravacoes; }
            public override bool Gravar(string chave, string nome, ValorRegistro valor)
            {
                if (restantes-- == 0) throw new InvalidOperationException("queda simulada");
                return base.Gravar(chave, nome, valor);
            }
        }

        const string Prioridade = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\PriorityControl";
        const string Mouse = "HKCU\\Control Panel\\Mouse";
        const string Interface1 = "HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\{11111111-1111-1111-1111-111111111111}";
        const string Memoria = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management";

        static PerfilHardware Pc(double ram, bool hags)
        {
            PerfilHardware hw = new PerfilHardware();
            hw.RamGB = ram;
            hw.SuportaHags = hags;
            hw.Build = 26100;
            return hw;
        }

        static List<Ajuste> Catalogo(Registro reg)
        {
            return Ajustes.Montar(Pc(32, true), reg, new string[] { "Godot_v4.7.2-stable_win64.exe" });
        }

        // Um Windows "de fábrica", com valores de tipos variados que precisam voltar iguais.
        static void PrepararWindows(Bancada b)
        {
            b.Reg.Gravar(Prioridade, "Win32PrioritySeparation", ValorRegistro.Dword(2));
            b.Reg.Gravar(Mouse, "MouseSpeed", ValorRegistro.Texto("1"));
            b.Reg.Gravar(Mouse, "MouseThreshold1", ValorRegistro.Texto("6"));
            b.Reg.Gravar(Mouse, "MouseThreshold2", ValorRegistro.Texto("10"));
            b.Reg.Gravar(Mouse, "SmoothMouseXCurve", new ValorRegistro(RegistryValueKind.Binary, new byte[] { 0, 1, 254, 255 }));
            b.Reg.Gravar("HKLM\\SYSTEM\\CurrentControlSet\\Control\\FileSystem", "NtfsDisableLastAccessUpdate", ValorRegistro.Dword(0x80000002));
            b.Reg.Gravar(Interface1, "DhcpIPAddress", ValorRegistro.Texto("192.168.0.10"));
        }

        // ------------------------------------------------------------ Registro

        static void RegistroTipos()
        {
            using (Bancada b = new Bancada())
            {
                ValorRegistro[] valores = {
                    ValorRegistro.Dword(0xFFFFFFFF),
                    ValorRegistro.Dword(0x80000002),
                    ValorRegistro.Texto(""),
                    ValorRegistro.Texto("C:\\pasta com \"aspas\" e barra no fim\\"),
                    new ValorRegistro(RegistryValueKind.ExpandString, "%SystemRoot%\\x"),
                    new ValorRegistro(RegistryValueKind.Binary, new byte[] { 0, 10, 255 }),
                    new ValorRegistro(RegistryValueKind.MultiString, new string[] { "um", "dois \\0 três" }),
                    new ValorRegistro(RegistryValueKind.QWord, 0x1122334455667788L)
                };
                foreach (ValorRegistro v in valores)
                {
                    Confere(b.Reg.Gravar("HKLM\\X", "v", v), "gravação de " + v.Tipo + " deveria funcionar");
                    ValorRegistro lido = b.Reg.Ler("HKLM\\X", "v");
                    Confere(lido.Igual(v), v.Tipo + " voltou diferente: " + lido);
                    // O mesmo valor também precisa sobreviver à ida e volta pelo texto do diário.
                    Confere(ValorRegistro.DoDiario(v.NomeDoTipo, v.ParaDiario(), 3).Igual(v), v.Tipo + " não sobreviveu ao diário");
                }
            }
        }

        static void RegistroAusente()
        {
            using (Bancada b = new Bancada())
            {
                b.Reg.Gravar("HKLM\\X", "vazio", ValorRegistro.Texto(""));
                Confere(b.Reg.Ler("HKLM\\X", "vazio").Existe, "texto vazio existe");
                Confere(!b.Reg.Ler("HKLM\\X", "nada").Existe, "valor ausente não existe");
                Confere(!b.Reg.Ler("HKLM\\Nada", "nada").Existe, "chave ausente não existe");
            }
        }

        // ------------------------------------------------------------ aplicar / desfazer

        static void CicloCompleto()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                b.Rede.Estado["timestamps"] = "enabled";
                string antes = b.Foto();

                ResultadoAplicacao r = b.Novo().Aplicar(Catalogo(b.Reg));
                Igual(0, r.Falhas.Count, "falhas ao aplicar");
                Confere(r.Aplicados.Count > 15, "deveria ter aplicado o catálogo, aplicou " + r.Aplicados.Count);
                Igual("DWord 0x26", b.Reg.Ler(Prioridade, "Win32PrioritySeparation").ToString(), "prioridade aplicada");
                Igual("disabled", b.Rede.Estado["timestamps"], "rede aplicada");
                Confere(b.Foto() != antes, "o Registro deveria ter mudado");

                ResultadoRestauracao d = b.Novo().Desfazer();
                Igual(0, d.Falhas.Count, "falhas ao desfazer");
                Igual(antes, b.Foto(), "Registro depois de desfazer");
                Igual("enabled", b.Rede.Estado["timestamps"], "rede depois de desfazer");
            }
        }

        static void AplicarDuasVezes()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                string antes = b.Foto();
                b.Novo().Aplicar(Catalogo(b.Reg));
                // Algo (Windows Update, outro programa) mexe num ajuste e a pessoa otimiza de novo.
                b.Reg.Gravar(Prioridade, "Win32PrioritySeparation", ValorRegistro.Dword(0x18));
                b.Novo().Aplicar(Catalogo(b.Reg));
                b.Novo().Desfazer();
                Igual(antes, b.Foto(), "Registro depois de otimizar 2x e desfazer 1x");
            }
        }

        static void SegundaVezSemMudanca()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                b.Novo().Aplicar(Catalogo(b.Reg));
                ResultadoAplicacao r = b.Novo().Aplicar(Catalogo(b.Reg));
                Igual(0, r.Aplicados.Count, "nada deveria ser regravado");
                Confere(r.JaEstavam.Count > 15, "os ajustes deveriam constar como já ativos");
                Igual(1, b.Diarios().Length, "quantidade de diários");
            }
        }

        static void QuedaNoMeio()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                string antes = b.Foto();
                bool caiu = false;
                try { new Otimizador(new RegistroQueCai(b, 7), b.Rede, b.Pasta, b.Maquina).Aplicar(Catalogo(b.Reg)); }
                catch (InvalidOperationException) { caiu = true; }
                Confere(caiu, "a queda simulada deveria interromper");
                Confere(b.Foto() != antes, "parte dos ajustes já deveria estar aplicada");
                Igual(0, b.Novo().Desfazer().Falhas.Count, "falhas ao desfazer");
                Igual(antes, b.Foto(), "Registro recuperado depois da queda");
            }
        }

        static void DiarioImpossivel()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                string antes = b.Foto();
                // Um arquivo no lugar da pasta de diários impede qualquer gravação ali.
                string bloqueio = Path.Combine(b.Pasta, "arquivo");
                File.WriteAllText(bloqueio, "x");
                ResultadoAplicacao r = new Otimizador(b.Reg, b.Rede, bloqueio, b.Maquina).Aplicar(Catalogo(b.Reg));
                Confere(r.ErroDiario != null, "a falha do diário precisa ser informada");
                Igual(0, r.Aplicados.Count, "ajustes aplicados sem diário");
                Igual(antes, b.Foto(), "Registro sem diário");
                Igual(0, b.Rede.Chamadas.Count, "chamadas ao netsh sem diário");
            }
        }

        // Nega de verdade (ACL) a escrita numa chave da bancada.
        static void Negar(Bancada b, string chave, bool negar)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(b.Raiz + "\\" + b.Reg.Normalizar(chave),
                RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ChangePermissions | RegistryRights.ReadKey))
            {
                RegistrySecurity s = k.GetAccessControl();
                RegistryAccessRule regra = new RegistryAccessRule(WindowsIdentity.GetCurrent().User, RegistryRights.SetValue, AccessControlType.Deny);
                if (negar) { s.AddAccessRule(regra); b.Negadas.Add(chave); }
                else { s.RemoveAccessRule(regra); b.Negadas.Remove(chave); }
                k.SetAccessControl(s);
            }
        }

        static void PermissaoNegada()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                string antes = b.Foto();
                Negar(b, Prioridade, true);
                ResultadoAplicacao r = b.Novo().Aplicar(Catalogo(b.Reg));
                Igual(1, r.Falhas.Count, "falhas");
                Igual("Win32PrioritySeparation", r.Falhas[0].Valor, "ajuste que falhou");
                Confere(!r.Aplicados.Exists(a => a.Valor == "Win32PrioritySeparation"), "falha não pode constar como aplicada");
                Confere(r.Aplicados.Count > 10, "os outros ajustes deveriam seguir");
                b.Novo().Desfazer();
                Negar(b, Prioridade, false);
                Igual(antes, b.Foto(), "Registro depois de desfazer");
            }
        }

        static void RestauracaoParcial()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                string antes = b.Foto();
                b.Novo().Aplicar(Catalogo(b.Reg));
                Negar(b, Prioridade, true);
                ResultadoRestauracao r = b.Novo().Desfazer();
                Igual(1, r.Falhas.Count, "falhas ao desfazer");
                Igual(1, b.Diarios().Length, "o diário precisa continuar disponível");
                Negar(b, Prioridade, false);
                Igual(0, b.Novo().Desfazer().Falhas.Count, "falhas na segunda tentativa");
                Igual(antes, b.Foto(), "Registro depois da segunda tentativa");
            }
        }

        static void NaoReaplica()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                b.Novo().Aplicar(Catalogo(b.Reg));
                b.Novo().Desfazer();
                // Depois de desfazer, a pessoa escolhe outro valor por conta própria.
                b.Reg.Gravar(Mouse, "MouseSpeed", ValorRegistro.Texto("2"));
                ResultadoRestauracao r = b.Novo().Desfazer();
                Igual(0, r.Diarios, "diários ativos");
                Igual("String 2", b.Reg.Ler(Mouse, "MouseSpeed").ToString(), "escolha da pessoa");
            }
        }

        static void ChaveCompartilhada()
        {
            using (Bancada b = new Bancada())
            {
                string godot = Ajustes.Ifeo + "\\Godot_v4.7.2-stable_win64.exe";
                b.Novo().Aplicar(Catalogo(b.Reg));
                b.Reg.Gravar(godot, "Debugger", ValorRegistro.Texto("de outro programa"));
                Igual(0, b.Novo().Desfazer().Falhas.Count, "falhas");
                Confere(b.Reg.Ler(godot, "Debugger").Existe, "valor de outro programa não pode sumir");
                Confere(!b.Reg.ChaveExiste(godot + "\\PerfOptions"), "a chave criada pelo programa deveria sumir");
            }
        }

        static void PerfilNaoCarregado()
        {
            using (Bancada b = new Bancada())
            {
                List<Ajuste> doUsuario = Catalogo(b.Reg).FindAll(a => a.Chave.StartsWith("HKCU"));
                Registro outroUsuario = new Registro(b.Raiz, "S-1-5-21-9-9-9-1002");
                string antes = b.Foto();
                ResultadoAplicacao r = new Otimizador(outroUsuario, b.Rede, b.Pasta, b.Maquina).Aplicar(doUsuario);
                Igual(doUsuario.Count, r.Falhas.Count, "todos os ajustes do usuário deveriam falhar");
                Igual(antes, b.Foto(), "nada pode ser criado");

                // Otimizou, e na hora de desfazer o perfil não está mais carregado.
                b.Novo().Aplicar(doUsuario);
                Registry.CurrentUser.DeleteSubKeyTree(b.Raiz + "\\HKU\\S-1-5-21-1-2-3-1001");
                Confere(b.Novo().Desfazer().Falhas.Count > 0, "desfazer sem o perfil não pode constar como feito");
                Igual(1, b.Diarios().Length, "o diário precisa continuar pendente");
            }
        }

        static void OutroComputador()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                b.Maquina = "OUTRO-PC";
                b.Novo().Aplicar(Catalogo(b.Reg));
                string depois = b.Foto();
                b.Maquina = "PC-TESTE";
                ResultadoRestauracao r = b.Novo().Desfazer();
                Igual(1, r.Recusados.Count, "diários recusados");
                Confere(r.Recusados[0].Contains("OUTRO-PC"), "o motivo deve citar a origem");
                Igual(depois, b.Foto(), "nada pode mudar com diário de outro computador");
            }
        }

        static void DiarioCorrompido()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                b.Novo().Aplicar(Catalogo(b.Reg));
                string depois = b.Foto();
                string arquivo = b.Diarios()[0];
                string conteudo = File.ReadAllText(arquivo);
                string[] estragos = {
                    conteudo.Substring(0, conteudo.LastIndexOf('\t') - 5),   // cortado no meio da última linha
                    conteudo.Replace("entry\t", "entry\t###"),                // base64 inválido
                    "", "lixo\r\n"
                };
                foreach (string e in estragos)
                {
                    File.WriteAllText(arquivo, e);
                    ResultadoRestauracao r = b.Novo().Desfazer();
                    Igual(1, r.Recusados.Count, "diário estragado recusado");
                    Igual(depois, b.Foto(), "nada pode mudar com diário estragado");
                }
            }
        }

        static string B64(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s)); }

        static void DiarioAdulterado()
        {
            using (Bancada b = new Bancada())
            {
                string run = "HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run";
                File.WriteAllText(Path.Combine(b.Pasta, "journal_2026-01-01T00-00-00-000Z.txt"),
                    "machine\t" + B64("PC-TESTE") + "\r\n" +
                    "entry\t" + B64(run) + "\t" + B64("malware") + "\t1\tREG_SZ\t" + B64("c:\\mal.exe") + "\r\n");
                ResultadoRestauracao r = b.Novo().Desfazer();
                Igual(1, r.Recusados.Count, "diário adulterado recusado");
                Confere(!b.Reg.Ler(run, "malware").Existe, "valor fora do catálogo não pode ser gravado");
            }
        }

        static void DiarioVersaoAnterior()
        {
            using (Bancada b = new Bancada())
            {
                PrepararWindows(b);
                string shader = "HKCU\\Software\\Microsoft\\DirectX\\UserGpuPreferences";
                b.Reg.Gravar(Prioridade, "Win32PrioritySeparation", ValorRegistro.Dword(0x26));
                b.Reg.Gravar(shader, "DirectXShaderCacheSize", ValorRegistro.Dword(10240));
                File.WriteAllText(Path.Combine(b.Pasta, "journal_2026-01-01T00-00-00-000Z.txt"),
                    "machine\t" + B64("pc-teste") + "\r\n" +
                    "entry\t" + B64(Prioridade) + "\t" + B64("Win32PrioritySeparation") + "\t1\tREG_DWORD\t" + B64("0x2") + "\r\n" +
                    "entry\t" + B64(shader) + "\t" + B64("DirectXShaderCacheSize") + "\t0\t\t\r\n", Encoding.UTF8);
                ResultadoRestauracao r = b.Novo().Desfazer();
                Igual(0, r.Recusados.Count, "diário 1.0 aceito");
                Igual(0, r.Falhas.Count, "falhas");
                Igual("DWord 0x2", b.Reg.Ler(Prioridade, "Win32PrioritySeparation").ToString(), "valor antigo");
                Confere(!b.Reg.Ler(shader, "DirectXShaderCacheSize").Existe, "valor criado pela 1.0 deveria sumir");
            }
        }

        // ------------------------------------------------------------ rede

        static void RedeCiclo()
        {
            using (Bancada b = new Bancada())
            {
                b.Rede.Estado["autotuninglevel"] = "restricted";
                b.Novo().Aplicar(new List<Ajuste>());
                Igual("autotuninglevel=normal", string.Join(",", b.Rede.Chamadas), "só o parâmetro diferente");
                b.Novo().Desfazer();
                Igual("restricted", b.Rede.Estado["autotuninglevel"], "valor anterior");
            }
        }

        static void RedeDesconhecida()
        {
            using (Bancada b = new Bancada())
            {
                b.Rede.Estado.Remove("timestamps");
                ResultadoAplicacao r = b.Novo().Aplicar(new List<Ajuste>());
                Igual(0, b.Rede.Chamadas.Count, "sem leitura do valor atual não há como desfazer, então não altera");
                Igual(1, r.RedeIgnorada.Count, "parâmetro ignorado precisa ser informado");
            }
        }

        static void RedeFalha()
        {
            using (Bancada b = new Bancada())
            {
                b.Rede.Estado["rss"] = "disabled";
                b.Rede.Recusar = true;
                ResultadoAplicacao r = b.Novo().Aplicar(new List<Ajuste>());
                Igual(1, r.Falhas.Count, "falhas");
                Igual(0, r.Aplicados.Count, "aplicados");
            }
        }

        // ------------------------------------------------------------ catálogo

        static bool Tem(List<Ajuste> l, string valor) { return l.Exists(a => a.Valor == valor); }

        static void AjustesPorHardware()
        {
            using (Bancada b = new Bancada())
            {
                string[] nenhum = new string[0];
                Confere(Tem(Ajustes.Montar(Pc(16, true), b.Reg, nenhum), "DisablePagingExecutive"), "16 GB recebe DisablePagingExecutive");
                Confere(!Tem(Ajustes.Montar(Pc(8, true), b.Reg, nenhum), "DisablePagingExecutive"), "8 GB não recebe DisablePagingExecutive");
                Confere(Tem(Ajustes.Montar(Pc(16, true), b.Reg, nenhum), "HwSchMode"), "GPU com HAGS recebe HwSchMode");
                Confere(!Tem(Ajustes.Montar(Pc(16, false), b.Reg, nenhum), "HwSchMode"), "GPU sem HAGS não recebe HwSchMode");
                Confere(!Tem(Ajustes.Montar(Pc(16, true), b.Reg, nenhum), "TcpAckFrequency"), "sem interface de rede não há ajuste de rede");
                b.Reg.Gravar(Interface1, "DhcpIPAddress", ValorRegistro.Texto("10.0.0.2"));
                Confere(Tem(Ajustes.Montar(Pc(16, true), b.Reg, nenhum), "TcpAckFrequency"), "cada interface recebe o ajuste");
            }
        }

        static void AjustesGodot()
        {
            using (Bancada b = new Bancada())
            {
                Confere(!Tem(Ajustes.Montar(Pc(16, true), b.Reg, new string[0]), "IoPriority"), "sem Godot, sem ajuste");
                List<Ajuste> l = Ajustes.Montar(Pc(16, true), b.Reg, new string[] { "Godot_v4.3.exe", "Godot_v4.9_console.exe" });
                Igual(2, l.FindAll(a => a.Valor == "IoPriority").Count, "um ajuste por executável encontrado");
            }

            string pasta = Path.Combine(Path.GetTempPath(), "apo_godot_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(pasta, "jogos\\motor"));
                File.WriteAllText(Path.Combine(pasta, "jogos\\motor\\Godot_v4.7.2-stable_win64.exe"), "");
                File.WriteAllText(Path.Combine(pasta, "godot.txt"), "");
                Igual("Godot_v4.7.2-stable_win64.exe", string.Join(",", Hardware.ProcurarGodot(new string[] { pasta, "Z:\\nao\\existe" })), "busca");
            }
            finally { Directory.Delete(pasta, true); }
        }

        // Contra placebo: o nome de cada valor tem de aparecer no componente do Windows que
        // o consome. Foi assim que saíram do catálogo valores que nenhum binário lê.
        static void AjustesTemConsumidor()
        {
            using (Bancada b = new Bancada())
            {
                b.Reg.Gravar(Interface1, "DhcpIPAddress", ValorRegistro.Texto("10.0.0.2"));
                string sistema = Environment.GetFolderPath(Environment.SpecialFolder.System);
                Dictionary<string, string> cache = new Dictionary<string, string>();
                int conferidos = 0;
                foreach (Ajuste a in Catalogo(b.Reg))
                {
                    string arquivo = Path.Combine(sistema, a.LidoPor);
                    if (!File.Exists(arquivo)) continue;   // ex.: Windows Server não traz o Game DVR
                    if (!cache.ContainsKey(arquivo)) cache[arquivo] = Encoding.GetEncoding(28591).GetString(File.ReadAllBytes(arquivo));
                    string procurado = Encoding.GetEncoding(28591).GetString(Encoding.Unicode.GetBytes(a.Valor));
                    Confere(cache[arquivo].IndexOf(procurado, StringComparison.OrdinalIgnoreCase) >= 0, a.Valor + " não aparece em " + a.LidoPor);
                    conferidos++;
                }
                Confere(conferidos > 12, "poucos ajustes conferidos: " + conferidos);
            }
        }

        static void AjustesConhecidos()
        {
            using (Bancada b = new Bancada())
            {
                b.Reg.Gravar(Interface1, "DhcpIPAddress", ValorRegistro.Texto("10.0.0.2"));
                foreach (Ajuste a in Catalogo(b.Reg))
                    Confere(Ajustes.PodeDesfazer(b.Reg.Normalizar(a.Chave), a.Valor), a.Chave + "\\" + a.Valor + " seria recusado ao desfazer");
            }
        }

        // ------------------------------------------------------------ hardware

        static void EscolhaGpu()
        {
            Igual("NVIDIA GeForce RTX 3060", Hardware.EscolherGpu(new Gpu[] {
                new Gpu("AMD Radeon(TM) Graphics", "PCI\\VEN_1002&DEV_1638"), new Gpu("NVIDIA GeForce RTX 3060", "PCI\\VEN_10DE&DEV_2504") }).Nome, "APU + NVIDIA");
            Igual("AMD Radeon RX 6700 XT", Hardware.EscolherGpu(new Gpu[] {
                new Gpu("Intel(R) UHD Graphics 770", "PCI\\VEN_8086&DEV_4680"), new Gpu("AMD Radeon RX 6700 XT", "PCI\\VEN_1002&DEV_73DF") }).Nome, "Intel + Radeon RX");
            Igual("Intel(R) Arc(TM) B580 Graphics", Hardware.EscolherGpu(new Gpu[] {
                new Gpu("Intel(R) UHD Graphics 770", "PCI\\VEN_8086&DEV_4680"), new Gpu("Intel(R) Arc(TM) B580 Graphics", "PCI\\VEN_8086&DEV_E20B") }).Nome, "Intel integrada + Arc");
            // Logo depois de formatar a placa aparece com nome genérico: vale o fabricante do barramento PCI.
            Igual("NVIDIA", Hardware.EscolherGpu(new Gpu[] { new Gpu("Microsoft Basic Display Adapter", "PCI\\VEN_10DE&DEV_2504") }).Fabricante, "sem driver");
            Igual("Desconhecida", Hardware.EscolherGpu(new Gpu[0]).Nome, "sem GPU");
        }

        static void HardwareReal()
        {
            PerfilHardware hw = Hardware.Detectar();
            Confere(hw.Build >= 10240, "build " + hw.Build);
            Confere(hw.Cpu.Length > 3, "CPU '" + hw.Cpu + "'");
            Confere(hw.Threads == Environment.ProcessorCount, "threads " + hw.Threads);
            Confere(hw.RamGB >= 1, "RAM " + hw.RamGB);
            Confere(hw.Gpu.Length > 0, "GPU vazia");
        }

        // ------------------------------------------------------------ runtimes (winget)

        // Este mesmo .exe, copiado como winget.exe. "instalados.txt" é o PC; "modo.txt", o cenário.
        static int WingetFalso(string pasta, string[] args)
        {
            string pc = Path.Combine(pasta, "instalados.txt");
            File.AppendAllText(Path.Combine(pasta, "chamadas.txt"), string.Join(" ", args) + "\n");
            if (args[0] == "--version") return 0;
            string id = args[Array.IndexOf(args, "--id") + 1];
            if (args[0] == "list") return Array.IndexOf(File.ReadAllLines(pc), id) >= 0 ? 0 : unchecked((int)0x8A150014);
            string modo = File.ReadAllText(Path.Combine(pasta, "modo.txt"));
            if (modo == "sem internet") return unchecked((int)0x80072EE7);
            if (modo == "normal") File.AppendAllText(pc, id + "\n");
            return 0;
        }

        // Roda a instalação de runtimes de produção só com o winget falso no PATH (modo nulo = sem winget).
        static bool RodarRuntimes(string modo, string[] instalados, out string tela, out string[] chamadas)
        {
            string pasta = Path.Combine(Path.GetTempPath(), "apo_winget_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
            string path = Environment.GetEnvironmentVariable("PATH");
            TextWriter console = Console.Out;
            StringWriter texto = new StringWriter();
            try
            {
                if (modo != null)
                {
                    File.Copy(Assembly.GetExecutingAssembly().Location, Path.Combine(pasta, "winget.exe"));
                    File.WriteAllText(Path.Combine(pasta, "modo.txt"), modo);
                    File.WriteAllText(Path.Combine(pasta, "instalados.txt"), string.Join("\n", instalados) + "\n");
                }
                Environment.SetEnvironmentVariable("PATH", pasta);
                Console.SetOut(texto);
                bool ok = (bool)typeof(Drivers).GetMethod("InstalarRuntimes", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                string log = Path.Combine(pasta, "chamadas.txt");
                chamadas = File.Exists(log) ? File.ReadAllLines(log) : new string[0];
                tela = texto.ToString();
                return ok;
            }
            finally
            {
                Console.SetOut(console);
                Environment.SetEnvironmentVariable("PATH", path);
                Directory.Delete(pasta, true);
            }
        }

        static string[] Instalacoes(string[] chamadas) { return Array.FindAll(chamadas, delegate(string c) { return c.StartsWith("install "); }); }

        static void RuntimesSemWinget()
        {
            string tela; string[] chamadas;
            Confere(!RodarRuntimes(null, null, out tela, out chamadas), "sem winget não pode ser sucesso");
            Confere(tela.Contains("NÃO foram instalados") && tela.Contains("https://aka.ms/vs/17/release/vc_redist.x64.exe"), "aviso e endereço oficial: " + tela);
        }

        static void RuntimesInstala()
        {
            string tela; string[] chamadas;
            Confere(RodarRuntimes("normal", new string[] { "Microsoft.DirectX", "Microsoft.VCRedist.2015+.x64" }, out tela, out chamadas), tela);
            string[] feitas = Instalacoes(chamadas);
            Igual(3, feitas.Length, "instalações: " + string.Join(" | ", feitas));
            foreach (string c in feitas)
            {
                Confere(!c.Contains("DirectX") && !c.Contains("2015+.x64"), "já estava instalado: " + c);
                Confere(c.Contains(" --exact ") && c.EndsWith(" --source winget"), "pacote exato, da fonte oficial: " + c);
            }
            Confere(tela.Contains("5 de 5"), tela);
        }

        static void RuntimesSemInternet()
        {
            string tela; string[] chamadas;
            Confere(!RodarRuntimes("sem internet", new string[] { "Microsoft.DirectX" }, out tela, out chamadas), "sem internet não pode ser sucesso");
            Confere(tela.Contains("1 de 5") && tela.Contains("0x80072EE7"), tela);
        }

        static void RuntimesConfereDepois()
        {
            string tela; string[] chamadas;
            Confere(!RodarRuntimes("mente", new string[0], out tela, out chamadas), "código 0 sem instalar não pode ser sucesso");
            Confere(tela.Contains("0 de 5") && !tela.Contains("instalado e conferido"), tela);
        }

        // ------------------------------------------------------------ processos

        static void ProcessoSaidaGrande()
        {
            // ~400 KB: muito acima do buffer do pipe, que travava a versão anterior.
            ResultadoProcesso r = Processos.Executar("cmd.exe", "/c for /L %i in (1,1,8000) do @echo linha %i com texto suficiente para encher o buffer", 60000);
            Confere(r.Ok, "deveria terminar com sucesso");
            Confere(r.Saida.Contains("linha 8000 "), "a saída inteira deveria ser lida");
        }

        static void ProcessoTempoLimite()
        {
            DateTime inicio = DateTime.UtcNow;
            ResultadoProcesso r = Processos.Executar("ping.exe", "-n 30 127.0.0.1", 1500);
            Confere(r.TempoEsgotado && !r.Ok, "tempo esgotado não é sucesso");
            Confere((DateTime.UtcNow - inicio).TotalSeconds < 15, "o limite de tempo não foi respeitado");
        }

        static void ProcessoAusente()
        {
            Confere(!Processos.Executar("programa_que_nao_existe_123.exe", "", 5000).Encontrado, "ausente");
            ResultadoProcesso r = Processos.Executar("cmd.exe", "/c exit 5", 5000);
            Confere(r.Encontrado && !r.Ok, "existe, mas falhou");
            Igual(5, r.Codigo, "código de saída");
        }

        // ------------------------------------------------------------ linha de comando

        static void LinhaDeComando()
        {
            Igual(Comando.VerificarDrivers, Opcoes.Interpretar(new string[] { "--check-drivers" }).Comando, "--check-drivers");
            Igual(Comando.Drivers, Opcoes.Interpretar(new string[] { "--drivers" }).Comando, "--drivers");
            Igual(Comando.Otimizar, Opcoes.Interpretar(new string[] { "--APPLY" }).Comando, "maiúsculas");
            Igual(Comando.Menu, Opcoes.Interpretar(new string[0]).Comando, "sem argumentos");
            Confere(!Opcoes.Interpretar(new string[] { "--status" }).PrecisaAdmin, "--status não pede administrador");
            Confere(!Opcoes.Interpretar(new string[] { "--check-drivers" }).PrecisaAdmin, "--check-drivers não pede administrador");
            Confere(Opcoes.Interpretar(new string[] { "--restore" }).PrecisaAdmin, "--restore pede administrador");
            Confere(Opcoes.Interpretar(new string[] { "--aply" }).Erro != null, "erro de digitação não pode virar outra ação");
            Confere(Opcoes.Interpretar(new string[] { "--apply", "--restore" }).Erro != null, "duas ações juntas são recusadas");
            Confere(Opcoes.Interpretar(new string[] { "--apply", "--usuario-sid", "x\" & calc" }).Erro != null, "SID inválido é recusado");
            Opcoes o = Opcoes.Interpretar(new string[] { "--apply", "--sem-ponto-restauracao", "--sem-perguntas" });
            Confere(o.Erro == null && o.SemPontoRestauracao && o.SemPerguntas, "opções extras");
        }
    }
}
