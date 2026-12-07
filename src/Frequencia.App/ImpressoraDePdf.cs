using System.IO;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Frequencia.App;

/// <summary>
/// Imprime em PDF o HTML que o núcleo gera, com um WebView2 numa janela fora da tela.
/// Papel A4, cores de fundo impressas; margens e rodapé vêm do CSS (@page) do próprio HTML.
/// </summary>
public static class ImpressoraDePdf
{
    private const double LarguraA4EmPolegadas = 8.27;
    private const double AlturaA4EmPolegadas = 11.69;
    private static readonly TimeSpan TempoMaximoParaCarregar = TimeSpan.FromSeconds(30);

    /// <summary>Pasta dos dados do WebView2, junto do banco, nunca na pasta de instalação.</summary>
    private static readonly string PastaDoWebView2 = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Frequencia", "WebView2");

    public static async Task ImprimirAsync(string html, bool paisagem, string caminhoDoPdf)
    {
        var janela = new Window
        {
            Width = 900, Height = 700,
            Left = -20000, Top = -20000,
            WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false,
        };
        var navegador = new WebView2();
        janela.Content = navegador;
        janela.Show();
        try
        {
            var ambiente = await CoreWebView2Environment.CreateAsync(userDataFolder: PastaDoWebView2);
            await navegador.EnsureCoreWebView2Async(ambiente);

            var carregou = new TaskCompletionSource<bool>();
            navegador.CoreWebView2.NavigationCompleted += (_, e) => carregou.TrySetResult(e.IsSuccess);
            navegador.CoreWebView2.NavigateToString(html);
            if (await Task.WhenAny(carregou.Task, Task.Delay(TempoMaximoParaCarregar)) != carregou.Task)
                throw new TimeoutException("O relatório demorou demais para ser montado para impressão.");
            if (!await carregou.Task)
                throw new InvalidOperationException("O relatório não pôde ser montado para impressão.");

            // Medidas do A4 em retrato + orientação: o WebView2 vira a folha quando a orientação é paisagem.
            // Margens zeradas aqui porque as margens e o rodapé vêm do @page do próprio HTML.
            var configuracao = ambiente.CreatePrintSettings();
            configuracao.Orientation = paisagem ? CoreWebView2PrintOrientation.Landscape : CoreWebView2PrintOrientation.Portrait;
            configuracao.PageWidth = LarguraA4EmPolegadas;
            configuracao.PageHeight = AlturaA4EmPolegadas;
            configuracao.MarginTop = configuracao.MarginBottom = configuracao.MarginLeft = configuracao.MarginRight = 0;
            configuracao.ShouldPrintBackgrounds = true;
            configuracao.ShouldPrintHeaderAndFooter = false;

            if (!await navegador.CoreWebView2.PrintToPdfAsync(caminhoDoPdf, configuracao))
                throw new IOException($"Não foi possível gravar o PDF em {caminhoDoPdf}.");
        }
        finally
        {
            navegador.Dispose();
            janela.Close();
        }
    }
}
