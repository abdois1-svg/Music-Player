using System;
using System.Collections.Generic;

namespace music_player_project.Data_structure
{
    internal class PlayNextQueue
    {
        private SongNode front { get; set; }
        private SongNode rear { get; set; }
        private int count { get; set; }

        public int Count
        {
            get { return count; }
        }

        public PlayNextQueue()
        {
            front = null;
            rear = null;
            count = 0;
        }

        public bool IsEmpty()
        {
            return count == 0;
        }

        public void AddSong(Song song)
        {
            if (song == null)
            {
                throw new ArgumentNullException("song");
            }

            SongNode newNode = new SongNode(song);
            if (count == 0)
            {
                front = newNode;
                rear = newNode;
            }
            else
            {
                newNode.Prev = rear;
                rear.Next = newNode;
                rear = newNode;
            }
            count++;
        }

        // بتشيل أول تكرار فقط وترجع true لو لقته
        public bool RemoveSong(Song song)
        {
            SongNode current = front;
            while (current != null)
            {
                if (current.Data == song)
                {
                    if (current.Prev != null)
                    {
                        current.Prev.Next = current.Next;
                    }
                    else
                    {
                        front = current.Next;
                    }

                    if (current.Next != null)
                    {
                        current.Next.Prev = current.Prev;
                    }
                    else
                    {
                        rear = current.Prev;
                    }

                    current.Next = null;
                    current.Prev = null;
                    count--;
                    return true;
                }
                current = current.Next;
            }
            return false;
        }

        public Song GetNextSong()
        {
            if (count == 0)
            {
                throw new InvalidOperationException("Queue is empty.");
            }

            SongNode nextSong = front;
            front = front.Next;
            if (front != null)
            {
                front.Prev = null;
            }
            else
            {
                rear = null;
            }
            count--;
            return nextSong.Data;
        }

        public Song Peek()
        {
            if (count == 0)
            {
                throw new InvalidOperationException("Queue is empty.");
            }
            return front.Data;
        }

        // قراءة غير مدمّرة للعرض
        public List<Song> GetAll()
        {
            List<Song> result = new List<Song>();
            for (SongNode node = front; node != null; node = node.Next)
            {
                result.Add(node.Data);
            }
            return result;
        }
    }
}