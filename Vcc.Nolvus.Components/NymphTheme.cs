using System.Drawing;

namespace Vcc.Nolvus.Components
{
    /// <summary>
    /// Nymph Installer colors. The orange comes from the Nymph logo (the warm
    /// auburn hair and skin tones). It is used on small accents: borders,
    /// progress bars and the selected tab line.
    /// </summary>
    public static class NymphTheme
    {
        public static readonly Color Orange = Color.FromArgb(232, 122, 48);
        public static readonly Color OrangeHover = Color.FromArgb(250, 150, 76);
        public static readonly Color OrangeDark = Color.FromArgb(150, 74, 30);
        public static readonly Color Background = Color.FromArgb(54, 54, 54);
        public static readonly Color BackgroundDark = Color.FromArgb(35, 35, 35);
        public static readonly Color Border = Color.FromArgb(70, 70, 70);
    }
}
