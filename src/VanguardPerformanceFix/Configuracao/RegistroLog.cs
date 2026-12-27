using System;
using System.IO;
using System.Text;

namespace VanguardPerformanceFix.Configuracao
{
    /// <summary>Log em texto com um único arquivo de reserva, para nunca crescer sem limite.</summary>
    public sealed class RegistroLog
    {
        private const long TamanhoMaximo = 512 * 1024;
        private readonly string caminho;

        public RegistroLog(string caminho) { this.caminho = caminho; }

        public void Escrever(string mensagem)
        {
            try
            {
                var arquivo = new FileInfo(caminho);
                if (arquivo.Exists && arquivo.Length > TamanhoMaximo)
                {
                    File.Delete(caminho + ".1");
                    File.Move(caminho, caminho + ".1");
                }
                File.AppendAllText(caminho,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + mensagem + Environment.NewLine, Encoding.UTF8);
            }
            // Uma falha de log não pode derrubar o monitor.
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
