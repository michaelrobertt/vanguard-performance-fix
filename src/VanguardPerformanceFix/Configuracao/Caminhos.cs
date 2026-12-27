using System;
using System.IO;

namespace VanguardPerformanceFix.Configuracao
{
    /// <summary>
    /// Tudo fica em Program Files de propósito: a tarefa roda como SYSTEM, então o executável e a
    /// configuração não podem estar em uma pasta que um usuário comum consiga alterar.
    /// </summary>
    public static class Caminhos
    {
        public const string NomeAplicativo = "Vanguard Performance Fix";
        public const string NomeProcesso = "vgc";
        public const string NomeTarefa = "VanguardPerformanceFix";
        public const string NomeMutex = @"Global\VanguardPerformanceFix.Monitor";

        public static readonly string Pasta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "VanguardPerformanceFix");

        public static readonly string Executavel = Path.Combine(Pasta, "VanguardPerformanceFix.exe");
        public static readonly string Configuracao = Path.Combine(Pasta, "config.ini");
        public static readonly string Estado = Path.Combine(Pasta, "estado.ini");
        public static readonly string Log = Path.Combine(Pasta, "monitor.log");
        public static readonly string DefinicaoTarefa = Path.Combine(Pasta, "tarefa.xml");
    }
}
