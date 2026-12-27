using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using VanguardPerformanceFix.Configuracao;
using VanguardPerformanceFix.Interface;
using VanguardPerformanceFix.Monitoramento;
using VanguardPerformanceFix.Persistencia;

namespace VanguardPerformanceFix
{
    public static class Programa
    {
        public const int Sucesso = 0, Erro = 1, ArgumentoInvalido = 2, RestauracaoPendente = 3, Cancelado = 1223;

        [STAThread]
        public static int Main(string[] args)
        {
            string comando = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            switch (comando)
            {
                case "":
                    AbrirJanela();
                    return Sucesso;
                case "--monitor":
                    return Monitorar();
                case "--instalar":
                    ModoOperacao modo;
                    if (args.Length != 2 || !ModoOperacaoTexto.TentarLer(args[1], out modo) || modo == ModoOperacao.Restaurar)
                        return ArgumentoInvalido;
                    return Administrar("--instalar " + modo, () => { Instalador.Instalar(modo); return Sucesso; });
                case "--desinstalar":
                    return Administrar("--desinstalar", () => Instalador.Desinstalar() ? Sucesso : RestauracaoPendente);
                default:
                    return ArgumentoInvalido;
            }
        }

        // Método separado para o monitor nunca carregar o WPF na memória.
        private static void AbrirJanela() { new JanelaPrincipal().Abrir(); }

        private static int Monitorar()
        {
            bool criado;
            using (new Mutex(false, Caminhos.NomeMutex, out criado))
            {
                if (!criado) return Sucesso;
                var log = new RegistroLog(Caminhos.Log);
                ModoOperacao? modo = RepositorioConfiguracao.Carregar(Caminhos.Configuracao);
                if (modo == null)
                {
                    log.Escrever("Configuração ausente ou inválida; nada foi alterado.");
                    return Erro;
                }
                try
                {
                    using (var parar = new ManualResetEvent(false))
                        new ServicoMonitoramento(Caminhos.NomeProcesso, modo.Value, Caminhos.Estado, log).Executar(parar);
                    return Sucesso;
                }
                catch (Exception erro)
                {
                    log.Escrever("Erro inesperado: " + erro);
                    return Erro;
                }
            }
        }

        /// <summary>Pede UAC só aqui: abrir a janela e consultar o status não exigem administrador.</summary>
        private static int Administrar(string argumentos, Func<int> acao)
        {
            if (!EhAdministrador()) return ExecutarElevado(argumentos);
            try { return acao(); }
            catch (Exception erro)
            {
                new RegistroLog(Caminhos.Log).Escrever("Falha em " + argumentos + ": " + erro);
                return Erro;
            }
        }

        public static int ExecutarElevado(string argumentos)
        {
            try
            {
                var inicio = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, argumentos)
                    { UseShellExecute = true, Verb = "runas" };
                using (Process processo = Process.Start(inicio))
                {
                    processo.WaitForExit();
                    return processo.ExitCode;
                }
            }
            catch (Win32Exception erro) { return erro.NativeErrorCode == Cancelado ? Cancelado : Erro; }
        }

        private static bool EhAdministrador()
        {
            using (WindowsIdentity identidade = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(identidade).IsInRole(WindowsBuiltInRole.Administrator);
        }
    }
}
