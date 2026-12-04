using System;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Security.Principal;

namespace ReClassNET.Util
{
	public static class WinUtil
	{
		public static bool IsWindows9x { get; }

		public static bool IsWindows2000 { get; }

		public static bool IsWindowsXP { get; }

		public static bool IsAtLeastWindows2000 { get; }

		public static bool IsAtLeastWindowsVista { get; }

		public static bool IsAtLeastWindows7 { get; }

		public static bool IsAtLeastWindows8 { get; }

		public static bool IsAtLeastWindows10 { get; }

		public static bool IsAdministrator
		{
			get
			{
				if (!OperatingSystem.IsWindows()) return false;

				using var identity = WindowsIdentity.GetCurrent();
				return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
			}
		}

		static WinUtil()
		{
			if (!OperatingSystem.IsWindows()) return;

			var os = Environment.OSVersion;
			var v = os.Version;

			IsWindows9x = os.Platform == PlatformID.Win32Windows;
			IsWindows2000 = v.Major == 5 && v.Minor == 0;
			IsWindowsXP = v.Major == 5 && v.Minor == 1;

			IsAtLeastWindows2000 = v.Major >= 5;
			IsAtLeastWindowsVista = v.Major >= 6;
			IsAtLeastWindows7 = v.Major >= 7 || v.Major == 6 && v.Minor >= 1;
			IsAtLeastWindows8 = v.Major >= 7 || v.Major == 6 && v.Minor >= 2;

			IsAtLeastWindows10 = OperatingSystem.IsWindowsVersionAtLeast(10);
		}

		/// <summary>Executes the a process with elevated permissions.</summary>
		/// <param name="applicationPath"> The executable path.</param>
		/// <param name="arguments">The arguments.</param>
		/// <returns>True if it succeeds, false if it fails.</returns>
		public static bool RunElevated(string applicationPath, string arguments)
		{
			Contract.Requires(applicationPath != null);

			try
			{
				var processStartInfo = new ProcessStartInfo
				{
					FileName = applicationPath,
					UseShellExecute = true,
					WindowStyle = ProcessWindowStyle.Normal
				};
				if (arguments != null)
				{
					processStartInfo.Arguments = arguments;
				}

				if (IsAtLeastWindowsVista)
				{
					processStartInfo.Verb = "runas";
				}

				Process.Start(processStartInfo);
			}
			catch (Exception)
			{
				return false;
			}

			return true;
		}
	}
}
