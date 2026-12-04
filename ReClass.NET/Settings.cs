using System.Drawing;
using System.Text;
using ReClassNET.Util;

namespace ReClassNET
{
	public class Settings
	{
		// Application Settings

		public string InterfaceLanguage { get; set; } = string.Empty;

		public string AppTheme { get; set; } = "Dark";

		public string LastProcess { get; set; } = string.Empty;

		public bool StayOnTop { get; set; } = false;

		public bool RunAsAdmin { get; set; } = false;

		public bool RandomizeWindowTitle { get; set; } = false;

		// Node Drawing Settings

		public bool ShowNodeAddress { get; set; } = true;

		public bool ShowNodeOffset { get; set; } = true;

		public bool ShowNodeText { get; set; } = true;

		public bool HighlightChangedValues { get; set; } = true;

		public Encoding RawDataEncoding { get; set; } = Encoding.GetEncoding(1252); /* Windows-1252 */

		// Comment Drawing Settings

		public bool ShowCommentFloat { get; set; } = true;

		public bool ShowCommentInteger { get; set; } = true;

		public bool ShowCommentPointer { get; set; } = true;

		public bool ShowCommentRtti { get; set; } = true;

		public bool ShowCommentSymbol { get; set; } = true;

		public bool ShowCommentString { get; set; } = true;

		public bool ShowCommentPluginInfo { get; set; } = true;

		// Colors

		public Color BackgroundColor { get; set; } = Color.FromArgb(24, 26, 32);

		public Color SelectedColor { get; set; } = Color.FromArgb(38, 52, 74);

		public Color HiddenColor { get; set; } = Color.FromArgb(46, 52, 64);

		public Color OffsetColor { get; set; } = Color.FromArgb(224, 108, 117);

		public Color AddressColor { get; set; } = Color.FromArgb(108, 198, 134);

		public Color HexColor { get; set; } = Color.FromArgb(200, 209, 223);

		public Color TypeColor { get; set; } = Color.FromArgb(97, 175, 239);

		public Color NameColor { get; set; } = Color.FromArgb(229, 192, 123);

		public Color ValueColor { get; set; } = Color.FromArgb(209, 154, 102);

		public Color IndexColor { get; set; } = Color.FromArgb(86, 182, 194);

		public Color CommentColor { get; set; } = Color.FromArgb(106, 153, 85);

		public Color TextColor { get; set; } = Color.FromArgb(152, 195, 121);

		public Color VTableColor { get; set; } = Color.FromArgb(198, 120, 221);

		public Color PluginColor { get; set; } = Color.FromArgb(224, 108, 159);

		public CustomDataMap CustomData { get; } = new CustomDataMap();

		public Settings Clone() => MemberwiseClone() as Settings;
	}
}
