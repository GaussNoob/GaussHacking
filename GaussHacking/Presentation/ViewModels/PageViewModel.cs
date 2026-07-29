using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>Uma página do shell, listada na barra lateral.</summary>
    public abstract partial class PageViewModel : ViewModelBase
    {
        [ObservableProperty]
        private bool _isActive;

        protected PageViewModel(string title, string iconKey)
        {
            Title = title;
            IconKey = iconKey;
        }

        public string Title { get; }

        /// <summary>Chave da geometria em Themes/Icons.axaml.</summary>
        public string IconKey { get; }

        /// <summary>Chamado sempre que a página passa a ser exibida.</summary>
        public virtual Task ActivateAsync() => Task.CompletedTask;

        /// <summary>Pulso periódico enviado apenas à página visível, para dados voláteis.</summary>
        public virtual void OnHeartbeat()
        {
        }
    }
}
