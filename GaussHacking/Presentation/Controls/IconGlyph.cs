using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace GaussHacking.Presentation.Controls
{
    /// <summary>
    /// Desenha um ícone do design system. As geometrias vivem em Themes/Icons.axaml e são
    /// traçadas em uma grade de 24x24, redimensionada aqui sem distorcer a espessura do traço.
    /// </summary>
    public sealed class IconGlyph : TemplatedControl
    {
        public static readonly StyledProperty<Geometry?> DataProperty =
            AvaloniaProperty.Register<IconGlyph, Geometry?>(nameof(Data));

        public static readonly StyledProperty<double> SizeProperty =
            AvaloniaProperty.Register<IconGlyph, double>(nameof(Size), 18d);

        public Geometry? Data
        {
            get => GetValue(DataProperty);
            set => SetValue(DataProperty, value);
        }

        public double Size
        {
            get => GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }
    }
}
