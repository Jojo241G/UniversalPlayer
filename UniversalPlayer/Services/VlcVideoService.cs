using LibVLCSharp.Shared;
using System;
using System.Windows.Media;
using UniversalPlayer.Models;

namespace UniversalPlayer.Services
{
    public class VlcVideoService : IVideoService
    {
        // Objets natifs de LibVLC
        private LibVLC _libVLC;
        private LibVLCSharp.Shared.MediaPlayer _mediaPlayer;

        // Implémentation des événements de l'interface
        public event EventHandler<long> PositionChanged;
        public event EventHandler<long> LengthChanged;
        public event EventHandler MediaEndReached;

        public VlcVideoService()
        {
            // 1. Initialiser le coeur de VLC (charge les DLLs C++)
            LibVLCSharp.Shared.Core.Initialize();

            // 2. Créer l'instance LibVLC et le lecteur
            _libVLC = new LibVLC();
            _mediaPlayer = new LibVLCSharp.Shared.MediaPlayer(_libVLC);

            // 3. S'abonner aux événements natifs de VLC pour les transmettre à notre appli
            _mediaPlayer.TimeChanged += (s, e) => PositionChanged?.Invoke(this, e.Time);
            _mediaPlayer.LengthChanged += (s, e) => LengthChanged?.Invoke(this, e.Length);
            _mediaPlayer.EndReached += (s, e) => MediaEndReached?.Invoke(this, EventArgs.Empty);
        }

        // Cette méthode lie notre code au composant visuel (la fenêtre)
        public void Init(object videoView)
        {
            // On cast l'objet générique en VideoView de LibVLC
            if (videoView is LibVLCSharp.WPF.VideoView view)
            {
                view.MediaPlayer = _mediaPlayer;
            }
        }

        public void Play(string filePath)
        {
            // Créer un média à partir du fichier
            var media = new Media(_libVLC, filePath, FromType.FromPath);
            _mediaPlayer.Play(media);
            media.Dispose();
        }

        public void Pause()
        {
            if (_mediaPlayer.IsPlaying)
                _mediaPlayer.Pause();
            else
                _mediaPlayer.Play();
        }

        public void Stop()
        {
            _mediaPlayer.Stop();
        }

        public void SetVolume(int volume)
        {
            _mediaPlayer.Volume = volume;
        }

        // Position est un float entre 0.0 et 1.0
        public void Seek(float position)
        {
            _mediaPlayer.Position = position;
        }

        public void AddSubtitle(string path)
        {
            if (_mediaPlayer.IsPlaying)
            {
                // On convertit le chemin fichier en URI (format préféré de VLC)
                var uri = new Uri(path).AbsoluteUri;

                // AddSlave permet d'ajouter un sous-titre (Subtitle) ou une piste audio externe
                // true = sélectionner immédiatement ce sous-titre
                _mediaPlayer.AddSlave(MediaSlaveType.Subtitle, uri, true);
            }
        }

        public void SetRate(float rate)
        {
            // LibVLC gère la vitesse via la méthode SetRate
            _mediaPlayer.SetRate(rate);
        }
    }
}