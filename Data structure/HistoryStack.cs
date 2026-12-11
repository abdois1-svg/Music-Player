using System;
using System.Collections.Generic;

namespace music_player_project.Data_structure
{
    internal class HistoryStack
    {
        private SongNode top { get; set; }
        private int count { get; set; }

        public int Count
        {
            get { return count; }
        }

        public HistoryStack()
        {
            top = null;
            count = 0;
        }

        public bool IsEmpty()
        {
            return count == 0;
        }

        public void Push(Song song)
        {
            if (song == null)
            {
                throw new ArgumentNullException("song");
            }
            SongNode newNode = new SongNode(song);
            newNode.Next = top;
            top = newNode;
            count++;
        }

        public Song Pop()
        {
            if (IsEmpty())
            {
                throw new InvalidOperationException("Stack is empty.");
            }
            SongNode poppedNode = top;
            top = top.Next;
            count--;
            return poppedNode.Data;
        }

        public Song Peek()
        {
            if (IsEmpty())
            {
                throw new InvalidOperationException("Stack is empty.");
            }
            return top.Data;
        }

        // قراءة غير مدمّرة: بتمشي على العقد من فوق لتحت من غير أي Pop
        public List<Song> GetAll()
        {
            List<Song> result = new List<Song>();
            for (SongNode node = top; node != null; node = node.Next)
            {
                result.Add(node.Data);
            }
            return result;
        }
    }
}