using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VanguardPerformanceFix.Configuracao;
using VanguardPerformanceFix.Interface;
using VanguardPerformanceFix.Monitoramento;

/// <summary>Desenha a janela em cada estado, em PNG, sem instalar nada. Os dados são de exemplo.</summary>
public static class Previa
{
    [STAThread]
    public static void Main(string[] args)
    {
        Gravar(args[0], "desativado", new EstadoTela { ProcessoEncontrado = true }, ModoOperacao.Padrao, 24, "O Windows pede autorização só ao ativar ou desativar.");
        Gravar(args[0], "ativo", Ativo(Resultado.Aplicado), ModoOperacao.MegaForte, 24, "Pode fechar esta janela. O ajuste continua ativo.");
        Gravar(args[0], "troca", Ativo(Resultado.Aplicado), ModoOperacao.Forte, 8, "Pode fechar esta janela. O ajuste continua ativo.");
        Gravar(args[0], "negado", Ativo(Resultado.AcessoNegado), ModoOperacao.MegaForte, 64, "Removido. Reinicie o PC para o vgc.exe voltar aos valores originais.");
    }

    private static EstadoTela Ativo(Resultado resultado)
    {
        return new EstadoTela { ProcessoEncontrado = true, Instalado = true, MonitorAtivo = true, Modo = ModoOperacao.MegaForte, Resultado = resultado };
    }

    private static void Gravar(string pasta, string nome, EstadoTela estado, ModoOperacao modo, int nucleos, string aviso)
    {
        var tela = new JanelaPrincipal();
        tela.Selecionar(modo);
        tela.Mostrar(estado);
        tela.DesenharNucleos(nucleos);
        tela.Avisar(aviso, null);
        var raiz = (FrameworkElement)tela.Janela.Content;
        var tamanho = new Size(tela.Janela.Width, tela.Janela.Height);
        raiz.Measure(tamanho);
        raiz.Arrange(new Rect(tamanho));
        raiz.UpdateLayout();
        var imagem = new RenderTargetBitmap((int)tamanho.Width * 2, (int)tamanho.Height * 2, 192, 192, PixelFormats.Pbgra32);
        imagem.Render(raiz);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(imagem));
        using (FileStream arquivo = File.Create(Path.Combine(pasta, nome + ".png"))) png.Save(arquivo);
    }
}
