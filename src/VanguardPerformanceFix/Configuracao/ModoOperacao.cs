using System;

namespace VanguardPerformanceFix.Configuracao
{
    /// <summary>Modos escolhidos pelo usuário, mais o modo interno usado na desinstalação.</summary>
    public enum ModoOperacao
    {
        /// <summary>Só a afinidade. A prioridade volta ao valor original do processo.</summary>
        Padrao,
        /// <summary>Afinidade no núcleo 0 e prioridade Normal.</summary>
        Forte,
        /// <summary>Afinidade no núcleo 0 e prioridade Abaixo do Normal.</summary>
        MegaForte,
        /// <summary>Interno: devolve os valores originais e encerra o monitor.</summary>
        Restaurar
    }

    public static class ModoOperacaoTexto
    {
        /// <summary>Aceita somente nomes conhecidos; Enum.TryParse aceitaria também números.</summary>
        public static bool TentarLer(string texto, out ModoOperacao modo)
        {
            foreach (ModoOperacao valor in Enum.GetValues(typeof(ModoOperacao)))
            {
                if (string.Equals(valor.ToString(), (texto ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    modo = valor;
                    return true;
                }
            }
            modo = ModoOperacao.Padrao;
            return false;
        }

        public static string Nome(ModoOperacao modo)
        {
            switch (modo)
            {
                case ModoOperacao.Forte: return "Forte";
                case ModoOperacao.MegaForte: return "Mega Forte";
                case ModoOperacao.Restaurar: return "Restaurar";
                default: return "Padrão";
            }
        }
    }
}
