using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using GaussHacking.Presentation.ViewModels;

namespace GaussHacking.Presentation
{
    /// <summary>
    /// Liga uma página ao seu view: GaussHacking.Presentation.ViewModels.XViewModel
    /// resolve para GaussHacking.Presentation.Views.XView.
    /// </summary>
    [RequiresUnreferencedCode(
        "A resolução por convenção usa reflexão e pode ser removida pelo trimming.",
        Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
    public sealed class ViewLocator : IDataTemplate
    {
        public bool Match(object? data) => data is PageViewModel;

        public Control Build(object? param)
        {
            if (param is null)
                return new TextBlock { Text = "Página indisponível." };

            string viewName = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
            Type? viewType = Type.GetType(viewName);

            return viewType is null
                ? new TextBlock { Text = $"View não encontrada: {viewName}" }
                : (Control)Activator.CreateInstance(viewType)!;
        }
    }
}
