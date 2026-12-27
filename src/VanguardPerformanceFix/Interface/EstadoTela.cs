using System.Diagnostics;
using VanguardPerformanceFix.Configuracao;
using VanguardPerformanceFix.Monitoramento;
using VanguardPerformanceFix.Persistencia;

namespace VanguardPerformanceFix.Interface
{
    /// <summary>Tudo o que a janela precisa saber para se desenhar.</summary>
    public sealed class EstadoTela
    {
        public bool ProcessoEncontrado;
        public bool Instalado;
        public bool MonitorAtivo;
        public ModoOperacao? Modo;
        public Resultado Resultado;

        /// <summary>Lê o estado real, sem precisar de administrador.</summary>
        public static EstadoTela Ler()
        {
            Process[] processos = Process.GetProcessesByName(Caminhos.NomeProcesso);
            foreach (Process processo in processos) processo.Dispose();
            bool instalado = Instalador.EstaInstalado();
            return new EstadoTela
            {
                ProcessoEncontrado = processos.Length > 0,
                Instalado = instalado,
                MonitorAtivo = instalado && ServicoMonitoramento.EstaAtivo(),
                Modo = RepositorioConfiguracao.Carregar(Caminhos.Configuracao),
                Resultado = EstadoMonitor.Carregar(Caminhos.Estado).Resultado
            };
        }
    }
}
