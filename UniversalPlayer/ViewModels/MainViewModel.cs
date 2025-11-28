using Microsoft.Win32; 
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel; 
using System.Linq; 
using System.Windows; 
using System.Windows.Input;
using UniversalPlayer.Core;
using UniversalPlayer.Models;
using UniversalPlayer.Services;

namespace UniversalPlayer.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        // Référence vers notre contrat de service (Abstraction)
        private readonly IVideoService _videoService;
        private long _currentPositionMs = 0;

        // --- PROPRIÉTÉS LIÉES À LA VUE (BINDING) ---

        private string _windowTitle = "Universal Player - Aucun fichier";
        public string WindowTitle
        {
            get => _windowTitle;
            set { _windowTitle = value; OnPropertyChanged(); }
        }

        private string _currentTime = "00:00:00";
        public string CurrentTime
        {
            get => _currentTime;
            set { _currentTime = value; OnPropertyChanged(); }
        }

        private string _totalDurationText = "--:--:--";
        public string TotalDurationText
        {
            get => _totalDurationText;
            set { _totalDurationText = value; OnPropertyChanged(); }
        }

        // Pour gérer l'icône ou le texte du bouton (Lecture vs Pause)
        private string _playButtonText = "Lecture";
        public string PlayButtonText
        {
            get => _playButtonText;
            set { _playButtonText = value; OnPropertyChanged(); }
        }

        // --- COMMANDES (ACTIONS) ---
        // Ce sont les actions que les boutons de l'interface vont déclencher
        public ICommand OpenFileCommand { get; }
        public ICommand PlayPauseCommand { get; }
        public ICommand StopCommand { get; }

        // --- CONSTRUCTEUR ---
        // Remarque l'injection de IVideoService ici !
        public MainViewModel(IVideoService videoService)
        {
            _videoService = videoService;

            // On s'abonne aux événements du moteur vidéo
            _videoService.PositionChanged += OnPositionChanged;
            _videoService.MediaEndReached += OnMediaEnd;

            // On initialise les commandes
            OpenFileCommand = new RelayCommand(OpenFile);
            PlayPauseCommand = new RelayCommand(PlayPause);
            StopCommand = new RelayCommand(Stop);

            SeekCommand = new RelayCommand(SeekPosition);

            // Dans le constructeur :
            _videoService.LengthChanged += OnLengthChanged;

            PlayItemCommand = new RelayCommand(PlayItem);
            ToggleMuteCommand = new RelayCommand(ToggleMute);
            ToggleFullScreenCommand = new RelayCommand(ToggleFullScreen);
            TogglePlaylistCommand = new RelayCommand(TogglePlaylist);
            AddSubtitleCommand = new RelayCommand(AddSubtitleFile);

            NextCommand = new RelayCommand(PlayNext);
            PreviousCommand = new RelayCommand(PlayPrevious);

            // Dans public MainViewModel(...)
            SpeedUpCommand = new RelayCommand(SpeedUp);
            SlowDownCommand = new RelayCommand(SlowDown);
            ResetSpeedCommand = new RelayCommand(ResetSpeed);

        }

        // Cette méthode sera appelée par la Vue pour donner l'écran noir à VLC
        public void InitVideoView(object videoView)
        {
            _videoService.Init(videoView);
        }

        // --- LOGIQUE INTERNE ---

        private void OpenFile(object parameter)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Fichiers Vidéo|*.mp4;*.mkv;*.avi;*.mov|Tous les fichiers|*.*"
                // On enlève Multiselect car maintenant on charge tout le dossier automatiquement
            };

            if (openFileDialog.ShowDialog() == true)
            {
                // Au lieu de juste jouer le fichier, on scanne son dossier !
                LoadFolderAndPlay(openFileDialog.FileName);
            }
        }

        private void PlayItem(object parameter)
        {
            if (parameter is VideoMedia media)
            {
                // Utilise la Propriété avec Majuscule pour notifier la Vue !
                CurrentMedia = media;

                WindowTitle = $"Lecture : {media.FileName}";
                _videoService.Play(media.FilePath);
                State = PlaybackState.Playing;
                PlayButtonText = "Pause";
                TotalDurationText = "--:--:--"; // <--- AJOUTE ÇA (Reset visuel)
                CurrentMedia = media;
            }
        }

        private void PlayPause(object parameter)
        {
            State = (State == PlaybackState.Playing) ? PlaybackState.Paused : PlaybackState.Playing;
            // (Le reste du code de PlayPause reste le même)
            _videoService.Pause();
            // On change le texte du bouton (simple bascule pour l'instant)
            PlayButtonText = (PlayButtonText == "Lecture") ? "Pause" : "Lecture";
        }

        private void Stop(object parameter)
        {
            State = PlaybackState.Stopped;
            // (Le reste du code de Stop reste le même)
            _videoService.Stop();
            PlayButtonText = "Lecture";
            CurrentTime = "00:00:00";
            WindowTitle = "Universal Player - Arrêté";
        }

        // --- GESTION DES ÉVÉNEMENTS ---

        private void OnPositionChanged(object sender, long timeMs)
        {
            // 1. Mise à jour du texte temps (ex: 00:01:30)
            TimeSpan t = TimeSpan.FromMilliseconds(timeMs);
            CurrentTime = t.ToString(@"hh\:mm\:ss");

            // 2. Mise à jour du Slider
            // On ne met à jour que si on connait la durée totale pour éviter la division par zéro
            if (_totalDuration > 0)
            {
                double progressPercentage = (double)timeMs / _totalDuration * 100;

                // Petite astuce : on ne notifie la vue que si la différence est significative
                // pour éviter de bloquer l'UI
                Progress = progressPercentage;
            }
        }

        private void OnMediaEnd(object sender, EventArgs e)
        {
            // On demande à l'application principale d'exécuter ce code sur le thread principal
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (_currentMedia == null) return;

                // Trouver l'index de la vidéo actuelle
                int index = Playlist.IndexOf(_currentMedia);

                // S'il y a une vidéo après, on la lance
                if (index >= 0 && index < Playlist.Count - 1)
                {
                    PlayItem(Playlist[index + 1]);
                }
                else
                {
                    State = PlaybackState.Stopped;
                    // Fin de la playlist
                    PlayButtonText = "Lecture";
                    CurrentTime = "00:00:00";
                    WindowTitle = "Universal Player - Fin de playlist";
                    _currentMedia = null;
                }
            });
        }

        // --- GESTION DU VOLUME ---

        private int _lastVolume = 100; // Pour mémoriser le volume avant le mute

        // Propriété pour l'icône (Change selon le volume)
        private string _volumeIcon = "🔊";
        public string VolumeIcon
        {
            get => _volumeIcon;
            set { _volumeIcon = value; OnPropertyChanged(); }
        }

        private int _volume = 100;
        public int Volume
        {
            get => _volume;
            set
            {
                _volume = value;
                OnPropertyChanged();

                // Appliquer le volume à VLC
                _videoService.SetVolume(_volume);

                // LOGIQUE VISUELLE :
                // Si le volume est à 0, on affiche l'icône barrée, sinon l'icône normale
                VolumeIcon = (_volume == 0) ? "🔇" : "🔊";
            }
        }

        // Commande pour le bouton Mute
        public ICommand ToggleMuteCommand { get; }

        // --- DANS LE CONSTRUCTEUR (Ajoute cette ligne) ---
        // ToggleMuteCommand = new RelayCommand(ToggleMute);

        // --- LA MÉTHODE LOGIQUE ---
        private void ToggleMute(object parameter)
        {
            if (Volume > 0)
            {
                // On Mute
                _lastVolume = Volume; // On sauvegarde le niveau actuel
                Volume = 0;           // Le setter va automatiquement changer l'icône en 🔇
            }
            else
            {
                // On Dé-mute
                // Si l'ancien volume était 0, on remet au moins 50% par sécurité
                Volume = (_lastVolume > 0) ? _lastVolume : 50;
            }
        }

        private double _progress;
        public double Progress
        {
            get => _progress;
            set
            {
                // Si la valeur change beaucoup d'un coup (ex: l'utilisateur a cliqué)
                // et que ce n'est pas une mise à jour naturelle de la vidéo (différence > 1%)
                // Alors on considère que c'est un seek manuel.
                if (Math.Abs(_progress - value) > 1)
                {
                    // On convertit le 0-100 en 0.0-1.0 pour VLC
                    _videoService.Seek((float)(value / 100));
                }

                _progress = value;
                OnPropertyChanged();
            }
        }

        // Une propriété pour stocker la durée totale (en ms)
        private long _totalDuration;

        public ICommand SeekCommand { get; }

        
        private void SeekPosition(object parameter)
        {
            // parameter sera la valeur du Slider (0 à 100 envoyé par la Vue)
            if (parameter is double positionInPercent)
            {
                // LibVLC attend un float entre 0.0 et 1.0
                float pos = (float)(positionInPercent / 100.0);
                _videoService.Seek(pos);
            }
        }

        // La liste des fichiers. On l'initialise tout de suite pour éviter les erreurs null.
        public ObservableCollection<VideoMedia> Playlist { get; } = new ObservableCollection<VideoMedia>();

        // On garde une trace de la vidéo en cours de lecture
        private VideoMedia _currentMedia;
        public VideoMedia CurrentMedia
        {
            get => _currentMedia;
            set
            {
                _currentMedia = value;
                OnPropertyChanged();
            }
        }

        public ICommand PlayItemCommand { get; }

        // Par défaut, quand l'application démarre, on est à l'arrêt.
        private PlaybackState _state = PlaybackState.Stopped;
        public PlaybackState State
        {
            get => _state;
            set { _state = value; OnPropertyChanged(); }
        }

        // --- GESTION DU PLEIN ÉCRAN ---

        private bool _isFullScreen = false;
        public bool IsFullScreen
        {
            get => _isFullScreen;
            set
            {
                _isFullScreen = value;
                OnPropertyChanged();
            }
        }

        public ICommand ToggleFullScreenCommand { get; }

        // --- AJOUTE CECI DANS LE CONSTRUCTEUR ---
        // ToggleFullScreenCommand = new RelayCommand(ToggleFullScreen);

        private void ToggleFullScreen(object parameter)
        {
            // On inverse simplement l'état (Vrai -> Faux -> Vrai)
            IsFullScreen = !IsFullScreen;
        }

        // --- GESTION DE LA VISIBILITÉ PLAYLIST ---

        private bool _isPlaylistVisible = true; // Par défaut, elle est visible
        public bool IsPlaylistVisible
        {
            get => _isPlaylistVisible;
            set { _isPlaylistVisible = value; OnPropertyChanged(); }
        }

        public ICommand TogglePlaylistCommand { get; }

        // Ajoute ceci dans le CONSTRUCTEUR :
        // TogglePlaylistCommand = new RelayCommand(TogglePlaylist);

        private void TogglePlaylist(object parameter)
        {
            IsPlaylistVisible = !IsPlaylistVisible; // Inverse (Vrai devient Faux, Faux devient Vrai)
        }

        public void LoadDroppedFiles(string[] files)
        {
            // Si on lâche un seul fichier vidéo, on assume que c'est un épisode
            // et on charge toute la saison qui est dans le dossier.
            if (files.Length == 1)
            {
                string ext = System.IO.Path.GetExtension(files[0]).ToLower();
                var videoExtensions = new[] { ".mp4", ".mkv", ".avi", ".mov", ".wmv" };

                if (videoExtensions.Contains(ext))
                {
                    LoadFolderAndPlay(files[0]);
                    return; // On a fini
                }
            }

            // ... (Le reste de ta logique existante pour les sous-titres ou le multi-fichiers reste ici) ...
            // Si tu veux, je peux te redonner la méthode complète combinée, dis-le moi.
        }

        public ICommand AddSubtitleCommand { get; }

        private void AddSubtitleFile(object parameter)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Sous-titres|*.srt;*.sub;*.ass|Tous les fichiers|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _videoService.AddSubtitle(openFileDialog.FileName);
            }
        }

        private void LoadFolderAndPlay(string initialFilePath)
        {
            // 1. Récupérer le dossier du fichier
            string folderPath = System.IO.Path.GetDirectoryName(initialFilePath);
            if (string.IsNullOrEmpty(folderPath)) return;

            // 2. Définir les extensions vidéo acceptées
            var videoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm"
    };

            // 3. Trouver tous les fichiers vidéo du dossier
            var allFiles = System.IO.Directory.GetFiles(folderPath);
            var videoFiles = new List<string>();

            foreach (var file in allFiles)
            {
                if (videoExtensions.Contains(System.IO.Path.GetExtension(file)))
                {
                    videoFiles.Add(file);
                }
            }

            // 4. TRIER INTELLIGEMMENT (Episode 1, 2, ... 10)
            videoFiles.Sort(new NaturalStringComparer());

            // 5. Mettre à jour la Playlist
            // On vide la liste actuelle pour charger la "Saison" complète
            Playlist.Clear();

            VideoMedia targetMedia = null;

            foreach (var file in videoFiles)
            {
                var media = new VideoMedia(file);
                Playlist.Add(media);

                // Si c'est le fichier qu'on a ouvert, on le mémorise pour le lancer
                if (file == initialFilePath)
                {
                    targetMedia = media;
                }
            }

            // 6. Lancer la lecture du bon fichier
            if (targetMedia != null)
            {
                PlayItem(targetMedia);
            }
        }

        // Méthode appelée quand la sélection change (automatiquement ou manuellement)
        private void ListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var listBox = (System.Windows.Controls.ListBox)sender;

            // Si un élément est sélectionné, on le fait défiler pour qu'il soit visible
            if (listBox.SelectedItem != null)
            {
                listBox.ScrollIntoView(listBox.SelectedItem);
            }
        }

        // --- COMMANDES DE NAVIGATION ---
        public ICommand NextCommand { get; }
        public ICommand PreviousCommand { get; }

        // Ajoute ceci dans le CONSTRUCTEUR :
        // NextCommand = new RelayCommand(PlayNext);
        // PreviousCommand = new RelayCommand(PlayPrevious);

        private void PlayNext(object parameter)
        {
            if (CurrentMedia == null) return;

            int index = Playlist.IndexOf(CurrentMedia);

            // S'il y a une vidéo après, on la joue
            if (index >= 0 && index < Playlist.Count - 1)
            {
                PlayItem(Playlist[index + 1]);
            }
        }

        private void PlayPrevious(object parameter)
        {
            if (CurrentMedia == null) return;

            // Règle Pro : Si on a regardé plus de 3 secondes, on rembobine au début
            if (_currentPositionMs > 3000)
            {
                _videoService.Seek(0); // Retour à 0%
                return;
            }

            // Sinon, on cherche la vidéo d'avant
            int index = Playlist.IndexOf(CurrentMedia);
            if (index > 0)
            {
                PlayItem(Playlist[index - 1]);
            }
        }

        // --- GESTION DE LA VITESSE ---

        private float _playbackRate = 1.0f;
        public string PlaybackRateText => $"{_playbackRate}x"; 

        public ICommand SpeedUpCommand { get; }
        public ICommand SlowDownCommand { get; }
        public ICommand ResetSpeedCommand { get; } 


        private void SpeedUp(object parameter)
        {
            if (_playbackRate < 4.0f) 
            {
                _playbackRate += 0.25f;
                UpdateRate();
            }
        }

        private void SlowDown(object parameter)
        {
            if (_playbackRate > 0.25f) // Min 0.25x
            {
                _playbackRate -= 0.25f;
                UpdateRate();
            }
        }

        private void ResetSpeed(object parameter)
        {
            _playbackRate = 1.0f;
            UpdateRate();
        }

        private void UpdateRate()
        {
            // On notifie la Vue que le TEXTE a changé
            OnPropertyChanged(nameof(PlaybackRateText));

            // On applique au moteur
            _videoService.SetRate(_playbackRate);
        }

        private void OnLengthChanged(object sender, long lengthMs)
        {
            _totalDuration = lengthMs; 

          
            TimeSpan t = TimeSpan.FromMilliseconds(lengthMs);
            TotalDurationText = t.ToString(@"hh\:mm\:ss");
        }
    }

    // Les 3 états possibles de notre lecteur
    public enum PlaybackState { Stopped, Playing, Paused }

}