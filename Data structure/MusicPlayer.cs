using System;

namespace music_player_project.Data_structure
{
    internal class MusicPlayer
    {
        public Playlist CurrentPlaylist { get; private set; }
        public PlayNextQueue NextQueue { get; private set; }
        public HistoryStack History { get; private set; }

        public Song CurrentSong { get; private set; }
        public SongNode CurrentPlaylistNode { get; private set; }
        public bool IsPlayingFromQueue { get; private set; }

        public MusicPlayer()
        {
            CurrentPlaylist = new Playlist();
            NextQueue = new PlayNextQueue();
            History = new HistoryStack();
            CurrentSong = null;
            CurrentPlaylistNode = null;
            IsPlayingFromQueue = false;
        }

        // ---------- إدارة الـ Playlist والـ Queue ----------
        public void AddSong(Song song)
        {
            CurrentPlaylist.Add_song(song);
        }

        // بترجع true لو الأغنية المحذوفة هي الأغنية الحالية (الواجهة توقف التشغيل)
        public bool RemoveSong(Song song)
        {
            bool wasCurrent = CurrentSong != null && CurrentSong == song;

            // لو عقدة البلاي ليست الحالية هي اللي هتتحذف، نرجّعها خطوة عشان التالي يكمّل صح
            SongNode previousNode = null;
            bool nodeIsRemoved = CurrentPlaylistNode != null && CurrentPlaylistNode.Data == song;
            if (nodeIsRemoved)
            {
                previousNode = CurrentPlaylistNode.Prev;
            }

            CurrentPlaylist.Remove_song(song); // بترمي استثناء لو الأغنية مش موجودة

            if (nodeIsRemoved)
            {
                CurrentPlaylistNode = previousNode;
            }

            while (NextQueue.RemoveSong(song))
            {
                // شيل كل نسخها من الـ Queue
            }

            if (wasCurrent)
            {
                CurrentSong = null;
                IsPlayingFromQueue = false;
            }
            return wasCurrent;
        }

        public void AddToQueue(Song song)
        {
            NextQueue.AddSong(song);
        }

        public bool RemoveFromQueue(Song song)
        {
            return NextQueue.RemoveSong(song);
        }

        // ---------- التشغيل ----------
        public bool PlaySong(Song song)
        {
            if (song == null)
            {
                return false;
            }

            PushCurrentToHistory();

            SongNode node = CurrentPlaylist.FindNode(song);
            if (node != null)
            {
                CurrentPlaylistNode = node;
            }
            CurrentSong = song;
            IsPlayingFromQueue = false;
            return true;
        }

        // بترجع true لو الأغنية الحالية اتغيّرت
        public bool PlayNextSong()
        {
            if (!NextQueue.IsEmpty())
            {
                PushCurrentToHistory();
                CurrentSong = NextQueue.GetNextSong();
                IsPlayingFromQueue = true;
                return true;
            }

            // لو لسه مفيش عقدة حالية نبدأ من أول الليست
            SongNode candidate = CurrentPlaylistNode == null ? CurrentPlaylist.head : CurrentPlaylistNode.Next;
            if (candidate != null)
            {
                PushCurrentToHistory();
                CurrentPlaylistNode = candidate;
                CurrentSong = candidate.Data;
                IsPlayingFromQueue = false;
                return true;
            }

            return false;
        }

        // بترجع للأغنية السابقة من الـ History (Pop). false لو الـ History فاضي
        public bool PlayPreviousSong()
        {
            if (History.IsEmpty())
            {
                return false;
            }

            Song previous = History.Pop();
            CurrentSong = previous;

            SongNode node = CurrentPlaylist.FindNode(previous);
            if (node != null)
            {
                CurrentPlaylistNode = node;
                IsPlayingFromQueue = false;
            }
            else
            {
                // الأغنية اتحذفت من البلاي ليست، نسيب العقدة الحالية زي ما هي
                IsPlayingFromQueue = true;
            }
            return true;
        }

        // ---------- الترتيب (مع الحفاظ على مكان الأغنية الحالية) ----------
        public void SortPlaylistByTitle()
        {
            SortKeepingPosition(CurrentPlaylist.SortByTitle);
        }

        public void SortPlaylistByArtist()
        {
            SortKeepingPosition(CurrentPlaylist.SortByArtist);
        }

        public void SortPlaylistByAddedTimeDescending()
        {
            SortKeepingPosition(CurrentPlaylist.SortByAddedTimeDescending);
        }

        private void SortKeepingPosition(Action sort)
        {
            // الترتيب بيبدّل Data بين العقد، فنرجع نلاقي عقدة الأغنية بعد الترتيب
            Song keep = CurrentPlaylistNode != null ? CurrentPlaylistNode.Data : null;
            sort();
            if (keep != null)
            {
                CurrentPlaylistNode = CurrentPlaylist.FindNode(keep);
            }
        }

        private void PushCurrentToHistory()
        {
            if (CurrentSong != null)
            {
                History.Push(CurrentSong);
            }
        }
    }
}