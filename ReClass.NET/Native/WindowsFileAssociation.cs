using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace ReClassNET.Native;

[SupportedOSPlatform("windows")]
internal static class WindowsFileAssociation
{
	[DllImport("shell32.dll")]
	private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

	private const int SHCNE_ASSOCCHANGED = 0x08000000;
	private const uint SHCNF_IDLIST = 0x0000;

	public static bool RegisterExtension(string fileExtension, string extensionId, string applicationPath, string applicationName)
	{
		try
		{
			var classesRoot = Registry.ClassesRoot;

			using (var fileExtensionKey = classesRoot.CreateSubKey(fileExtension))
			{
				fileExtensionKey?.SetValue(string.Empty, extensionId, RegistryValueKind.String);
			}

			using (var extensionInfoKey = classesRoot.CreateSubKey(extensionId))
			{
				extensionInfoKey?.SetValue(string.Empty, applicationName, RegistryValueKind.String);

				using (var icon = extensionInfoKey?.CreateSubKey("DefaultIcon"))
				{
					icon?.SetValue(string.Empty, "\"" + applicationPath + "\",0", RegistryValueKind.String);
				}

				using (var shellKey = extensionInfoKey?.CreateSubKey("shell"))
				{
					using (var openKey = shellKey?.CreateSubKey("open"))
					{
						openKey?.SetValue(string.Empty, $"&Open with {applicationName}", RegistryValueKind.String);

						using (var commandKey = openKey?.CreateSubKey("command"))
						{
							commandKey?.SetValue(string.Empty, $"\"{applicationPath}\" \"%1\"", RegistryValueKind.String);
						}
					}
				}
			}

			ShChangeNotify();

			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static void UnregisterExtension(string fileExtension, string extensionId)
	{
		try
		{
			var classesRoot = Registry.ClassesRoot;

			classesRoot.DeleteSubKeyTree(fileExtension);
			classesRoot.DeleteSubKeyTree(extensionId);

			ShChangeNotify();
		}
		catch
		{
			// ignored
		}
	}

	private static void ShChangeNotify()
	{
		try
		{
			SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
		}
		catch
		{
			// ignored
		}
	}
}
