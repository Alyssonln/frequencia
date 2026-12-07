using System.Windows;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>Diálogo do lote "Feriado para todos". Só traduz a escolha em chamada ao núcleo.</summary>
public partial class FeriadoParaTodosWindow : Window
{
    private readonly Ata _ata;

    public FeriadoParaTodosWindow(Ata ata, DateOnly sugerida)
    {
        _ata = ata;
        InitializeComponent();
        CampoData.SelectedDate = sugerida.ToDateTime(TimeOnly.MinValue);
    }

    public DateOnly Data { get; private set; }

    public string Mensagem { get; private set; } = "";

    private void Aplicar_Click(object sender, RoutedEventArgs e)
    {
        if (CampoData.SelectedDate is not { } escolhida)
        {
            Erro.Text = "Informe a data do feriado.";
            return;
        }

        try
        {
            Data = DateOnly.FromDateTime(escolhida);
            var marcados = _ata.Lotes.FeriadoParaTodos(Data);
            Mensagem = marcados == 0
                ? $"Nenhum Funcionário ativo em {Data:dd/MM/yyyy}: nada foi marcado."
                : $"Feriado marcado para {marcados} Funcionário(s) em {Data:dd/MM/yyyy}.";
            DialogResult = true;
        }
        catch (DadosInvalidosException ex)
        {
            Erro.Text = ex.Message;
        }
    }
}
