using System;

namespace UniversalPlayer.Models
{
    public class VideoMedia
    {
        // Le chemin d'accès au fichier sur le disque
        public string FilePath { get; set; }

        // Le nom à afficher dans la playlist
        public string FileName { get; set; }

        // La durée (on la remplira plus tard quand le fichier sera chargé)
        public TimeSpan Duration { get; set; }

        public VideoMedia(string path)
        {
            FilePath = path;
            FileName = System.IO.Path.GetFileName(path);
        }
    }
}