using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using music_player_project.Data_structure;
using WMPLib;

namespace music_player_project
{
    public partial class Form1 : Form
    {
        private readonly MusicPlayer player = new MusicPlayer();

        private WindowsMediaPlayer wmp;
        private System.Windows.Forms.Timer timer;

        // Drag and Drop
        private Song pendingDragSong;   // الأغنية اللي المستخدم ضغط عليها (قبل ما يبدأ السحب)
        private Song draggingSong;      // الأغنية اللي بتتسحب فعلاً
        private Point dragStartPoint;

        // عناصر الواجهة
        private ListBox lstPlaylist, lstQueue, lstHistory;
        private TextBox txtSearch;
        private ComboBox cmbSearchBy;
        private Label lblNow, lblTime;
        private TrackBar trkProgress, trkVolume;
        private Button btnPlayPause;

        public Form1()
        {
            InitializeComponent();
            BuildUI();

            wmp = new WindowsMediaPlayer();
            wmp.PlayStateChange += Wmp_PlayStateChange;
            wmp.settings.volume = trkVolume.Value;

            timer = new System.Windows.Forms.Timer { Interval = 500 };
            timer.Tick += Timer_Tick;
            timer.Start();

            FormClosing += (s, e) =>
            {
                timer.Stop();
                wmp.controls.stop();
            };
        }

        private bool IsSearching
        {
            get { return !string.IsNullOrWhiteSpace(txtSearch.Text); }
        }

        // =====================================================
        //  بناء الواجهة
        // =====================================================
        private Button MakeButton(string text, EventHandler onClick, int width = 90)
        {
            var b = new Button { Text = text, Width = width, Height = 32, Margin = new Padding(4) };
            b.Click += onClick;
            return b;
        }

        private void BuildUI()
        {
            Text = "Music Player";
            Size = new Size(1000, 650);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;

            // ---------- المنتصف ----------
            var center = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8) };
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

