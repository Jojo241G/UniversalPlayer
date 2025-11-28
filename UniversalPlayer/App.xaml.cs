using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

using System.Windows;
using UniversalPlayer.Services;
using UniversalPlayer.ViewModels;

namespace UniversalPlayer
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 1. Création des Services (Le bas de la pyramide)
            IVideoService videoService = new VlcVideoService();

            // 2. Création du ViewModel (En injectant le service)
            MainViewModel mainViewModel = new MainViewModel(videoService);

            // 3. Création de la Vue (En injectant le ViewModel)
            MainWindow window = new MainWindow(mainViewModel);

            // 4. Affichage
            window.Show();
        }
    }
}