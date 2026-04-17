using NAudio.Wave;
using System;
using System.Net;
using System.Threading;
using System.Windows;

namespace RadioPlayer
{
    public partial class MainWindow : Window
    {
        private WaveOutEvent _waveOut;
        private BufferedWaveProvider _bufferedWaveProvider;
        private HttpWebRequest _request;
        private bool _isPlaying;
        private Thread _streamThread;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UrlTextBox.Text))
            {
                MessageBox.Show("Enter radio URL", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StopPlayback();
            StartPlayback(UrlTextBox.Text);
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            StopPlayback();
        }

        private void StartPlayback(string url)
        {
            try
            {
                _isPlaying = true;
                StatusText.Text = "Connecting...";
                StatusText.Foreground = System.Windows.Media.Brushes.Orange;

                _waveOut = new WaveOutEvent();
                var waveFormat = new WaveFormat(44100, 2);
                _bufferedWaveProvider = new BufferedWaveProvider(waveFormat);
                _bufferedWaveProvider.BufferDuration = TimeSpan.FromSeconds(10);
                _bufferedWaveProvider.ReadFully = true;

                _waveOut.Init(_bufferedWaveProvider);
                _waveOut.Play();

                _streamThread = new Thread(() => DownloadStream(url));
                _streamThread.IsBackground = true;
                _streamThread.Start();
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    StatusText.Text = "Error: " + ex.Message;
                    StatusText.Foreground = System.Windows.Media.Brushes.Red;
                });
            }
        }

        private void DownloadStream(string url)
        {
            try
            {
                _request = (HttpWebRequest)WebRequest.Create(url);
                _request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";
                _request.Timeout = 15000;

                using (var response = _request.GetResponse())
                using (var stream = response.GetResponseStream())
                {
                    byte[] buffer = new byte[65536];
                    int bytesRead;

                    Dispatcher.Invoke(() =>
                    {
                        StatusText.Text = "Playing...";
                        StatusText.Foreground = System.Windows.Media.Brushes.Green;
                    });

                    while (_isPlaying && (bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        _bufferedWaveProvider?.AddSamples(buffer, 0, bytesRead);
                    }
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    StatusText.Text = "Stream error: " + ex.Message;
                    StatusText.Foreground = System.Windows.Media.Brushes.Red;
                });
            }
        }

        private void StopPlayback()
        {
            _isPlaying = false;
            _request?.Abort();

            if (_streamThread != null && _streamThread.IsAlive)
            {
                _streamThread.Join(1000);
            }

            _waveOut?.Stop();
            _waveOut?.Dispose();
            _waveOut = null;
            _bufferedWaveProvider = null;

            StatusText.Text = "Stopped";
            StatusText.Foreground = System.Windows.Media.Brushes.Gray;
        }

        protected override void OnClosed(EventArgs e)
        {
            StopPlayback();
            base.OnClosed(e);
        }
    }
}