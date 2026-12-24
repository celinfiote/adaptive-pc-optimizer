using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AdaptivePCOptimizer
{
    class EntradaDiario
    {
        public char Tipo;             // 'v' valor do Registro, 'c' chave criada, 'r' parâmetro de rede
        public string Chave;          // ou o nome do parâmetro de rede
        public string Nome;
        public ValorRegistro Original;
        public string ValorRede;
    }

    // Estado original de tudo que uma otimização alterou. Um arquivo por otimização:
    //   journal_<data>.txt      ainda não desfeito
    //   restaurado_<data>.txt   já desfeito (fica só como histórico)
    //
    // Bug corrigido: existia um único ponteiro para "o último diário". Quem otimizava duas vezes
    // perdia o acesso ao primeiro, e o segundo guardava como "original" valores já alterados.
    // Agora todos os diários pendentes são desfeitos, do mais novo para o mais antigo.
    class Diario
    {
        const int Versao = 3;
        readonly string pasta;
        readonly string maquina;
        readonly List<string> linhas = new List<string>();
        public string Arquivo { get; private set; }

        public Diario(string pasta, string maquina)
        {
            this.pasta = pasta;
            this.maquina = maquina;
            linhas.Add("version\t" + Versao);
            linhas.Add("machine\t" + B64(maquina));
        }

        static string B64(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s)); }
        static string DeB64(string s) { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); }

        public void RegistrarChave(string chave) { linhas.Add("key\t" + B64(chave)); }
        public void RegistrarRede(string parametro, string valor) { linhas.Add("net\t" + parametro + "\t" + valor); }
        public void RegistrarValor(string chave, string nome, ValorRegistro v)
        {
            linhas.Add("entry\t" + B64(chave) + "\t" + B64(nome) + "\t" +
                (v.Existe ? "1\t" + v.NomeDoTipo + "\t" + B64(v.ParaDiario()) : "0\t\t"));
        }

        // Troca atômica: o arquivo no disco está sempre completo, nunca pela metade. A última
        // linha conta as anteriores, para denunciar um arquivo cortado por outro motivo.
        public void Salvar()
        {
            Directory.CreateDirectory(pasta);
            if (Arquivo == null)
            {
                string data = DateTime.UtcNow.ToString("yyyy-MM-ddTHH-mm-ss-fffZ");
                Arquivo = Path.Combine(pasta, "journal_" + data + ".txt");
                for (int i = 2; File.Exists(Arquivo); i++) Arquivo = Path.Combine(pasta, "journal_" + data + "_" + i + ".txt");
            }
            string temporario = Arquivo + ".tmp";
            byte[] dados = Encoding.UTF8.GetBytes(string.Join("\r\n", linhas.ToArray()) + "\r\nend\t" + linhas.Count + "\r\n");
            using (FileStream f = new FileStream(temporario, FileMode.Create, FileAccess.Write))
            {
                f.Write(dados, 0, dados.Length);
                f.Flush(true);   // até o disco, não só até o cache
            }
            if (File.Exists(Arquivo)) File.Replace(temporario, Arquivo, null);
            else File.Move(temporario, Arquivo);
        }

        // Do mais novo para o mais antigo (a data no nome ordena como texto).
        public static string[] Pendentes(string pasta)
        {
            if (!Directory.Exists(pasta)) return new string[0];
            string[] a = Directory.GetFiles(pasta, "journal_*.txt");
            Array.Sort(a, StringComparer.Ordinal);
            Array.Reverse(a);
            return a;
        }

        public static void MarcarRestaurado(string arquivo)
        {
            string nome = "restaurado_" + Path.GetFileName(arquivo).Substring("journal_".Length);
            File.Move(arquivo, Path.Combine(Path.GetDirectoryName(arquivo), nome));
        }

        // Lê o diário inteiro ou recusa inteiro: FormatException com o motivo. Uma linha
        // ilegível não pode ser pulada em silêncio, porque aquele valor nunca voltaria.
        public static List<EntradaDiario> Ler(string arquivo, string maquinaAtual)
        {
            List<EntradaDiario> entradas = new List<EntradaDiario>();
            string origem = null;
            int versao = 2;
            bool completo = false;
            string[] linhas = File.ReadAllLines(arquivo, Encoding.UTF8);

            for (int i = 0; i < linhas.Length; i++)
            {
                if (linhas[i].Length == 0) continue;
                if (completo) throw new FormatException("conteúdo depois do fim");
                string[] p = linhas[i].Split('\t');
                EntradaDiario e = new EntradaDiario();
                try
                {
                    if (p[0] == "version" && p.Length == 2) { versao = int.Parse(p[1]); continue; }
                    if (p[0] == "machine" && p.Length == 2) { origem = DeB64(p[1]); continue; }
                    if (p[0] == "end" && p.Length == 2 && int.Parse(p[1]) == i) { completo = true; continue; }

                    if (p[0] == "entry" && p.Length == 6 && (p[3] == "0" || p[3] == "1"))
                    {
                        e.Tipo = 'v';
                        e.Chave = DeB64(p[1]);
                        e.Nome = DeB64(p[2]);
                        e.Original = p[3] == "0" ? ValorRegistro.Ausente : ValorRegistro.DoDiario(p[4], DeB64(p[5]), versao);
                        if (!Ajustes.PodeDesfazer(e.Chave, e.Nome)) throw new FormatException("ajuste que não é deste programa: " + e.Chave + "\\" + e.Nome);
                    }
                    else if (p[0] == "key" && p.Length == 2)
                    {
                        e.Tipo = 'c';
                        e.Chave = DeB64(p[1]);
                        if (!Ajustes.PodeApagarChave(e.Chave)) throw new FormatException("chave que não é deste programa: " + e.Chave);
                    }
                    else if (p[0] == "net" && p.Length == 3 && Rede.Aceita(p[1], p[2]))
                    {
                        e.Tipo = 'r';
                        e.Chave = p[1];
                        e.ValorRede = p[2];
                    }
                    else throw new FormatException("linha " + (i + 1) + " ilegível");
                }
                catch (OverflowException) { throw new FormatException("linha " + (i + 1) + " com número inválido"); }
                catch (ArgumentException) { throw new FormatException("linha " + (i + 1) + " ilegível"); }
                entradas.Add(e);
            }

            if (origem == null) throw new FormatException("sem identificação do computador de origem");
            if (versao >= 3 && !completo) throw new FormatException("arquivo incompleto");
            if (!origem.Equals(maquinaAtual, StringComparison.OrdinalIgnoreCase))
                throw new FormatException("criado em outro computador (" + origem + "); este é " + maquinaAtual);
            return entradas;
        }
    }
}
