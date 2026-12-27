using System;
using System.Diagnostics;
using System.Threading;
using VanguardPerformanceFix.Configuracao;

namespace VanguardPerformanceFix.Monitoramento
{
    /// <summary>Laço leve executado pela tarefa agendada.</summary>
    public sealed class ServicoMonitoramento
    {
        public static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(3);
        // Se o Vanguard recusar o acesso, tentar a cada 3 s seria insistência inútil.
        public static readonly TimeSpan IntervaloAposRecusa = TimeSpan.FromMinutes(5);

        private readonly string nomeProcesso;
        private readonly ModoOperacao modo;
        private readonly string caminhoEstado;
        private readonly RegistroLog log;
        private readonly EstadoMonitor estado;
        private string ultimaMensagem;

        public ServicoMonitoramento(string nomeProcesso, ModoOperacao modo, string caminhoEstado, RegistroLog log)
        {
            this.nomeProcesso = nomeProcesso;
            this.modo = modo;
            this.caminhoEstado = caminhoEstado;
            this.log = log;
            estado = EstadoMonitor.Carregar(caminhoEstado);
        }

        public Resultado ResultadoAtual { get { return estado.Resultado; } }

        public void Executar(WaitHandle parar)
        {
            log.Escrever("Monitor iniciado no modo " + ModoOperacaoTexto.Nome(modo) + ".");
            do
            {
                Verificar();
                if (modo == ModoOperacao.Restaurar) return;
            }
            while (!parar.WaitOne(ProximaEspera()));
        }

        public TimeSpan ProximaEspera()
        {
            return estado.Resultado == Resultado.AcessoNegado ? IntervaloAposRecusa : Intervalo;
        }

        /// <summary>Uma passada: procura o processo e corrige o que estiver diferente do modo.</summary>
        public void Verificar()
        {
            Process[] encontrados = Process.GetProcessesByName(nomeProcesso);
            bool mudou = false;
            try
            {
                if (encontrados.Length == 0)
                {
                    estado.Resultado = modo == ModoOperacao.Restaurar ? Resultado.Restaurado : Resultado.Aguardando;
                    estado.Detalhe = "Processo não encontrado.";
                }
                else
                {
                    // O Vanguard mantém uma única instância do vgc.exe.
                    mudou = AjustadorProcesso.Aplicar(encontrados[0], modo, estado);
                }
            }
            finally
            {
                foreach (Process processo in encontrados) processo.Dispose();
            }

            // Só toca no disco quando há novidade.
            string mensagem = estado.Resultado + ": " + estado.Detalhe;
            if (!mudou && mensagem == ultimaMensagem) return;
            ultimaMensagem = mensagem;
            log.Escrever(mensagem);
            try { estado.Salvar(caminhoEstado); }
            catch (System.IO.IOException erro) { log.Escrever("Não foi possível salvar o estado: " + erro.Message); }
        }

        /// <summary>
        /// O mutex pertence ao SYSTEM. Para um usuário comum, "acesso negado" também prova que ele existe.
        /// </summary>
        public static bool EstaAtivo()
        {
            try
            {
                using (Mutex.OpenExisting(Caminhos.NomeMutex)) return true;
            }
            catch (WaitHandleCannotBeOpenedException) { return false; }
            catch (UnauthorizedAccessException) { return true; }
        }
    }
}
