using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Xml;
using VanguardPerformanceFix.Configuracao;
using VanguardPerformanceFix.Monitoramento;
using VanguardPerformanceFix.Persistencia;

/// <summary>Testes sem dependências. Usam um processo real, criado aqui, e nunca tocam no vgc.exe.</summary>
public static class Testes
{
    private const string Alvo = "vpf-alvo";
    private static string pasta;
    private static int falhas, total;

    public static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (args.Length == 1 && args[0] == "--alvo") { Thread.Sleep(120000); return 0; }
        pasta = Path.Combine(Path.GetTempPath(), "vpf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pasta);
        File.Copy(Assembly.GetExecutingAssembly().Location, Path.Combine(pasta, Alvo + ".exe"));
        try
        {
            Testar("Configuração: salva e lê todos os modos", ConfiguracaoIdaEVolta);
            Testar("Configuração: rejeita valor inválido ou ausente", ConfiguracaoInvalida);
            Testar("Padrão: muda só a afinidade", () => ComAlvo(p => Conferir(p, ModoOperacao.Padrao, ProcessPriorityClass.AboveNormal)));
            Testar("Forte: prioridade Normal", () => ComAlvo(p => Conferir(p, ModoOperacao.Forte, ProcessPriorityClass.Normal)));
            Testar("Mega Forte: prioridade BelowNormal", () => ComAlvo(p => Conferir(p, ModoOperacao.MegaForte, ProcessPriorityClass.BelowNormal)));
            Testar("Trocar de modo preserva os valores originais", TrocaDeModo);
            Testar("Restaurar devolve afinidade e prioridade", Restauracao);
            Testar("Reaplica se algo desfizer o ajuste", Reaplica);
            Testar("Detecta processo iniciado depois e reiniciado", InicioTardio);
            Testar("Processo encerrado não gera exceção", ProcessoEncerrado);
            Testar("Acesso negado é tratado e espaça as tentativas", AcessoNegado);
            Testar("Sem novidade não escreve no disco", SemEscritaRepetida);
            Testar("XML da tarefa é válido e escapa o caminho", XmlDaTarefa);
            Testar("Log tem tamanho limitado", LogLimitado);
        }
        finally { Directory.Delete(pasta, true); }
        Console.WriteLine("{0} de {1} testes passaram.", total - falhas, total);
        return falhas == 0 ? 0 : 1;
    }

    private static void ConfiguracaoIdaEVolta()
    {
        foreach (ModoOperacao modo in Enum.GetValues(typeof(ModoOperacao)))
        {
            RepositorioConfiguracao.Salvar(Arquivo("c.ini"), modo);
            Igual(modo, RepositorioConfiguracao.Carregar(Arquivo("c.ini")));
        }
    }

    private static void ConfiguracaoInvalida()
    {
        Igual(null, RepositorioConfiguracao.Carregar(Arquivo("nao-existe.ini")));
        foreach (string valor in new[] { "modo=Turbo", "modo=1", "modo=", "lixo" })
        {
            File.WriteAllText(Arquivo("ruim.ini"), valor);
            Igual(null, RepositorioConfiguracao.Carregar(Arquivo("ruim.ini")));
        }
    }

    private static void Conferir(Process alvo, ModoOperacao modo, ProcessPriorityClass esperada)
    {
        ServicoMonitoramento servico = Servico(modo);
        servico.Verificar();
        Igual(Resultado.Aplicado, servico.ResultadoAtual);
        Valores(alvo, 1, esperada);
    }

    private static void TrocaDeModo()
    {
        ComAlvo(alvo =>
        {
            Servico(ModoOperacao.MegaForte).Verificar();
            Servico(ModoOperacao.Padrao).Verificar();
            Valores(alvo, 1, ProcessPriorityClass.AboveNormal);
        });
    }

    private static void Restauracao()
    {
        ComAlvo(alvo =>
        {
            long original = alvo.ProcessorAffinity.ToInt64();
            Servico(ModoOperacao.MegaForte).Verificar();
            Servico(ModoOperacao.Restaurar).Executar(new ManualResetEvent(false));
            Valores(alvo, original, ProcessPriorityClass.AboveNormal);
        });
    }

    private static void Reaplica()
    {
        ComAlvo(alvo =>
        {
            ServicoMonitoramento servico = Servico(ModoOperacao.Forte);
            servico.Verificar();
            alvo.ProcessorAffinity = new IntPtr(3);
            alvo.PriorityClass = ProcessPriorityClass.High;
            servico.Verificar();
            Valores(alvo, 1, ProcessPriorityClass.Normal);
        });
    }