            // Playlist
            var gbPlaylist = new GroupBox { Text = "Playlist (drag to reorder)", Dock = DockStyle.Fill };
            lstPlaylist = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, AllowDrop = true };
            lstPlaylist.DoubleClick += LstPlaylist_DoubleClick;
            lstPlaylist.MouseDown += LstPlaylist_MouseDown;
            lstPlaylist.MouseMove += LstPlaylist_MouseMove;
            lstPlaylist.MouseUp += (s, e) => pendingDragSong = null;
            lstPlaylist.DragOver += LstPlaylist_DragOver;
            lstPlaylist.DragDrop += LstPlaylist_DragDrop;

            var plButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44 };
            plButtons.Controls.Add(MakeButton("Add Songs", BtnAddSongs_Click, 100));
            plButtons.Controls.Add(MakeButton("Remove", BtnRemoveSong_Click));
            plButtons.Controls.Add(MakeButton("Play Next >>", BtnAddToQueue_Click, 100));
            gbPlaylist.Controls.Add(lstPlaylist);
            gbPlaylist.Controls.Add(plButtons);

            // Queue + History
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            var gbQueue = new GroupBox { Text = "Play Next Queue", Dock = DockStyle.Fill };
            lstQueue = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
            var qButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44 };
            qButtons.Controls.Add(MakeButton("Remove from Queue", BtnRemoveFromQueue_Click, 140));
            gbQueue.Controls.Add(lstQueue);
            gbQueue.Controls.Add(qButtons);

            var gbHistory = new GroupBox { Text = "History (latest first)", Dock = DockStyle.Fill };
            lstHistory = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
            gbHistory.Controls.Add(lstHistory);

            right.Controls.Add(gbQueue, 0, 0);
            right.Controls.Add(gbHistory, 0, 1);

            center.Controls.Add(gbPlaylist, 0, 0);
            center.Controls.Add(right, 1, 0);

            // ---------- الأعلى: بحث + ترتيب ----------
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 6, 8, 0) };
            top.Controls.Add(new Label { Text = "Search:", AutoSize = true, Margin = new Padding(4, 8, 4, 0) });
            txtSearch = new TextBox { Width = 200, Margin = new Padding(4, 5, 4, 0) };
            txtSearch.TextChanged += (s, e) => RefreshPlaylist();
            top.Controls.Add(txtSearch);
            cmbSearchBy = new ComboBox { Width = 80, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(4, 5, 12, 0) };
            cmbSearchBy.Items.AddRange(new object[] { "All", "Title", "Artist" });
            cmbSearchBy.SelectedIndex = 0;
            cmbSearchBy.SelectedIndexChanged += (s, e) => RefreshPlaylist();
            top.Controls.Add(cmbSearchBy);
            top.Controls.Add(MakeButton("Sort: Title", (s, e) => { player.SortPlaylistByTitle(); RefreshPlaylist(); }, 100));
            top.Controls.Add(MakeButton("Sort: Artist", (s, e) => { player.SortPlaylistByArtist(); RefreshPlaylist(); }, 100));
            top.Controls.Add(MakeButton("Sort: Newest", (s, e) => { player.SortPlaylistByAddedTimeDescending(); RefreshPlaylist(); }, 100));

            // ---------- الأسفل: التحكم ----------
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 130, Padding = new Padding(8) };

            lblNow = new Label { Text = "Nothing playing", Dock = DockStyle.Top, Height = 24, Font = new Font(Font, FontStyle.Bold) };
            trkProgress = new TrackBar { Dock = DockStyle.Top, Minimum = 0, Maximum = 100, TickStyle = TickStyle.None, Height = 30 };
            trkProgress.Scroll += (s, e) =>
            {
                if (player.CurrentSong != null) wmp.controls.currentPosition = trkProgress.Value;
            };
            lblTime = new Label { Text = "00:00 / 00:00", Dock = DockStyle.Top, Height = 20, TextAlign = ContentAlignment.MiddleRight };

            var controls = new FlowLayoutPanel { Dock = DockStyle.Fill };
            controls.Controls.Add(MakeButton("|< Prev", BtnPrev_Click));
            btnPlayPause = MakeButton("Play", BtnPlayPause_Click);
            controls.Controls.Add(btnPlayPause);
            controls.Controls.Add(MakeButton("Stop", (s, e) => StopPlayback()));
            controls.Controls.Add(MakeButton("Next >|", BtnNext_Click));
            controls.Controls.Add(new Label { Text = "Volume:", AutoSize = true, Margin = new Padding(20, 10, 4, 0) });
            trkVolume = new TrackBar { Minimum = 0, Maximum = 100, Value = 70, Width = 150, TickStyle = TickStyle.None };
            trkVolume.Scroll += (s, e) => wmp.settings.volume = trkVolume.Value;
            controls.Controls.Add(trkVolume);

            // الترتيب مهم: Fill الأول وبعدها اللي معمول لهم Dock على الأطراف
            bottom.Controls.Add(controls);
            bottom.Controls.Add(lblTime);
            bottom.Controls.Add(trkProgress);
            bottom.Controls.Add(lblNow);

            Controls.Add(center);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        // =====================================================
        //  تحديث القوائم (كلها قراءة غير مدمّرة)
        // =====================================================
        private void RefreshPlaylist()
        {
            List<Song> items = IsSearching
                ? player.CurrentPlaylist.Search(txtSearch.Text, cmbSearchBy.SelectedItem.ToString())
                : player.CurrentPlaylist.GetAll();

            Fill(lstPlaylist, items);
        }

        private void RefreshQueue()
        {
            Fill(lstQueue, player.NextQueue.GetAll());
        }

        private void RefreshHistory()
        {
            Fill(lstHistory, player.History.GetAll());
        }

        private static void Fill(ListBox box, List<Song> items)
        {
            box.BeginUpdate();
            box.Items.Clear();
            foreach (Song s in items) box.Items.Add(s);
            box.EndUpdate();
        }

        // =====================================================
        //  Playlist: إضافة / حذف
        // =====================================================
        private void BtnAddSongs_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Select songs";
                ofd.Filter = "Audio files|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac|All files|*.*";
                ofd.Multiselect = true;
                if (ofd.ShowDialog() != DialogResult.OK) return;

                var existing = new HashSet<string>(
                    player.CurrentPlaylist.GetAll().Select(s => s.FilePath),
                    StringComparer.OrdinalIgnoreCase);
                int skipped = 0;

                foreach (string path in ofd.FileNames)
                {
                    if (!existing.Add(path))
                    {
                        skipped++;
                        continue;
                    }

                    IWMPMedia media = wmp.newMedia(path);

                    string title = media.getItemInfo("Title");
                    if (string.IsNullOrWhiteSpace(title))
                        title = Path.GetFileNameWithoutExtension(path);

                    string artist = media.getItemInfo("Author");
                    if (string.IsNullOrWhiteSpace(artist))
                        artist = "Unknown Artist";

                    string duration = media.durationString;
                    if (string.IsNullOrWhiteSpace(duration))
                        duration = "00:00";

                    player.AddSong(new Song(title, artist, duration, path));
                }

                if (skipped > 0)
                    MessageBox.Show(skipped + " duplicate file(s) were skipped.");
            }
            RefreshPlaylist();
        }

        private void BtnRemoveSong_Click(object sender, EventArgs e)
        {
            Song song = lstPlaylist.SelectedItem as Song;
            if (song == null) return;

            try
            {
                bool wasCurrent = player.RemoveSong(song);
                if (wasCurrent)
                {
                    StopPlayback();
                    lblNow.Text = "Nothing playing";
                }
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message);
            }

            RefreshPlaylist();
            RefreshQueue();
        }

        // =====================================================
        //  Drag and Drop لإعادة ترتيب الـ Playlist
        // =====================================================
        private void LstPlaylist_MouseDown(object sender, MouseEventArgs e)
        {
            int index = lstPlaylist.IndexFromPoint(e.Location);
            pendingDragSong = (e.Button == MouseButtons.Left && index != ListBox.NoMatches)
                ? lstPlaylist.Items[index] as Song
                : null;
            dragStartPoint = e.Location;
        }

        private void LstPlaylist_MouseMove(object sender, MouseEventArgs e)
        {
            if (pendingDragSong == null || e.Button != MouseButtons.Left || IsSearching) return;

            Size drag = SystemInformation.DragSize;
            if (Math.Abs(e.X - dragStartPoint.X) < drag.Width &&
                Math.Abs(e.Y - dragStartPoint.Y) < drag.Height) return;

            draggingSong = pendingDragSong;
            pendingDragSong = null;
            lstPlaylist.DoDragDrop(draggingSong, DragDropEffects.Move); // بيستنى لحد ما السحب يخلص
            draggingSong = null;
        }

        private void LstPlaylist_DragOver(object sender, DragEventArgs e)
        {
            e.Effect = (draggingSong != null && !IsSearching) ? DragDropEffects.Move : DragDropEffects.None;
        }

        private void LstPlaylist_DragDrop(object sender, DragEventArgs e)
        {
            if (draggingSong == null || IsSearching) return;

            Point pt = lstPlaylist.PointToClient(new Point(e.X, e.Y));
            int target = lstPlaylist.IndexFromPoint(pt);
            if (target == ListBox.NoMatches) target = lstPlaylist.Items.Count - 1; // رمي تحت آخر عنصر

            int from = player.CurrentPlaylist.IndexOf(draggingSong);
            if (from < 0 || from == target) return;

            player.CurrentPlaylist.MoveSong(from, target);
            RefreshPlaylist();
            lstPlaylist.SelectedIndex = target;
        }

        // =====================================================
        //  الـ Queue
        // =====================================================
        private void BtnAddToQueue_Click(object sender, EventArgs e)
        {
            Song song = lstPlaylist.SelectedItem as Song;
            if (song == null) return;

            player.AddToQueue(song);
            RefreshQueue();
        }

        private void BtnRemoveFromQueue_Click(object sender, EventArgs e)
        {
            Song song = lstQueue.SelectedItem as Song;
            if (song == null) return;

            player.RemoveFromQueue(song); // بتشيل أول تكرار فقط
            RefreshQueue();
        }

        // =====================================================
        //  التشغيل
        // =====================================================
        private void StartSong(Song song)
        {
            if (song == null) return;

            if (!File.Exists(song.FilePath))
            {
                MessageBox.Show("File not found:\n" + song.FilePath);
                StopPlayback();
                return;
            }

            wmp.URL = song.FilePath;
            wmp.controls.play();
            lblNow.Text = "Now playing: " + song;
        }

        private void StopPlayback()
        {
            wmp.controls.stop();
            trkProgress.Value = 0;
            lblTime.Text = "00:00 / 00:00";
            btnPlayPause.Text = "Play";
        }

        // بعد أي تغيير للأغنية الحالية في MusicPlayer
        private void OnSongChanged()
        {
            RefreshQueue();
            RefreshHistory();
            StartSong(player.CurrentSong);
        }

        private void LstPlaylist_DoubleClick(object sender, EventArgs e)
        {
            Song song = lstPlaylist.SelectedItem as Song;
            if (song != null && player.PlaySong(song))
                OnSongChanged();
        }

        private void BtnPlayPause_Click(object sender, EventArgs e)
        {
            if (player.CurrentSong == null)
            {
                Song selected = lstPlaylist.SelectedItem as Song;
                bool changed = selected != null ? player.PlaySong(selected) : player.PlayNextSong();
                if (changed) OnSongChanged();
                return;
            }

            if (wmp.playState == WMPPlayState.wmppsPlaying)
                wmp.controls.pause();
            else
                wmp.controls.play();
        }

        private void BtnNext_Click(object sender, EventArgs e)
        {
            PlayNextAndUpdate();
        }

        private void PlayNextAndUpdate()
        {
            if (player.PlayNextSong())
                OnSongChanged();
            else
                StopPlayback(); // آخر البلاي ليست ومفيش Queue
        }

        private void BtnPrev_Click(object sender, EventArgs e)
        {
            if (player.CurrentSong == null) return;

            // لو عدّى أكتر من 3 ثواني: ابدأ الأغنية من الأول
            if (wmp.controls.currentPosition > 3)
            {
                wmp.controls.currentPosition = 0;
                return;
            }

            if (player.PlayPreviousSong())
                OnSongChanged();
            else
                wmp.controls.currentPosition = 0; // الـ History فاضي
        }

        // =====================================================
        //  أحداث WMP والتايمر
        // =====================================================
        private void Wmp_PlayStateChange(int newState)
        {
            // نأجل التنفيذ عشان WMP ميتلخبطش لو غيّرنا الـ URL جوّه الحدث
            if (newState == (int)WMPPlayState.wmppsMediaEnded)
                BeginInvoke(new Action(PlayNextAndUpdate));
        }

        private static string Fmt(double seconds)
        {
            return TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(@"mm\:ss");
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (player.CurrentSong == null || wmp.currentMedia == null) return;

            double dur = wmp.currentMedia.duration;
            double pos = wmp.controls.currentPosition;

            if (dur > 0)
            {
                trkProgress.Maximum = Math.Max(1, (int)dur);
                trkProgress.Value = Math.Min(trkProgress.Maximum, Math.Max(0, (int)pos));
                lblTime.Text = Fmt(pos) + " / " + Fmt(dur);
            }

            btnPlayPause.Text = wmp.playState == WMPPlayState.wmppsPlaying ? "Pause" : "Play";
        }
    }
}