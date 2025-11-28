using LibVLCSharp.WPF;
using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input; // Nécessaire pour MouseButtonEventArgs
using System.Windows.Media;
using System.Windows.Threading;
using UniversalPlayer.Core;
using UniversalPlayer.ViewModels; // Ou lecturevideo3.ViewModels

namespace UniversalPlayer
{
    public partial class MainWindow : Window
    {

        private bool _isFullScreen = false;
        private DispatcherTimer _hideTimer; // Le chronomètre pour cacher la souris

        // On garde en mémoire si la playlist était ouverte avant le plein écran
        private bool _wasPlaylistOpen = true;
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += (s, e) => viewModel.InitVideoView(VideoView);

            // Initialisation du "Radar"
            // Il va scanner la souris 10 fois par seconde (toutes les 100ms)
            _hideTimer = new DispatcherTimer();
            _hideTimer.Interval = TimeSpan.FromMilliseconds(100);
            _hideTimer.Tick += Radar_Tick;
            _hideTimer.Start();
        }
        

        // --- NOUVEAU CODE POUR LA FENÊTRE SANS BORDURE ---

        // Permet de déplacer la fenêtre quand on clique sur la barre du haut
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        // Bouton Fermer (X)
        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // Bouton Réduire (_)
        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        // Bouton Agrandir ([])
        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            // CAS 1 : Si on est en mode "Cinéma" (Plein écran total)
            // On veut juste en sortir proprement.
            if (_isFullScreen)
            {
                ToggleFullScreen(); // Cette méthode s'occupe de tout remettre (Normal + Timer OFF)
                return; // On s'arrête là, pas besoin de faire le reste
            }

