using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using VanguardPerformanceFix.Configuracao;

namespace VanguardPerformanceFix.Monitoramento
{
    public enum Resultado { Aguardando, Aplicado, AcessoNegado, Falhou, Restaurado }

    /// <summary>
    /// Último resultado e valores originais do processo. Fica em disco para que trocar de modo ou
    /// reiniciar o monitor não faça um valor já alterado passar por "original".
    /// </summary>
    public sealed class EstadoMonitor
    {
        public Resultado Resultado = Resultado.Aguardando;
        public string Detalhe = "";
        public int Pid;
        public long Inicio;
        public long AfinidadeOriginal;
        public ProcessPriorityClass PrioridadeOriginal = ProcessPriorityClass.Normal;

        public bool EhDoProcesso(int pid, long inicio) { return Pid == pid && Inicio == inicio && Inicio != 0; }

        public void Salvar(string caminho)
        {
            ArquivoIni.Gravar(caminho, new Dictionary<string, string>
            {
                { "resultado", Resultado.ToString() },
                { "detalhe", Detalhe },
                { "pid", Pid.ToString(CultureInfo.InvariantCulture) },
                { "inicio", Inicio.ToString(CultureInfo.InvariantCulture) },
                { "afinidadeOriginal", AfinidadeOriginal.ToString(CultureInfo.InvariantCulture) },
                { "prioridadeOriginal", PrioridadeOriginal.ToString() }
            });
        }

        public static EstadoMonitor Carregar(string caminho)
        {
            var valores = ArquivoIni.Ler(caminho);
            var estado = new EstadoMonitor();
            string texto;
            if (valores.TryGetValue("resultado", out texto)) Enum.TryParse(texto, out estado.Resultado);
            if (valores.TryGetValue("detalhe", out texto)) estado.Detalhe = texto;
            if (valores.TryGetValue("pid", out texto)) int.TryParse(texto, out estado.Pid);
            if (valores.TryGetValue("inicio", out texto)) long.TryParse(texto, out estado.Inicio);
            if (valores.TryGetValue("afinidadeOriginal", out texto)) long.TryParse(texto, out estado.AfinidadeOriginal);
            if (valores.TryGetValue("prioridadeOriginal", out texto)) Enum.TryParse(texto, out estado.PrioridadeOriginal);
            return estado;
        }
    }
}
