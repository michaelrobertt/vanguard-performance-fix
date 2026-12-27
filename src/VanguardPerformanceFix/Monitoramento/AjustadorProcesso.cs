using System;
using System.ComponentModel;
using System.Diagnostics;
using VanguardPerformanceFix.Configuracao;

namespace VanguardPerformanceFix.Monitoramento
{
    /// <summary>
    /// Ajusta um processo só com as APIs documentadas do Windows, por meio de Process.ProcessorAffinity
    /// e Process.PriorityClass. Não lê memória, não injeta código e não insiste se o acesso for negado.
    /// </summary>
    public static class AjustadorProcesso
    {
        private const int ErroAcessoNegado = 5;
        public static readonly IntPtr Nucleo0 = new IntPtr(1);

        /// <summary>Aplica o modo e atualiza o estado. Devolve true se precisou mudar algo.</summary>
        public static bool Aplicar(Process processo, ModoOperacao modo, EstadoMonitor estado)
        {
            try
            {
                long inicio = processo.StartTime.ToFileTimeUtc();
                if (!estado.EhDoProcesso(processo.Id, inicio))
                {
                    // Processo novo: guarda os valores originais antes de tocar em qualquer coisa.
                    long afinidade = processo.ProcessorAffinity.ToInt64();
                    ProcessPriorityClass prioridade = processo.PriorityClass;
                    estado.Pid = processo.Id;
                    estado.Inicio = inicio;
                    estado.AfinidadeOriginal = afinidade;
                    estado.PrioridadeOriginal = prioridade;
                }

                IntPtr afinidadeDesejada = modo == ModoOperacao.Restaurar ? new IntPtr(estado.AfinidadeOriginal) : Nucleo0;
                ProcessPriorityClass prioridadeDesejada = PrioridadePara(modo, estado.PrioridadeOriginal);

                bool mudou = false;
                if (processo.ProcessorAffinity != afinidadeDesejada)
                {
                    processo.ProcessorAffinity = afinidadeDesejada;
                    mudou = true;
                }
                if (processo.PriorityClass != prioridadeDesejada)
                {
                    processo.PriorityClass = prioridadeDesejada;
                    mudou = true;
                }

                // Relê do Windows: "não deu erro" não prova que o valor foi aceito.
                processo.Refresh();
                if (processo.ProcessorAffinity != afinidadeDesejada || processo.PriorityClass != prioridadeDesejada)
                    return Falhar(estado, Resultado.Falhou, "O Windows não manteve os valores pedidos.");

                estado.Resultado = modo == ModoOperacao.Restaurar ? Resultado.Restaurado : Resultado.Aplicado;
                estado.Detalhe = string.Format("PID {0}, afinidade 0x{1:X}, prioridade {2} (original: 0x{3:X}, {4})",
                    processo.Id, afinidadeDesejada.ToInt64(), prioridadeDesejada, estado.AfinidadeOriginal, estado.PrioridadeOriginal);
                return mudou;
            }
            catch (InvalidOperationException)
            {
                return Falhar(estado, Resultado.Aguardando, "O processo terminou durante o ajuste.");
            }
            catch (Win32Exception erro)
            {
                if (JaTerminou(processo))
                    return Falhar(estado, Resultado.Aguardando, "O processo terminou durante o ajuste.");
                return Falhar(estado,
                    erro.NativeErrorCode == ErroAcessoNegado ? Resultado.AcessoNegado : Resultado.Falhou,
                    "Erro " + erro.NativeErrorCode + ": " + erro.Message);
            }
        }

        public static ProcessPriorityClass PrioridadePara(ModoOperacao modo, ProcessPriorityClass original)
        {
            switch (modo)
            {
                case ModoOperacao.Forte: return ProcessPriorityClass.Normal;
                case ModoOperacao.MegaForte: return ProcessPriorityClass.BelowNormal;
                default: return original;
            }
        }

        private static bool Falhar(EstadoMonitor estado, Resultado resultado, string detalhe)
        {
            estado.Resultado = resultado;
            estado.Detalhe = detalhe;
            return false;
        }

        private static bool JaTerminou(Process processo)
        {
            try { return processo.HasExited; }
            catch (InvalidOperationException) { return true; }
            catch (Win32Exception) { return false; }
        }
    }
}
