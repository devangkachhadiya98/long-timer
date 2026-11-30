using System;
using System.IO;
using System.Media;
using System.Text;
using System.Windows.Forms;

namespace LongTimer
{
    sealed class NotificationAudio : IDisposable
    {
        SoundPlayer player;
        Stream audio;
        NotificationSound loaded;

        public bool Play(NotificationSound sound)
        {
            try
            {
                if (sound == NotificationSound.Silent)
                    return true;
                if (sound == NotificationSound.AppDefault || sound == NotificationSound.WindowsDefault)
                {
                    Dispose();
                    SystemSounds.Exclamation.Play();
                    return true;
                }
                if (player == null || loaded != sound)
                {
                    Dispose();
                    audio = CreateWave(sound);
                    player = new SoundPlayer(audio);
                    player.Load();
                    loaded = sound;
                }
                player.Play();
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine("Notification sound: " + ex.Message);
                Dispose();
                return false;
            }
        }

        internal static Stream CreateWave(NotificationSound tone)
        {
            const int rate = 16000;
            double[] notes = tone == NotificationSound.SoftChime ? new[] { 698d, 880 } :
             tone == NotificationSound.DoubleBeep ? new[] { 1000d, 1000 } : new[] { 820d, 660, 820 };
            int length = tone == NotificationSound.SoftChime ? 2100 : 1550;
            const int gap = 650;
            int samples = (length + gap) * notes.Length;
            var result = new MemoryStream();
            using (var writer = new BinaryWriter(result, Encoding.ASCII, true))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + samples * 2);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(samples * 2);
                foreach (double note in notes)
                {
                    for (int i = 0; i < length; i++)
                    {
                        double envelope = Math.Min(1, i / 130.0) * Math.Pow(1 - i / (double)length, 1.5);
                        writer.Write((short)(3500 * envelope * Math.Sin(i * 2 * Math.PI * note / rate)));
                    }
                    for (int i = 0; i < gap; i++)
                        writer.Write((short)0);
                }
            }
            result.Position = 0;
            return result;
        }

        public void Dispose()
        {
            if (player != null)
            {
                player.Stop();
                player.Dispose();
                player = null;
            }
            if (audio != null)
            {
                audio.Dispose();
                audio = null;
            }
        }
    }

    sealed class NotificationSoundSelector : ComboBox
    {
        sealed class Option
        {
            public NotificationSound Tone;
            public string Label;
            public override string ToString()
            {
                return Label;
            }
        }

        public NotificationSoundSelector(NotificationSound selected, bool allowAppDefault = false)
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            if (allowAppDefault)
                Add(NotificationSound.AppDefault, "Use app setting");
            Add(NotificationSound.WindowsDefault, "Windows default");
            Add(NotificationSound.SoftChime, "Soft chime");
            Add(NotificationSound.DoubleBeep, "Double beep");
            Add(NotificationSound.Alarm, "Alarm tone");
            Add(NotificationSound.Silent, "Silent");
            SelectedIndex = Math.Max(0, SelectedIndexFor(selected));
        }

        void Add(NotificationSound tone, string label)
        {
            Items.Add(new Option { Tone = tone, Label = label });
        }

        int SelectedIndexFor(NotificationSound tone)
        {
            for (int i = 0; i < Items.Count; i++)
                if (((Option)Items[i]).Tone == tone)
                    return i;
            return -1;
        }

        public NotificationSound Tone
        {
            get
            {
                return ((Option)SelectedItem).Tone;
            }
        }
    }
}