            // CAS 2 : Comportement Standard (Mode Fenêtré -> Mode Agrandit)
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
            }
            else
            {
                this.WindowState = WindowState.Maximized;
            }
        }

        private void VideoView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ToggleFullScreen();
        }

        private void BtnFullScreen_Click(object sender, RoutedEventArgs e)
        {
            ToggleFullScreen();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _isFullScreen)
                ToggleFullScreen();
        }

        private void ToggleFullScreen()
        {
            // On inverse l'état (Vrai devient Faux, Faux devient Vrai)
            _isFullScreen = !_isFullScreen;

            if (_isFullScreen)
            {
                // === ON PASSE EN PLEIN ÉCRAN ===

                // 1. Sauvegarder l'état de la playlist (pour la remettre plus tard)
                var vm = (MainViewModel)DataContext;
                _wasPlaylistOpen = vm.IsPlaylistVisible;

                // 2. Maximiser la fenêtre
                this.WindowState = WindowState.Maximized;

                // 3. Cacher l'interface immédiatement
                HideInterface();
            }
            else
            {
                // === ON REVIENT EN MODE NORMAL ===

                // 1. Remettre la fenêtre en taille normale
                this.WindowState = WindowState.Normal;

                // 2. IMPORTANT : Arrêter le timer immédiatement !
                // Sinon il risque de se déclencher et de recacher l'interface
                _hideTimer.Stop();

                // 3. IMPORTANT : Forcer le réaffichage des barres
                ShowInterface();

                // 4. Réafficher le curseur de la souris
                Mouse.OverrideCursor = null;
            }
        }

        private Point _lastMousePosition;

        // --- LOGIQUE D'INTERFACE INTELLIGENTE ---

        // Variable pour compter le temps d'inactivité
        private DateTime _lastMoveTime = DateTime.Now;

        private void Radar_Tick(object sender, EventArgs e)
        {
            // Si on n'est pas en plein écran, on s'assure que tout est visible et on arrête.
            if (!_isFullScreen)
            {
                ShowInterface();
                return;
            }

            // 1. OBTENIR LA POSITION GLOBALE (Sur l'écran physique)
            // C'est l'arme absolue : ça marche même au-dessus de VLC.
            Point screenMousePos = MouseHelper.GetMousePosition();

            // 2. A-t-elle bougé ?
            if (screenMousePos != _lastMousePosition)
            {
                // OUI, elle a bougé !
                _lastMousePosition = screenMousePos;
                _lastMoveTime = DateTime.Now;

                // Réafficher le curseur
                Mouse.OverrideCursor = null;

                // 3. CONVERTIR EN COORDONNÉES RELATIVES À LA FENÊTRE
                // On doit savoir où est la souris par rapport à notre fenêtre (Haut ? Bas ?)
                Point relativePoint = this.PointFromScreen(screenMousePos);

                double windowHeight = this.ActualHeight;
                double windowWidth = this.ActualWidth;

                // --- LOGIQUE DES ZONES ---

                // Zone HAUT (Barre de titre)
                // On enlève la condition "&& relativePoint.Y > 0" car la souris peut être à -2
                if (relativePoint.Y < 50)
                    topbar.Height = new GridLength(35);
                else
                    topbar.Height = new GridLength(0);

                // Zone BAS (Contrôles)
                // On enlève la condition "&& relativePoint.Y < windowHeight"
                if (relativePoint.Y > (windowHeight - 60))
                    bottombar.Height = new GridLength(60);
                else
                    bottombar.Height = new GridLength(0);

                // Zone DROITE (Playlist) - Uniquement si elle était active avant
                if (_wasPlaylistOpen)
                {
                    var vm = (MainViewModel)DataContext;
                    // Si la souris est à droite
                    if (relativePoint.X > (windowWidth - 50))
                        vm.IsPlaylistVisible = true;
                    else
                        vm.IsPlaylistVisible = false;
                }
            }
            else
            {
                // NON, pas de mouvement.
                // Si inactif depuis 3 secondes...
                if ((DateTime.Now - _lastMoveTime).TotalSeconds > 3)
                {
                    HideInterface();

                    // Astuce : On ne cache le curseur que s'il est au-dessus de notre fenêtre
                    // Sinon ça pourrait cacher la souris ailleurs sur Windows !
                    if (IsMouseOverWindow(screenMousePos))
                    {
                        Mouse.OverrideCursor = Cursors.None;
                    }
                }
            }
        }

        // Petite fonction utilitaire pour vérifier si la souris est bien chez nous
        private bool IsMouseOverWindow(Point screenPos)
        {
            // Convertir les coins de la fenêtre en coordonnées écran
            Point topLeft = this.PointToScreen(new Point(0, 0));
            Point bottomRight = this.PointToScreen(new Point(this.ActualWidth, this.ActualHeight));

            return screenPos.X >= topLeft.X && screenPos.X <= bottomRight.X &&
                   screenPos.Y >= topLeft.Y && screenPos.Y <= bottomRight.Y;
        }

        private void HideInterface()
        {
            // On écrase les lignes à 0 pixel
            topbar.Height = new GridLength(0);
            bottombar.Height = new GridLength(0);

            // On cache la playlist via le ViewModel
            var vm = (MainViewModel)DataContext;
            vm.IsPlaylistVisible = false;
        }

        private void ShowInterface()
        {
            // On force la hauteur des lignes à leurs valeurs d'origine
            topbar.Height = new GridLength(35);    // La barre du haut
            bottombar.Height = new GridLength(60); // La barre du bas

            // On restaure la playlist seulement si elle était ouverte avant
            var vm = (MainViewModel)DataContext;
            vm.IsPlaylistVisible = _wasPlaylistOpen;
        }

        // Méthode appelée quand on lâche un fichier sur la fenêtre
        private void Window_Drop(object sender, DragEventArgs e)
        {
            // 1. Vérifier si ce qui est lâché contient bien des fichiers
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                // 2. Récupérer la liste des fichiers (c'est un tableau de strings)
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

                // 3. Envoyer ces fichiers au ViewModel pour qu'il les traite
                var vm = (MainViewModel)DataContext;
                vm.LoadDroppedFiles(files);
            }
        }

        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {

        }
    }
}