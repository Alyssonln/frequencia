using System.Windows;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// Escolha da Ficha do funcionário a exportar: um Funcionário ativo no mês ou Todos (um único PDF).
/// </summary>
public partial class EscolherFichaWindow : Window
{
    private const string OpcaoTodos = "Todos os ativos no mês";

    private readonly IReadOnlyList<Funcionario> _ativosNoMes;

    public EscolherFichaWindow(IReadOnlyList<Funcionario> ativosNoMes, DateOnly mes)
    {
        _ativosNoMes = ativosNoMes;
        InitializeComponent();
        Explicacao.Text = $"Ficha de {mes.ToString("MMMM 'de' yyyy", Aparencia.PtBr)}, uma página por Funcionário:";
        CampoFuncionario.Items.Add(OpcaoTodos);
        foreach (var funcionario in ativosNoMes)
            CampoFuncionario.Items.Add(funcionario.Nome);
        CampoFuncionario.SelectedIndex = 0;
    }

    /// <summary>O Funcionário escolhido, ou nulo para Todos.</summary>
    public int? FuncionarioId { get; private set; }

    private void Exportar_Click(object sender, RoutedEventArgs e)
    {
        var indice = CampoFuncionario.SelectedIndex;
        FuncionarioId = indice <= 0 ? null : _ativosNoMes[indice - 1].Id;
        DialogResult = true;
    }
}
