using System;
using Icon = Avalonia.Media.Imaging.Bitmap;
using System.Runtime.InteropServices;

namespace ReClassNET.Native
{
	internal class NativeMethodsUnix : INativeMethods
	{
		public Icon GetIconForFile(string path)
		{
			return null;
		}

		public void EnableDebugPrivileges()
		{

		}

		public string UndecorateSymbolName(string name)
		{
			return name;
		}

		public void SetProcessDpiAwareness()
		{

		}

		public bool RegisterExtension(string fileExtension, string extensionId, string applicationPath, string applicationName)
		{
			return false;
		}

		public void UnregisterExtension(string fileExtension, string extensionId)
		{

		}
	}
}
