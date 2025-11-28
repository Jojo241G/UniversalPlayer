using UniversalPlayer.ViewModels; // Assure-toi que ce namespace est correct
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace UniversalPlayer.Converters
{
    // Cette classe implémente l'interface standard de WPF pour les convertisseurs
    public class StateToVisibilityConverter : IValueConverter
    {
        // Cette méthode est appelée quand le ViewModel change -> La Vue doit se mettre à jour
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // On vérifie si la valeur reçue est bien un état de notre enum
            if (value is PlaybackState state)
            {
                // Si l'état est "Stopped", on renvoie VISIBLE.
                // Sinon (Playing ou Paused), on renvoie COLLAPSED (caché et ne prend pas de place).
                return state == PlaybackState.Stopped ? Visibility.Visible : Visibility.Collapsed;
            }
            // Par sécurité, si on reçoit n'importe quoi d'autre, on cache.
            return Visibility.Collapsed;
        }

        // Cette méthode ne sert que si la Vue peut modifier le ViewModel (ex: un checkbox).
        // Ici, c'est à sens unique, donc on ne l'implémente pas.
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}