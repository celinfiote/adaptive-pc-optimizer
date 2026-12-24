using System;
using System.Collections.Generic;

namespace AdaptivePCOptimizer
{
    // Parâmetros globais do TCP. Não são valores simples do Registro, então são lidos pelo
    // PowerShell (que devolve nomes fixos em inglês, em qualquer idioma do Windows) e
    // gravados pelo netsh.
    class Rede
    {
        public static readonly KeyValuePair<string, string>[] Alvos = {
            new KeyValuePair<string, string>("autotuninglevel", "normal"),
            new KeyValuePair<string, string>("rss", "enabled"),
            new KeyValuePair<string, string>("timestamps", "disabled"),
            new KeyValuePair<string, string>("ecncapability", "disabled") };

        static readonly Dictionary<string, string[]> Aceitos = new Dictionary<string, string[]> {
            { "autotuninglevel", new string[] { "disabled", "highlyrestricted", "restricted", "normal", "experimental" } },
            { "rss", new string[] { "enabled", "disabled" } },
            { "timestamps", new string[] { "enabled", "disabled" } },
            { "ecncapability", new string[] { "enabled", "disabled" } } };

        public static bool Aceita(string parametro, string valor)
        {
            string[] valores;
            return Aceitos.TryGetValue(parametro, out valores) && Array.IndexOf(valores, valor) >= 0;
        }

        // Só devolve o que conseguiu ler e sabe gravar de volta.
        public virtual Dictionary<string, string> Ler()
        {
            Dictionary<string, string> estado = new Dictionary<string, string>();
            ResultadoProcesso r = Processos.PowerShell(@"
$t = Get-NetTCPSetting -SettingName Internet
""autotuninglevel=$($t.AutoTuningLevelLocal)""
""timestamps=$($t.Timestamps)""
""ecncapability=$($t.EcnCapability)""
""rss=$((Get-NetOffloadGlobalSetting).ReceiveSideScaling)""", 60000);
            foreach (string linha in r.Saida.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = linha.Trim().ToLowerInvariant().Split('=');
                if (p.Length == 2 && Aceita(p[0], p[1])) estado[p[0]] = p[1];
            }
            return estado;
        }

        public virtual bool Definir(string parametro, string valor)
        {
            if (!Processos.Executar("netsh.exe", "int tcp set global " + parametro + "=" + valor, 30000).Ok) return false;
            string atual;
            return Ler().TryGetValue(parametro, out atual) && atual == valor;
        }
    }
}
