using UniversalPlayer.ViewModels;
using System;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using UniversalPlayer.ViewModels;

namespace UniversalPlayer.Converters
{
    public class StateToHiddenConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is PlaybackState state)
            {
                // C'est l'inverse de l'autre :
                // Si on est à l'arrêt (Stopped), la VIDÉO doit être CACHÉE (Collapsed).
                // Sinon (Playing/Paused), elle doit être VISIBLE.
                return state == PlaybackState.Stopped ? Visibility.Collapsed : Visibility.Visible;
            }
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}