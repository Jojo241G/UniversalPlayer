using System;
using UniversalPlayer.Models;

namespace UniversalPlayer.Services
{
    public interface IVideoService
    {
        // Méthodes d'action (Ce que le lecteur peut faire)
        void Play(string filePath);
        void Pause();
        void Stop();
        void SetVolume(int volume);
        void Seek(float position); // Pour la barre de progression (0.0 à 1.0)

        // Événements (Ce que le lecteur nous dit)
        // L'UI devra s'abonner à ces événements pour se mettre à jour
        event EventHandler<long> PositionChanged; // Quand la vidéo avance (ms)
        event EventHandler<long> LengthChanged;   // Quand la durée totale est détectée
        event EventHandler MediaEndReached;       // Quand la vidéo est finie

        // Initialisation nécessaire pour LibVLC et WPF
        void Init(object videoView);

        void AddSubtitle(string path);

        void SetRate(float rate);
    }
}