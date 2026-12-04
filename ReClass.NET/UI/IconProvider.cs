using System.Drawing;
using Image = Avalonia.Media.IImage;

namespace ReClassNET.UI
{
	public class IconProvider
	{
		public int Dimensions { get; } = 16;

		public Image OpenCloseOpen { get; } = Properties.Resources.B16x16_Open_Icon;
		public Image OpenCloseClosed { get; } = Properties.Resources.B16x16_Closed_Icon;
		public Image Delete { get; } = Properties.Resources.B16x16_Button_Delete;
		public Image DropArrow { get; } = Properties.Resources.B16x16_Button_Drop_Down;
		public Image Class { get; } = Properties.Resources.B16x16_Class_Type;
		public Image Enum { get; } = Properties.Resources.B16x16_Enum_Type;
		public Image Array { get; } = Properties.Resources.B16x16_Array_Type;
		public Image Union => Array;
		public Image LeftArrow { get; } = Properties.Resources.B16x16_Left_Button;
		public Image RightArrow { get; } = Properties.Resources.B16x16_Right_Button;
		public Image Change { get; } = Properties.Resources.B16x16_Exchange_Button;
		public Image Unsigned { get; } = Properties.Resources.B16x16_Unsigned_Type;
		public Image Signed { get; } = Properties.Resources.B16x16_Signed_Type;
		public Image Float { get; } = Properties.Resources.B16x16_Float_Type;
		public Image Double { get; } = Properties.Resources.B16x16_Double_Type;
		public Image Vector { get; } = Properties.Resources.B16x16_Vector_Type;
		public Image Matrix { get; } = Properties.Resources.B16x16_Matrix_Type;
		public Image Text { get; } = Properties.Resources.B16x16_Text_Type;
		public Image Pointer { get; } = Properties.Resources.B16x16_Pointer_Type;
		public Image Function { get; } = Properties.Resources.B16x16_Function_Type;
		public Image VirtualTable { get; } = Properties.Resources.B16x16_Interface_Type;
	}
}
