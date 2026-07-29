using System;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace GaussHacking.Presentation.Converters
{
    /// <summary>
    /// Resolve uma chave de recurso vinda do view model — por exemplo o ícone de uma página —
    /// sem que o view model precise conhecer os tipos de desenho do Avalonia.
    /// </summary>
    public sealed class ResourceKeyConverter : IValueConverter
    {
        public static ResourceKeyConverter Instance { get; } = new();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string key || Avalonia.Application.Current is null)
                return null;

            return Avalonia.Application.Current.TryFindResource(key, out object? resource) ? resource : null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
