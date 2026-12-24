using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace AdaptivePCOptimizer
{
    // Um valor do Registro com tipo e dado exatos — ou a informação de que ele não existe.
    class ValorRegistro
    {
        public readonly bool Existe;
        public readonly RegistryValueKind Tipo;
        public readonly object Dado;

        public static readonly ValorRegistro Ausente = new ValorRegistro();

        ValorRegistro() { Existe = false; }

        public ValorRegistro(RegistryValueKind tipo, object dado)
        {
            Existe = true;
            Tipo = tipo;
            Dado = dado;
        }

        public static ValorRegistro Dword(uint v) { return new ValorRegistro(RegistryValueKind.DWord, unchecked((int)v)); }
        public static ValorRegistro Texto(string v) { return new ValorRegistro(RegistryValueKind.String, v); }

        // Nomes iguais aos do reg.exe — é o formato que os diários sempre usaram.
        static readonly Dictionary<string, RegistryValueKind> Tipos = new Dictionary<string, RegistryValueKind> {
            { "REG_DWORD", RegistryValueKind.DWord }, { "REG_QWORD", RegistryValueKind.QWord },
            { "REG_SZ", RegistryValueKind.String }, { "REG_EXPAND_SZ", RegistryValueKind.ExpandString },
            { "REG_MULTI_SZ", RegistryValueKind.MultiString }, { "REG_BINARY", RegistryValueKind.Binary } };

        // null = tipo exótico, que não sabemos devolver igual; quem chama não deve alterá-lo.
        public string NomeDoTipo
        {
            get
            {
                foreach (KeyValuePair<string, RegistryValueKind> t in Tipos) if (t.Value == Tipo) return t.Key;
                return null;
            }
        }

        public string ParaDiario()
        {
            switch (Tipo)
            {
                case RegistryValueKind.DWord: return "0x" + ((int)Dado).ToString("x");
                case RegistryValueKind.QWord: return "0x" + ((long)Dado).ToString("x");
                case RegistryValueKind.Binary: return BitConverter.ToString((byte[])Dado).Replace("-", "");
                case RegistryValueKind.MultiString: return string.Join("\0", (string[])Dado);
                default: return (string)Dado;
            }
        }

        // Lança FormatException se o texto não corresponder ao tipo.
        public static ValorRegistro DoDiario(string nomeDoTipo, string texto, int versao)
        {
            RegistryValueKind tipo;
            if (!Tipos.TryGetValue(nomeDoTipo, out tipo)) throw new FormatException("tipo " + nomeDoTipo);
            switch (tipo)
            {
                case RegistryValueKind.DWord: return Dword(Convert.ToUInt32(texto, 16));
                case RegistryValueKind.QWord: return new ValorRegistro(tipo, unchecked((long)Convert.ToUInt64(texto, 16)));
                case RegistryValueKind.Binary:
                    byte[] bytes = new byte[texto.Length / 2];
                    for (int i = 0; i < bytes.Length; i++) bytes[i] = Convert.ToByte(texto.Substring(i * 2, 2), 16);
                    return new ValorRegistro(tipo, bytes);
                case RegistryValueKind.MultiString:
                    // Até a versão 2 o texto vinha do reg.exe, que escreve \0 com dois caracteres.
                    string[] partes = texto.Length == 0 ? new string[0]
                        : texto.Split(new string[] { versao < 3 ? "\\0" : "\0" }, StringSplitOptions.None);
                    return new ValorRegistro(tipo, partes);
                default: return new ValorRegistro(tipo, texto);
            }
        }

        public bool Igual(ValorRegistro outro)
        {
            if (Existe != outro.Existe) return false;
            return !Existe || (Tipo == outro.Tipo && NomeDoTipo != null && ParaDiario() == outro.ParaDiario());
        }

        public override string ToString()
        {
            return !Existe ? "ausente" : Tipo + " " + (NomeDoTipo == null ? "?" : ParaDiario());
        }
    }

    // Acesso ao Registro pela API do Windows. A versão anterior chamava reg.exe e interpretava
    // o texto: um processo por valor, e aspas ou barra no fim do dado quebravam a restauração.
    class Registro
    {
        readonly string raiz;        // null = Registro de verdade; senão, subárvore de HKCU (testes)
        readonly string sidUsuario;

        // sidUsuario: de quem são os ajustes HKCU. Num Windows em que o usuário comum digita a
        // senha de OUTRA conta no UAC, o HKCU do programa elevado é o do administrador, não o de
        // quem está usando o PC.
        public Registro(string raiz, string sidUsuario)
        {
            this.raiz = raiz;
            this.sidUsuario = sidUsuario;
        }

        public string Normalizar(string chave)
        {
            return chave.StartsWith("HKCU\\", StringComparison.OrdinalIgnoreCase)
                ? "HKU\\" + sidUsuario + chave.Substring(4) : chave;
        }

        RegistryKey Abrir(string chave, bool gravar, bool criar)
        {
            string[] partes = Normalizar(chave).Split(new char[] { '\\' }, 2);   // colmeia, resto
            string resto = partes.Length > 1 ? partes[1] : "";
            RegistryKey baseKey;
            string prefixo = "";
            if (raiz != null)
            {
                baseKey = Registry.CurrentUser;
                prefixo = raiz + "\\" + partes[0] + "\\";
            }
            else if (partes[0] == "HKLM") baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            else if (partes[0] == "HKU") baseKey = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64);
            else throw new ArgumentException("Colmeia não suportada: " + chave);

            // Perfil de um usuário sem sessão aberta: não há o que ler nem gravar. Sem esta
            // conferência, "ausente" passaria por "já está como era antes".
            if (partes[0] == "HKU")
                using (RegistryKey perfil = baseKey.OpenSubKey(prefixo + resto.Split('\\')[0]))
                    if (perfil == null) throw new UnauthorizedAccessException("perfil de usuário não carregado");

            return criar ? baseKey.CreateSubKey(prefixo + resto) : baseKey.OpenSubKey(prefixo + resto, gravar);
        }

        // Falta de permissão de leitura vira exceção de propósito: tratá-la como "não existe"
        // faria o desfazer apagar um valor que existia.
        public ValorRegistro Ler(string chave, string nome)
        {
            using (RegistryKey k = Abrir(chave, false, false))
            {
                if (k == null) return ValorRegistro.Ausente;
                object dado = k.GetValue(nome, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                return dado == null ? ValorRegistro.Ausente : new ValorRegistro(k.GetValueKind(nome), dado);
            }
        }

        public bool ChaveExiste(string chave)
        {
            using (RegistryKey k = Abrir(chave, false, false)) return k != null;
        }

        public string[] Subchaves(string chave)
        {
            using (RegistryKey k = Abrir(chave, false, false)) return k == null ? new string[0] : k.GetSubKeyNames();
        }

        // Grava e confere lendo de volta: true significa que o valor está lá.
        public virtual bool Gravar(string chave, string nome, ValorRegistro valor)
        {
            return Tentar(delegate
            {
                using (RegistryKey k = Abrir(chave, true, true)) k.SetValue(nome, valor.Dado, valor.Tipo);
                return Ler(chave, nome).Igual(valor);
            });
        }

        public bool ApagarValor(string chave, string nome)
        {
            return Tentar(delegate
            {
                using (RegistryKey k = Abrir(chave, true, false)) if (k != null) k.DeleteValue(nome, false);
                return !Ler(chave, nome).Existe;
            });
        }

        // Só apaga se estiver vazia; chave com conteúdo pertence a mais alguém.
        public bool ApagarChaveSeVazia(string chave)
        {
            return Tentar(delegate
            {
                using (RegistryKey k = Abrir(chave, false, false))
                    if (k == null || k.ValueCount > 0 || k.SubKeyCount > 0) return true;
                int barra = chave.LastIndexOf('\\');
                using (RegistryKey pai = Abrir(chave.Substring(0, barra), true, false)) pai.DeleteSubKey(chave.Substring(barra + 1), false);
                return !ChaveExiste(chave);
            });
        }

        static bool Tentar(Func<bool> acao)
        {
            try { return acao(); }
            catch (UnauthorizedAccessException) { return false; }
            catch (SecurityException) { return false; }
            catch (IOException) { return false; }
        }
    }
}
