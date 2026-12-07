using System.Windows;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>Diálogo do lote "Férias por período". Só traduz a escolha em chamada ao núcleo.</summary>
public partial class FeriasPorPeriodoWindow : Window
{
    private readonly Ata _ata;

    public FeriasPorPeriodoWindow(Ata ata, DateOnly sugerida)
    {
        _ata = ata;
        InitializeComponent();
        // Inclui desligados: Férias passadas também podem ser lançadas; o núcleo só marca as datas ativas.
        CampoFuncionario.ItemsSource = _ata.Funcionarios.Listar();
        CampoDe.SelectedDate = sugerida.ToDateTime(TimeOnly.MinValue);
        CampoAte.SelectedDate = sugerida.ToDateTime(TimeOnly.MinValue);
    }

    public string Mensagem { get; private set; } = "";

    private void Aplicar_Click(object sender, RoutedEventArgs e)
    {
        if (CampoFuncionario.SelectedItem is not Funcionario funcionario)
        {
            Erro.Text = "Escolha o Funcionário.";
            return;
        }
        if (CampoDe.SelectedDate is not { } de || CampoAte.SelectedDate is not { } ate)
        {
            Erro.Text = "Informe o início e o fim das Férias.";
            return;
        }

        try
        {
            var marcadas = _ata.Lotes.FeriasPorPeriodo(funcionario.Id, DateOnly.FromDateTime(de), DateOnly.FromDateTime(ate));
            if (marcadas == 0)
            {
                Erro.Text = $"{funcionario.Nome} não estava na empresa em nenhuma data do período.";
                return;
            }
            Mensagem = $"Férias marcadas para {funcionario.Nome} em {marcadas} data(s).";
            DialogResult = true;
        }
        catch (Exception ex) when (ex is DadosInvalidosException or FuncionarioNaoEncontradoException)
        {
            Erro.Text = ex.Message;
        }
    }
}
