using EarTrumpet.Services;
using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace EarTrumpet
{
    class TrayIcon
    {
        public event Action Invoked = delegate { };

        private readonly System.Windows.Forms.NotifyIcon _trayIcon;
        private const string _deviceSeparatorName = "DeviceSeparator";
        private const string _deviceItemPrefix = "Device_";
        private readonly EarTrumpetAudioDeviceService _audioDeviceService;

        // 0 = muted, 1 = low, 2 = medium, 3 = high
        private readonly System.Drawing.Icon[] _volumeIcons;
        private readonly DispatcherTimer _volumeTimer;
        private int _lastVolumeState = -1;

        public TrayIcon()
        {
            _trayIcon = new System.Windows.Forms.NotifyIcon();
            _trayIcon.ContextMenu = new System.Windows.Forms.ContextMenu();
            _audioDeviceService = new EarTrumpetAudioDeviceService();

            _volumeIcons = new[]
            {
                LoadIcon("TrayMute.ico"),
                LoadIcon("TrayLow.ico"),
                LoadIcon("TrayMedium.ico"),
                LoadIcon("TrayHigh.ico")
            };

            var aboutString = Properties.Resources.ContextMenuAboutTitle;
            var version = Assembly.GetEntryAssembly().GetName().Version;

            var deviceSep = _trayIcon.ContextMenu.MenuItems.Add("-");
            deviceSep.Name = _deviceSeparatorName;

            var aboutItem = _trayIcon.ContextMenu.MenuItems.Add(String.Format("{0} Ear Trumpet {1} ...", aboutString, version));
            aboutItem.Click += About_Click;            

            var exitItem = _trayIcon.ContextMenu.MenuItems.Add(EarTrumpet.Properties.Resources.ContextMenuExitTitle);
            exitItem.Click += Exit_Click;

            _trayIcon.MouseClick += TrayIcon_MouseClick;
            _trayIcon.ContextMenu.Popup += ContextMenu_Popup;
            _trayIcon.Text = string.Concat("Ear Trumpet - ", EarTrumpet.Properties.Resources.TrayIconTooltipText);
            _trayIcon.Icon = _volumeIcons[3];
            _trayIcon.Visible = true;

            _volumeTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(750)
            };
            _volumeTimer.Tick += (s, e) => UpdateVolumeIcon();
            _volumeTimer.Start();
            UpdateVolumeIcon();
        }

        private static System.Drawing.Icon LoadIcon(string name)
        {
            return new System.Drawing.Icon(Application.GetResourceStream(new Uri($"pack://application:,,,/EarTrumpet;component/{name}")).Stream);
        }

        private void UpdateVolumeIcon()
        {
            try
            {
                var device = _audioDeviceService.GetAudioDevices().FirstOrDefault(x => x.IsDefault);
                if (device.Id == null) return;

                int state;
                if (device.IsMuted)
                {
                    state = 0;
                }
                else
                {
                    // Match the system icon: 0% muted, 1-32% one wave, 33-65% two waves, 66%+ three.
                    var percent = (int)Math.Round(_audioDeviceService.GetAudioDeviceVolume(device.Id) * 100f);
                    if (percent <= 0) state = 0;
                    else if (percent <= 32) state = 1;
                    else if (percent <= 65) state = 2;
                    else state = 3;
                }

                if (state == _lastVolumeState) return;
                _lastVolumeState = state;
                _trayIcon.Icon = _volumeIcons[state];
            }
            catch
            {
                // Never let icon refresh take the app down.
            }
        }

        private void ContextMenu_Popup(object sender, EventArgs e)
        {
            SetupDeviceMenuItems();
        }

        void TrayIcon_MouseClick(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left)
            {
                Invoked.Invoke();
            }            
        }

        void About_Click(object sender, EventArgs e)
        {
            Process.Start("http://github.com/File-New-Project/EarTrumpet");
        }

        void Exit_Click(object sender, EventArgs e)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            Application.Current.Shutdown();
        }

        void Device_Click(object sender, EventArgs e)
        {
            var id = ((System.Windows.Forms.MenuItem)sender).Name.Substring(_deviceItemPrefix.Length);
            _audioDeviceService.SetDefaultAudioDevice(id);            
        }

        private void SetupDeviceMenuItems()
        {
            for (int i = _trayIcon.ContextMenu.MenuItems.Count - 1; i >= 0; i--)
            {
                var item = _trayIcon.ContextMenu.MenuItems[i];
                if (item.Name.StartsWith(_deviceItemPrefix))
                {
                    _trayIcon.ContextMenu.MenuItems.Remove(item);
                }
            }

            var audioDevices = _audioDeviceService.GetAudioDevices().ToList();
            if (audioDevices.Count == 0)
            {
                var newItem = new System.Windows.Forms.MenuItem(EarTrumpet.Properties.Resources.ContextMenuNoDevices);
                newItem.Name = $"{_deviceItemPrefix}";
                newItem.Enabled = false;
                _trayIcon.ContextMenu.MenuItems.Add(0, newItem);
            }
            for (int j = 0; j < audioDevices.Count; j++)
            {
                var device = audioDevices[j];
                var newItem = new System.Windows.Forms.MenuItem(device.DisplayName, Device_Click);
                newItem.Name = $"{_deviceItemPrefix}{device.Id}";
                newItem.Checked = device.IsDefault;
                _trayIcon.ContextMenu.MenuItems.Add(j, newItem);
            }
        }
    }
}
