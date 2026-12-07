using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>Rótulos e cores compartilhados pelas telas: um lugar só para a paleta dos Tipos de dia.</summary>
internal static class Aparencia
{
    public static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static readonly IReadOnlyList<(TipoDeDia Tipo, string Rotulo, Brush Cor)> Tipos =
    [
        (TipoDeDia.Trabalhado, "Trabalhado", Pincel(0xC8, 0xEB, 0xC8)),
        (TipoDeDia.Folga, "Folga", Pincel(0xC6, 0xDF, 0xF7)),
        (TipoDeDia.Falta, "Falta", Pincel(0xF6, 0xC4, 0xC4)),
        (TipoDeDia.Atestado, "Atestado", Pincel(0xFB, 0xD9, 0xB0)),
        (TipoDeDia.Ferias, "Férias", Pincel(0xDD, 0xCC, 0xF2)),
        (TipoDeDia.Feriado, "Feriado", Pincel(0xBF, 0xC4, 0xCA)),
    ];

    public static string Rotulo(TipoDeDia tipo) => Tipos.First(t => t.Tipo == tipo).Rotulo;

    public static Brush Cor(TipoDeDia tipo) => Tipos.First(t => t.Tipo == tipo).Cor;

    /// <summary>Amarelo das pendências (Dia em aberto) na tela do dia e no mini-calendário.</summary>
    public static readonly Brush Pendencia = Pincel(0xFF, 0xF1, 0xA8);

    /// <summary>Amarelo listrado do Dia em aberto na grade.</summary>
    public static readonly Brush PendenciaListrada = Congelar(new LinearGradientBrush
    {
        MappingMode = BrushMappingMode.Absolute,
        StartPoint = new Point(0, 0),
        EndPoint = new Point(6, 6),
        SpreadMethod = GradientSpreadMethod.Repeat,
        GradientStops =
        [
            new GradientStop(Color.FromRgb(0xFF, 0xF3, 0xCD), 0),
            new GradientStop(Color.FromRgb(0xFF, 0xF3, 0xCD), 0.5),
            new GradientStop(Color.FromRgb(0xFF, 0xD8, 0x6B), 0.5),
            new GradientStop(Color.FromRgb(0xFF, 0xD8, 0x6B), 1),
        ],
    });

    /// <summary>Azul-claro da barra de ações da seleção múltipla na grade.</summary>
    public static readonly Brush FundoDaSelecao = Pincel(0xE7, 0xF0, 0xFD);

    /// <summary>Cinza-claro do domingo sem registro e das datas inativas.</summary>
    public static readonly Brush DiaApagado = Pincel(0xF1, 0xF3, 0xF5);

    private static Brush Pincel(byte r, byte g, byte b) => Congelar(new SolidColorBrush(Color.FromRgb(r, g, b)));

    private static Brush Congelar(Brush pincel)
    {
        pincel.Freeze();
        return pincel;
    }
}
