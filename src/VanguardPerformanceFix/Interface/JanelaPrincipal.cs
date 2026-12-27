using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using VanguardPerformanceFix.Configuracao;
using VanguardPerformanceFix.Monitoramento;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace VanguardPerformanceFix.Interface
{
    /// <summary>
    /// Controla a janela descrita em JanelaPrincipal.xaml. O XAML é um recurso lido em tempo de execução,
    /// o que mantém o projeto compilável só com o csc.exe do Windows.
    /// </summary>
    public sealed class JanelaPrincipal
    {
        private enum Sinal { Certo, Desligado, Problema }

        private const string Documentacao = "https://github.com/michaelrobertt/vanguard-performance-fix#readme";
        private static readonly Brush Vermelho = Pincel("#D13639"), Verde = Pincel("#4ADE80"), Alerta = Pincel("#FBBF24"),
            Suave = Pincel("#B5B5B5"), Desligado = Pincel("#737373"), Neutro = Pincel("#262626"), Nucleo = Pincel("#2B2324");

        private readonly TextBlock mensagem, textoPrincipal;
        private readonly Button principal, aplicarModo;
        private readonly RadioButton padrao, forte, megaForte;
        private readonly DispatcherTimer relogio = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        private EstadoTela estado = new EstadoTela();
        private bool ocupado;

        public Window Janela { get; private set; }

        public JanelaPrincipal()
        {
            using (Stream xaml = Assembly.GetExecutingAssembly().GetManifestResourceStream("JanelaPrincipal.xaml"))
                Janela = (Window)XamlReader.Load(xaml);

            mensagem = Achar<TextBlock>("Mensagem");
            textoPrincipal = Achar<TextBlock>("TextoPrincipal");
            principal = Achar<Button>("Principal");
            aplicarModo = Achar<Button>("AplicarModo");
            padrao = Achar<RadioButton>("Padrao");
            forte = Achar<RadioButton>("Forte");
            megaForte = Achar<RadioButton>("MegaForte");

            Version versao = Assembly.GetExecutingAssembly().GetName().Version;
            Espacar("TituloBarra", "VANGUARD PERFORMANCE FIX");
            Espacar("TituloModo", "ESCOLHA O MODO");
            Espacar("TituloStatus", "STATUS");
            Espacar("Versao", "AJUSTE DE CPU  /  V" + versao.ToString(3));
            CarregarIcone();
            DesenharNucleos(Environment.ProcessorCount);

            Achar<Button>("Minimizar").Click += (s, e) => Janela.WindowState = WindowState.Minimized;
            Achar<Button>("Fechar").Click += (s, e) => Janela.Close();
            Achar<Button>("Log").Click += (s, e) => AbrirLog();
            Achar<Button>("Ajuda").Click += (s, e) => Process.Start(Documentacao);
            foreach (RadioButton opcao in new[] { padrao, forte, megaForte }) opcao.Checked += (s, e) => AtualizarBotoes();
            principal.Click += async (s, e) =>
            {
                if (estado.Instalado) await Executar("--desinstalar", "Desativado e removido. Os valores originais foram restaurados.");
                else await Executar("--instalar " + ModoEscolhido, "Pronto. O modo volta sozinho a cada inicialização.");
            };
            aplicarModo.Click += async (s, e) =>
                await Executar("--instalar " + ModoEscolhido, "Modo " + ModoOperacaoTexto.Nome(ModoEscolhido) + " aplicado.");

            relogio.Tick += (s, e) => Mostrar(EstadoTela.Ler());
            Janela.Closed += (s, e) => relogio.Stop();
        }

        public void Abrir()
        {
            EstadoTela inicial = EstadoTela.Ler();
            Selecionar(inicial.Modo ?? ModoOperacao.Padrao);
            Mostrar(inicial);
            Avisar(inicial.Instalado ? "Pode fechar esta janela. O ajuste continua ativo." : "O Windows pede autorização só ao ativar ou desativar.", null);
            relogio.Start();
            new Application().Run(Janela);
        }

        public void Mostrar(EstadoTela novo)
        {
            estado = novo;
            Linha("Processo", novo.ProcessoEncontrado ? "vgc.exe em execução" : "vgc.exe não encontrado",
                novo.ProcessoEncontrado ? Sinal.Certo : Sinal.Desligado);

            if (!novo.Instalado) Linha("Ajuste", "Nenhum ajuste feito", Sinal.Desligado);
            else if (novo.Resultado == Resultado.AcessoNegado) Linha("Ajuste", "Acesso negado", Sinal.Problema);
            else if (novo.Resultado == Resultado.Falhou) Linha("Ajuste", "Falhou, veja o log", Sinal.Problema);
            else if (novo.MonitorAtivo && novo.ProcessoEncontrado && novo.Resultado == Resultado.Aplicado)
                Linha("Ajuste", ModoOperacaoTexto.Nome(novo.Modo ?? ModoOperacao.Padrao) + " aplicado", Sinal.Certo);
            else Linha("Ajuste", "Aguardando o vgc.exe", Sinal.Desligado);

            if (novo.MonitorAtivo) Linha("Persistencia", "Persistência ativa", Sinal.Certo);
            else if (novo.Instalado) Linha("Persistencia", "Monitor parado", Sinal.Problema);
            else Linha("Persistencia", "Persistência desativada", Sinal.Desligado);

            textoPrincipal.Text = novo.Instalado ? "DESATIVAR" : "ATIVAR";
            principal.Background = novo.Instalado ? Neutro : Vermelho;
            principal.BorderThickness = new Thickness(novo.Instalado ? 1 : 0);
            AtualizarBotoes();
        }

        public void Selecionar(ModoOperacao modo)
        {
            (modo == ModoOperacao.MegaForte ? megaForte : modo == ModoOperacao.Forte ? forte : padrao).IsChecked = true;
        }

        public void Avisar(string texto, Brush cor) { mensagem.Text = texto; mensagem.Foreground = cor ?? Suave; }

        private ModoOperacao ModoEscolhido
        {
            get
            {
                return megaForte.IsChecked == true ? ModoOperacao.MegaForte
                    : forte.IsChecked == true ? ModoOperacao.Forte : ModoOperacao.Padrao;
            }
        }

        private void AtualizarBotoes()
        {
            // "Aplicar modo" só aparece quando há uma troca pendente.
            aplicarModo.Visibility = estado.Instalado && estado.Modo != ModoEscolhido ? Visibility.Visible : Visibility.Collapsed;
            principal.IsEnabled = aplicarModo.IsEnabled = !ocupado;
        }

        private void Linha(string nome, string texto, Sinal sinal)
        {
            Brush cor = sinal == Sinal.Certo ? Verde : sinal == Sinal.Problema ? Alerta : Desligado;
            Achar<TextBlock>("Texto" + nome).Text = texto;
            Achar<System.Windows.Shapes.Rectangle>("Faixa" + nome).Fill = cor;
            var simbolo = Achar<TextBlock>("Simbolo" + nome);
            simbolo.Foreground = cor;
            simbolo.Text = sinal == Sinal.Certo ? "\uE73E" : sinal == Sinal.Problema ? "\uE7BA" : "\uE711";
        }

        private async Task Executar(string argumentos, string sucesso)
        {
            ocupado = true;
            AtualizarBotoes();
            Avisar("Aguardando a autorização do Windows...", null);
            int codigo = await Task.Run(() => Programa.ExecutarElevado(argumentos));
            ocupado = false;
            Mostrar(EstadoTela.Ler());
            switch (codigo)
            {
                case Programa.Sucesso: Avisar(sucesso, Verde); break;
                case Programa.Cancelado: Avisar("Autorização cancelada. Nada foi alterado.", Alerta); break;
                case Programa.RestauracaoPendente: Avisar("Removido. Reinicie o PC para o vgc.exe voltar aos valores originais.", Alerta); break;
                default: Avisar("Não foi possível concluir. Abra o log para ver o motivo.", Alerta); break;
            }
        }

        private void AbrirLog()
        {
            if (!File.Exists(Caminhos.Log)) { Avisar("Ainda não há log. Ele é criado ao ativar.", null); return; }
            Process.Start("notepad.exe", "\"" + Caminhos.Log + "\"").Dispose();
        }

        /// <summary>Um bloco por processador lógico, com o 0 aceso.</summary>
        public void DesenharNucleos(int total)
        {
            var grade = Achar<UniformGrid>("Nucleos");
            grade.Children.Clear();
            grade.Columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(total * 1.6)));
            double folga = total <= 32 ? 4 : 2.5;
            for (int i = 0; i < total; i++)
                grade.Children.Add(new Border { Margin = new Thickness(folga), CornerRadius = new CornerRadius(3), Background = i == 0 ? Vermelho : Nucleo });
        }

        /// <summary>O WPF não tem espaçamento entre letras; o leitor de tela recebe o texto normal.</summary>
        private void Espacar(string nome, string texto)
        {
            var bloco = Achar<TextBlock>(nome);
            bloco.Text = string.Join("\u200A\u200A", texto.ToCharArray());
            AutomationProperties.SetName(bloco, texto);
        }

        private void CarregarIcone()
        {
            using (Icon icone = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location))
                Janela.Icon = Imaging.CreateBitmapSourceFromHIcon(icone.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        }

        private T Achar<T>(string nome) where T : class { return (T)Janela.FindName(nome); }

        private static Brush Pincel(string cor)
        {
            var pincel = new SolidColorBrush((Color)ColorConverter.ConvertFromString(cor));
            pincel.Freeze();
            return pincel;
        }
    }
}
