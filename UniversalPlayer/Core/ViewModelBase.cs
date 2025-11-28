using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace UniversalPlayer.Core
{
    // Cette classe est abstraite : on ne peut pas l'instancier seule, on doit en hériter.
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        // Cette méthode notifie la Vue qu'une propriété a changé
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
