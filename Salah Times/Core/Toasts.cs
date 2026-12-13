using System;
using System.IO;
using System.Security;
using Microsoft.Win32;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace SalahTimes.Core
{
    /// <summary>Real Windows notifications, with the app's own name and icon.</summary>
    internal sealed class Toasts
    {
        public const string AppId = "ArionUkshini.SalahTimes";

        private readonly Action clicked;
        private readonly Action<string, string> fallback;
        // Windows only reports the click while the notification is still held here.
        private ToastNotification last;

        public Toasts(Action clicked, Action<string, string> fallback)
        {
            this.clicked = clicked;
            this.fallback = fallback;
        }

        public void Show(string title, string text)
        {
            try
            {
                Register();
                var xml = new XmlDocument();
                xml.LoadXml($@"<toast><visual><binding template=""ToastGeneric""><text>{SecurityElement.Escape(title)}</text><text>{SecurityElement.Escape(text)}</text></binding></visual></toast>");
                // One tag: the prayer itself takes the place of the reminder before it.
                last = new ToastNotification(xml) { Tag = "prayer", ExpirationTime = DateTimeOffset.Now.AddHours(1) };
                last.Activated += (sender, args) => clicked();
                ToastNotificationManager.CreateToastNotifier(AppId).Show(last);
            }
            catch (Exception)
            {
                // Some trimmed down Windows editions have no notification service.
                fallback(title, text);
            }
        }

        private static void Register()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\AppUserModelId\" + AppId))
            {
                key.SetValue("DisplayName", "Salah Times");
                key.SetValue("IconUri", Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon.png"));
            }
        }
    }
}
