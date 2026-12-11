using System;
using System.Collections.Generic;

namespace music_player_project.Data_structure
{
    internal class Playlist
    {
        public SongNode head { get; private set; }
        public SongNode tail { get; private set; }
        public int count { get; private set; }

        public void Add_song(Song song)
        {
            if (song == null)
            {
                throw new ArgumentNullException("song");
            }

            SongNode newNode = new SongNode(song);
            if (count == 0)
            {
                head = newNode;
                tail = newNode;
            }
            else
            {
                newNode.Prev = tail;
                tail.Next = newNode;
                tail = newNode;
            }
            count++;
        }

        public void Remove_song(Song song)
        {
            if (count == 0)
            {
                throw new InvalidOperationException("Playlist is empty.");
            }

            SongNode node = FindNode(song);
            if (node == null)
            {
                throw new InvalidOperationException("Song not found in the playlist.");
            }

            Unlink(node);
            count--;
        }

        // ---------- أدوات قراءة ----------
        public SongNode FindNode(Song song)
        {
            for (SongNode node = head; node != null; node = node.Next)
            {
                if (node.Data == song) return node;
            }
            return null;
        }

        public int IndexOf(Song song)
        {
            int index = 0;
            for (SongNode node = head; node != null; node = node.Next, index++)
            {
                if (node.Data == song) return index;
            }
            return -1;
        }

        public bool Contains(Song song)
        {
            return FindNode(song) != null;
        }

        public List<Song> GetAll()
        {
            List<Song> result = new List<Song>();
            for (SongNode node = head; node != null; node = node.Next)
            {
                result.Add(node.Data);
            }
            return result;
        }

        // ---------- نقل أغنية (للـ Drag and Drop) ----------
        // بعد النقل الأغنية بتبقى على index = toIndex. بيتم إعادة ربط العقد من غير تبديل Data.
        public void MoveSong(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= count || toIndex < 0 || toIndex >= count)
            {
                throw new ArgumentOutOfRangeException("Index is outside the playlist.");
            }
            if (fromIndex == toIndex)
            {
                return;
            }

            SongNode node = GetNodeAt(fromIndex);
            Unlink(node); // الليست دلوقتي فيها count - 1 عقدة

            if (toIndex == 0)
            {
                node.Next = head;
                head.Prev = node;
                head = node;
            }
            else if (toIndex == count - 1)
            {
                node.Prev = tail;
                tail.Next = node;
                tail = node;
            }
            else
            {
                SongNode target = GetNodeAt(toIndex);
                SongNode before = target.Prev;
                before.Next = node;
                node.Prev = before;
                node.Next = target;
                target.Prev = node;
            }
        }

        // ---------- البحث ----------
        public List<Song> Search(string clue, string searchBy)
        {
            List<Song> results = new List<Song>();

            if (head == null || string.IsNullOrWhiteSpace(clue) || string.IsNullOrWhiteSpace(searchBy))
            {
                return results;
            }

            clue = clue.Trim();
            bool byTitle = searchBy.Equals("Title", StringComparison.OrdinalIgnoreCase);
            bool byArtist = searchBy.Equals("Artist", StringComparison.OrdinalIgnoreCase);
            bool byAll = searchBy.Equals("All", StringComparison.OrdinalIgnoreCase);

            for (SongNode node = head; node != null; node = node.Next)
            {
                Song song = node.Data;
                bool match = false;

                if (byTitle || byAll)
                {
                    match = ContainsText(song.Title, clue);
                }
                if (!match && (byArtist || byAll))
                {
                    match = ContainsText(song.Artist, clue);
                }
                if (match)
                {
                    results.Add(song);
                }
            }

            return results;
        }

        // ---------- الترتيب ----------
        public void SortByTitle()
        {
            SelectionSort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
        }

        public void SortByArtist()
        {
            SelectionSort((a, b) => string.Compare(a.Artist, b.Artist, StringComparison.OrdinalIgnoreCase));
        }

        public void SortByAddedTimeDescending()
        {
            SelectionSort((a, b) => b.addedtime.CompareTo(a.addedtime));
        }

        // Selection sort على الـ linked list بتبديل الـ Data. comesFirst(a, b) < 0 يعني a قبل b
        private void SelectionSort(Comparison<Song> comesFirst)
        {
            if (count <= 1)
            {
                return;
            }

            for (SongNode current = head; current != null; current = current.Next)
            {
                SongNode best = current;
                for (SongNode node = current.Next; node != null; node = node.Next)
                {
                    if (comesFirst(node.Data, best.Data) < 0)
                    {
                        best = node;
                    }
                }

                if (best != current)
                {
                    Song temp = current.Data;
                    current.Data = best.Data;
                    best.Data = temp;
                }
            }
        }

        // ---------- أدوات داخلية ----------
        private static bool ContainsText(string text, string clue)
        {
            return text != null && text.IndexOf(clue, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private SongNode GetNodeAt(int index)
        {
            SongNode node = head;
            for (int i = 0; i < index && node != null; i++)
            {
                node = node.Next;
            }
            return node;
        }

        // بتفصل العقدة عن الليست من غير ما تغيّر count (الاستدعاء هو المسؤول عنه)
        private void Unlink(SongNode node)
        {
            if (node.Prev != null)
            {
                node.Prev.Next = node.Next;
            }
            else
            {
                head = node.Next;
            }

            if (node.Next != null)
            {
                node.Next.Prev = node.Prev;
            }
            else
            {
                tail = node.Prev;
            }

            node.Prev = null;
            node.Next = null;
        }
    }
}