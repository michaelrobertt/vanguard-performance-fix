using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Text;

namespace VanguardPerformanceFix.Persistencia
{
    /// <summary>Cria, inicia, encerra e remove a tarefa por meio do schtasks.exe do Windows.</summary>
    public static class TarefaAgendada
    {
        public static string GerarXml(string executavel)
        {
            // Dois gatilhos: inicialização e login. IgnoreNew impede cópias simultâneas.
            return @"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo>
    <Description>Reaplica a afinidade e a prioridade escolhidas para o vgc.exe.</Description>
  </RegistrationInfo>
  <Triggers>
    <BootTrigger><Enabled>true</Enabled></BootTrigger>
    <LogonTrigger><Enabled>true</Enabled></LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id=""Sistema""><UserId>S-1-5-18</UserId><RunLevel>HighestAvailable</RunLevel></Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <RestartOnFailure><Interval>PT1M</Interval><Count>3</Count></RestartOnFailure>
  </Settings>
  <Actions Context=""Sistema"">
    <Exec><Command>" + SecurityElement.Escape(executavel) + @"</Command><Arguments>--monitor</Arguments></Exec>
  </Actions>
</Task>";
        }

        public static void Criar(string nome, string caminhoXml, string executavel)
        {
            File.WriteAllText(caminhoXml, GerarXml(executavel), Encoding.Unicode);
            Exigir("/Create /TN \"" + nome + "\" /XML \"" + caminhoXml + "\" /F");
        }

        public static bool Existe(string nome) { return Rodar("/Query /TN \"" + nome + "\"").Codigo == 0; }
        public static void Iniciar(string nome) { Exigir("/Run /TN \"" + nome + "\""); }
        public static void Encerrar(string nome) { Rodar("/End /TN \"" + nome + "\""); }
        public static void Remover(string nome) { Exigir("/Delete /TN \"" + nome + "\" /F"); }

        private static void Exigir(string argumentos)
        {
            Saida saida = Rodar(argumentos);
            if (saida.Codigo != 0)
                throw new InvalidOperationException("schtasks " + argumentos + " falhou (" + saida.Codigo + "): " + saida.Erro);
        }

        private struct Saida { public int Codigo; public string Erro; }

        private static Saida Rodar(string argumentos)
        {
            // Caminho completo: este código roda elevado e não deve depender do PATH.
            var inicio = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), argumentos)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };
            using (Process processo = Process.Start(inicio))
            {
                string erro = processo.StandardError.ReadToEnd().Trim();
                processo.WaitForExit();
                return new Saida { Codigo = processo.ExitCode, Erro = erro };
            }
        }
    }
}