    private static void InicioTardio()
    {
        ServicoMonitoramento servico = Servico(ModoOperacao.Forte);
        servico.Verificar();
        Igual(Resultado.Aguardando, servico.ResultadoAtual);
        for (int i = 0; i < 2; i++)
            ComAlvo(alvo => { servico.Verificar(); Valores(alvo, 1, ProcessPriorityClass.Normal); });
    }

    private static void ProcessoEncerrado()
    {
        using (Process alvo = Iniciar())
        {
            alvo.Kill();
            alvo.WaitForExit();
            var estado = new EstadoMonitor();
            AjustadorProcesso.Aplicar(alvo, ModoOperacao.Forte, estado);
            Igual(Resultado.Aguardando, estado.Resultado);
        }
    }

    private static void AcessoNegado()
    {
        // O processo System (PID 4) recusa alterações até de administradores.
        using (Process sistema = Process.GetProcessById(4))
        {
            var estado = new EstadoMonitor();
            AjustadorProcesso.Aplicar(sistema, ModoOperacao.Padrao, estado);
            Igual(Resultado.AcessoNegado, estado.Resultado);
            estado.Salvar(Arquivo("negado.ini"));
            var servico = new ServicoMonitoramento(Alvo, ModoOperacao.Padrao, Arquivo("negado.ini"), new RegistroLog(Arquivo("t.log")));
            Igual(ServicoMonitoramento.IntervaloAposRecusa, servico.ProximaEspera());
        }
    }

    private static void SemEscritaRepetida()
    {
        ComAlvo(alvo =>
        {
            ServicoMonitoramento servico = Servico(ModoOperacao.Forte);
            servico.Verificar();
            long tamanho = new FileInfo(Arquivo("t.log")).Length;
            for (int i = 0; i < 5; i++) servico.Verificar();
            Igual(tamanho, new FileInfo(Arquivo("t.log")).Length);
        });
    }

    private static void XmlDaTarefa()
    {
        var xml = new XmlDocument();
        xml.LoadXml(TarefaAgendada.GerarXml(@"C:\A & B\app.exe"));
        Igual(@"C:\A & B\app.exe", xml.GetElementsByTagName("Command")[0].InnerText);
        Igual("S-1-5-18", xml.GetElementsByTagName("UserId")[0].InnerText);
        Igual(1, xml.GetElementsByTagName("BootTrigger").Count);
    }

    private static void LogLimitado()
    {
        string caminho = Arquivo("grande.log");
        File.WriteAllText(caminho, new string('x', 600 * 1024));
        new RegistroLog(caminho).Escrever("nova");
        Igual(true, new FileInfo(caminho).Length < 1024);
        Igual(true, File.Exists(caminho + ".1"));
    }

    private static string Arquivo(string nome) { return Path.Combine(pasta, nome); }

    private static ServicoMonitoramento Servico(ModoOperacao modo)
    {
        return new ServicoMonitoramento(Alvo, modo, Arquivo("estado.ini"), new RegistroLog(Arquivo("t.log")));
    }

    private static Process Iniciar()
    {
        Process alvo = Process.Start(new ProcessStartInfo(Arquivo(Alvo + ".exe"), "--alvo") { UseShellExecute = false, CreateNoWindow = true });
        // Mesma classe de prioridade (base 10) observada no vgc.exe real.
        alvo.PriorityClass = ProcessPriorityClass.AboveNormal;
        return alvo;
    }

    private static void ComAlvo(Action<Process> acao)
    {
        using (Process alvo = Iniciar())
        {
            try { acao(alvo); }
            finally { if (!alvo.HasExited) alvo.Kill(); alvo.WaitForExit(); }
        }
    }

    private static void Valores(Process alvo, long afinidade, ProcessPriorityClass prioridade)
    {
        alvo.Refresh();
        Igual(afinidade, alvo.ProcessorAffinity.ToInt64());
        Igual(prioridade, alvo.PriorityClass);
    }

    private static void Igual(object esperado, object obtido)
    {
        if (!Equals(esperado, obtido)) throw new Exception("esperado " + esperado + ", obtido " + obtido);
    }

    private static void Testar(string nome, Action teste)
    {
        total++;
        try { teste(); Console.WriteLine("ok     " + nome); }
        catch (Exception erro) { falhas++; Console.WriteLine("FALHOU " + nome + ": " + erro.Message); }
    }
}
