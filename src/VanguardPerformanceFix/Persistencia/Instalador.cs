using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using VanguardPerformanceFix.Configuracao;
using VanguardPerformanceFix.Monitoramento;

namespace VanguardPerformanceFix.Persistencia
{
    /// <summary>Instala, troca de modo e remove. Exige administrador.</summary>
    public static class Instalador
    {
        private static readonly TimeSpan Limite = TimeSpan.FromSeconds(15);

        /// <summary>Verificação sem elevação, usada pela interface.</summary>
        public static bool EstaInstalado() { return File.Exists(Caminhos.Configuracao); }

        public static void Instalar(ModoOperacao modo)
        {
            Directory.CreateDirectory(Caminhos.Pasta);
            PararMonitor();

            string atual = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(atual, Caminhos.Executavel, StringComparison.OrdinalIgnoreCase))
                File.Copy(atual, Caminhos.Executavel, true);

            RepositorioConfiguracao.Salvar(Caminhos.Configuracao, modo);
            TarefaAgendada.Criar(Caminhos.NomeTarefa, Caminhos.DefinicaoTarefa, Caminhos.Executavel);
            TarefaAgendada.Iniciar(Caminhos.NomeTarefa);
            if (!Esperar(ServicoMonitoramento.EstaAtivo))
                throw new TimeoutException("A tarefa foi criada, mas o monitor não iniciou.");
        }

        /// <summary>Devolve false se os valores originais não puderam ser restaurados agora.</summary>
        public static bool Desinstalar()
        {
            bool restaurado = true;
            PararMonitor();
            if (TarefaAgendada.Existe(Caminhos.NomeTarefa))
            {
                // Quem restaura é a própria tarefa (SYSTEM). Assim um administrador comum não
                // precisa habilitar SeDebugPrivilege só para desfazer o ajuste.
                if (File.Exists(Caminhos.Executavel))
                {
                    RepositorioConfiguracao.Salvar(Caminhos.Configuracao, ModoOperacao.Restaurar);
                    TarefaAgendada.Iniciar(Caminhos.NomeTarefa);
                    restaurado = Esperar(() => EstadoMonitor.Carregar(Caminhos.Estado).Resultado == Resultado.Restaurado);
                    PararMonitor();
                }
                TarefaAgendada.Remover(Caminhos.NomeTarefa);
            }
            ApagarPasta();
            return restaurado;
        }

        private static void PararMonitor()
        {
            TarefaAgendada.Encerrar(Caminhos.NomeTarefa);
            if (!Esperar(() => !ServicoMonitoramento.EstaAtivo()))
                throw new TimeoutException("O monitor anterior não encerrou.");
        }

        private static bool Esperar(Func<bool> condicao)
        {
            DateTime fim = DateTime.UtcNow + Limite;
            while (!condicao())
            {
                if (DateTime.UtcNow > fim) return false;
                Thread.Sleep(200);
            }
            return true;
        }

        private static void ApagarPasta()
        {
            if (!Directory.Exists(Caminhos.Pasta)) return;
            foreach (string arquivo in new[] { Caminhos.Configuracao, Caminhos.Estado, Caminhos.Estado + ".tmp",
                Caminhos.Configuracao + ".tmp", Caminhos.DefinicaoTarefa, Caminhos.Log, Caminhos.Log + ".1", Caminhos.Executavel })
            {
                // O executável fica preso se a interface foi aberta a partir desta pasta.
                if (!TentarApagar(arquivo)) MoveFileEx(arquivo, null, ApagarAoReiniciar);
            }
            try { Directory.Delete(Caminhos.Pasta); }
            catch (IOException) { MoveFileEx(Caminhos.Pasta, null, ApagarAoReiniciar); }
        }

        private static bool TentarApagar(string arquivo)
        {
            for (int tentativa = 0; tentativa < 10; tentativa++)
            {
                try { File.Delete(arquivo); return true; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                Thread.Sleep(200);
            }
            return false;
        }

        private const int ApagarAoReiniciar = 0x4;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileEx(string origem, string destino, int opcoes);
    }
}
