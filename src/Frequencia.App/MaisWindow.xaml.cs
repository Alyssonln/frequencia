using System.Windows;

namespace Frequencia.App;

/// <summary>Diálogo "Mais…" da seleção múltipla: o que aplicar a todas as células. Quem decide o que muda é o núcleo.</summary>
public partial class MaisWindow : Window
{
    public MaisWindow(int celulasSelecionadas)
    {
        InitializeComponent();
        Titulo.Text = $"Aplicar às {celulasSelecionadas} células selecionadas";
    }

    public bool MarcarExtra => CampoExtra.IsChecked == true;

    public string Observacao => CampoObservacao.Text;

    private void Aplicar_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
