using System;
using System.Collections.Generic;
using System.IO;
using System.Security;

namespace AdaptivePCOptimizer
{
    class ResultadoAplicacao
    {
        public List<Ajuste> Aplicados = new List<Ajuste>();
        public List<Ajuste> JaEstavam = new List<Ajuste>();
        public List<Ajuste> Falhas = new List<Ajuste>();
        public List<string> RedeIgnorada = new List<string>();   // não deu para ler o valor atual
        public string Diario;       // null = nada precisou mudar
        public string ErroDiario;   // preenchido = parou antes de alterar o que não pôde registrar
    }

    class ResultadoRestauracao
    {
        public int Diarios;
        public int Restaurados;
        public List<string> Falhas = new List<string>();
        public List<string> Recusados = new List<string>();
    }

    // Aplica e desfaz. Não escreve na tela: devolve o que aconteceu de verdade.
    class Otimizador
    {
        readonly Registro reg;
        readonly Rede rede;
        readonly string pasta;
        readonly string maquina;

        public Otimizador(Registro reg, Rede rede, string pasta, string maquina)
        {
            this.reg = reg;
            this.rede = rede;
            this.pasta = pasta;
            this.maquina = maquina;
        }

        public static Ajuste AjusteDeRede(string parametro, string valor)
        {
            Ajuste a = new Ajuste();
            a.Grupo = "Rede";
            a.Descricao = "TCP global: " + parametro + " = " + valor;
            a.Valor = parametro;
            return a;
        }

        public ValorRegistro LerAtual(Ajuste a)
        {
            try { return reg.Ler(a.Chave, a.Valor); }
            catch (SecurityException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public ResultadoAplicacao Aplicar(List<Ajuste> ajustes)
        {
            ResultadoAplicacao r = new ResultadoAplicacao();
            Diario diario = new Diario(pasta, maquina);
            try
            {
                foreach (Ajuste a in ajustes)
                {
                    ValorRegistro atual = LerAtual(a);
                    // Ilegível ou de um tipo que não saberíamos devolver: não mexe.
                    if (atual == null || (atual.Existe && atual.NomeDoTipo == null)) { r.Falhas.Add(a); continue; }
                    if (atual.Igual(a.Alvo)) { r.JaEstavam.Add(a); continue; }

                    // O estado original vai para o disco ANTES da escrita.
                    string chave = reg.Normalizar(a.Chave);
                    foreach (string nova in ChavesQueFaltam(chave)) diario.RegistrarChave(nova);
                    diario.RegistrarValor(chave, a.Valor, atual);
                    diario.Salvar();
                    (reg.Gravar(a.Chave, a.Valor, a.Alvo) ? r.Aplicados : r.Falhas).Add(a);
                }

                Dictionary<string, string> estado = rede.Ler();
                foreach (KeyValuePair<string, string> alvo in Rede.Alvos)
                {
                    string atual;
                    if (!estado.TryGetValue(alvo.Key, out atual)) { r.RedeIgnorada.Add(alvo.Key); continue; }
                    Ajuste a = AjusteDeRede(alvo.Key, alvo.Value);
                    if (atual == alvo.Value) { r.JaEstavam.Add(a); continue; }
                    diario.RegistrarRede(alvo.Key, atual);
                    diario.Salvar();
                    (rede.Definir(alvo.Key, alvo.Value) ? r.Aplicados : r.Falhas).Add(a);
                }
            }
            catch (IOException ex) { r.ErroDiario = ex.Message; }
            catch (UnauthorizedAccessException ex) { r.ErroDiario = ex.Message; }
            r.Diario = r.ErroDiario == null ? diario.Arquivo : null;
            return r;
        }

        // De cima para baixo, para o desfazer (que anda ao contrário) apagar de baixo para cima.
        IEnumerable<string> ChavesQueFaltam(string chave)
        {
            List<string> faltam = new List<string>();
            while (chave.IndexOf('\\') > 0 && !reg.ChaveExiste(chave))
            {
                faltam.Insert(0, chave);
                chave = chave.Substring(0, chave.LastIndexOf('\\'));
            }
            return faltam;
        }

        public ResultadoRestauracao Desfazer()
        {
            ResultadoRestauracao r = new ResultadoRestauracao();
            foreach (string arquivo in Diario.Pendentes(pasta))
            {
                List<EntradaDiario> entradas;
                try { entradas = Diario.Ler(arquivo, maquina); }
                catch (FormatException ex) { r.Recusados.Add(Path.GetFileName(arquivo) + ": " + ex.Message); continue; }

                r.Diarios++;
                int falhasAntes = r.Falhas.Count;
                for (int i = entradas.Count - 1; i >= 0; i--)
                {
                    EntradaDiario e = entradas[i];
                    if (Desfazer(e)) { if (e.Tipo != 'c') r.Restaurados++; }
                    else r.Falhas.Add(e.Tipo == 'v' ? e.Chave + "\\" + e.Nome : e.Chave);
                }
                // Com falha, o diário continua pendente para uma nova tentativa.
                if (r.Falhas.Count == falhasAntes) Diario.MarcarRestaurado(arquivo);
            }
            return r;
        }

        bool Desfazer(EntradaDiario e)
        {
            if (e.Tipo == 'c') return reg.ApagarChaveSeVazia(e.Chave);
            if (e.Tipo == 'r')
            {
                string atual;
                return (rede.Ler().TryGetValue(e.Chave, out atual) && atual == e.ValorRede) || rede.Definir(e.Chave, e.ValorRede);
            }
            Ajuste a = new Ajuste();
            a.Chave = e.Chave;
            a.Valor = e.Nome;
            ValorRegistro agora = LerAtual(a);
            if (agora != null && agora.Igual(e.Original)) return true;
            return e.Original.Existe ? reg.Gravar(e.Chave, e.Nome, e.Original) : reg.ApagarValor(e.Chave, e.Nome);
        }
    }
}
