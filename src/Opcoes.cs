using System;
using System.Text.RegularExpressions;

namespace AdaptivePCOptimizer
{
    enum Comando { Menu, Otimizar, Drivers, Status, Desfazer, VerificarDrivers, Versao, Ajuda }

    class Opcoes
    {
        public Comando Comando = Comando.Menu;
        public bool SemPontoRestauracao;
        public bool SemPerguntas;
        public bool Pausar;
        public string SidUsuario;
        public string Erro;

        // Ler o estado do PC não exige Administrador; alterar, sim. O menu já pede no início
        // para não pedir de novo a cada opção.
        public bool PrecisaAdmin
        {
            get
            {
                return Comando == Comando.Menu || Comando == Comando.Otimizar || Comando == Comando.Drivers || Comando == Comando.Desfazer;
            }
        }

        // Compara argumentos inteiros e recusa o que não conhece: "--check-drivers" já foi
        // confundido com "-d" (instalar) quando a comparação era por pedaço de texto.
        public static Opcoes Interpretar(string[] args)
        {
            Opcoes o = new Opcoes();
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--apply": case "-a": case "optimize": o.Escolher(Comando.Otimizar); break;
                    case "--drivers": case "-d": case "format": o.Escolher(Comando.Drivers); break;
                    case "--status": case "-s": case "status": o.Escolher(Comando.Status); break;
                    case "--restore": case "-r": case "restore": o.Escolher(Comando.Desfazer); break;
                    case "--check-drivers": case "verificar-drivers": o.Escolher(Comando.VerificarDrivers); break;
                    case "--version": case "--versao": o.Escolher(Comando.Versao); break;
                    case "--help": case "--ajuda": case "-h": case "/?": o.Escolher(Comando.Ajuda); break;
                    case "--sem-ponto-restauracao": o.SemPontoRestauracao = true; break;
                    case "--sem-perguntas": o.SemPerguntas = true; break;
                    case "--pausar": o.Pausar = true; break;
                    case "--usuario-sid":
                        if (++i < args.Length && Regex.IsMatch(args[i], "^S-1-[0-9]+(-[0-9]+)+$")) o.SidUsuario = args[i];
                        else o.Erro = "--usuario-sid precisa de um SID válido";
                        break;
                    default: o.Erro = "argumento desconhecido: " + args[i]; break;
                }
            }
            return o;
        }

        void Escolher(Comando c)
        {
            if (Comando != Comando.Menu && Comando != c) Erro = "escolha uma ação por vez";
            Comando = c;
        }
    }
}
