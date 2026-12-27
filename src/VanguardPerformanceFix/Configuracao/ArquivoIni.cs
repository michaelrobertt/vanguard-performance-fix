using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace VanguardPerformanceFix.Configuracao
{
    /// <summary>Leitura e escrita de pares chave=valor.</summary>
    public static class ArquivoIni
    {
        public static Dictionary<string, string> Ler(string caminho)
        {
            var valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (string linha in File.ReadAllLines(caminho, Encoding.UTF8))
                {
                    int separador = linha.IndexOf('=');
                    if (separador > 0)
                        valores[linha.Substring(0, separador).Trim()] = linha.Substring(separador + 1).Trim();
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return valores;
        }

        /// <summary>Grava em um temporário e troca, para o leitor nunca ver um arquivo pela metade.</summary>
        public static void Gravar(string caminho, IDictionary<string, string> valores)
        {
            var texto = new StringBuilder();
            foreach (var par in valores)
                texto.Append(par.Key).Append('=')
                     .AppendLine((par.Value ?? "").Replace('\r', ' ').Replace('\n', ' '));

            string temporario = caminho + ".tmp";
            File.WriteAllText(temporario, texto.ToString(), Encoding.UTF8);
            if (File.Exists(caminho)) File.Replace(temporario, caminho, null);
            else File.Move(temporario, caminho);
        }
    }

    public static class RepositorioConfiguracao
    {
        public static void Salvar(string caminho, ModoOperacao modo)
        {
            ArquivoIni.Gravar(caminho, new Dictionary<string, string> { { "modo", modo.ToString() } });
        }

        /// <summary>Devolve null quando não há configuração válida.</summary>
        public static ModoOperacao? Carregar(string caminho)
        {
            string texto;
            ModoOperacao modo;
            if (ArquivoIni.Ler(caminho).TryGetValue("modo", out texto) && ModoOperacaoTexto.TentarLer(texto, out modo))
                return modo;
            return null;
        }
    }
}
