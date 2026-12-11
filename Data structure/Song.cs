using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace music_player_project.Data_structure
{
    internal class Song
    {
        public DateTime addedtime { get; private set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Duration { get; set; }
        public string FilePath { get; set; }

        public Song (string title, string artist, string duration, string filePath)
        {
            addedtime = DateTime.Now;
            Title = title;
            Artist = artist;
            Duration = duration;
            FilePath = filePath;
        }

        public override string ToString()
        {
            return $"{Title} - {Artist} ({Duration})";
        }
    }
}
