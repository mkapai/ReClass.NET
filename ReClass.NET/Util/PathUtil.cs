using System;
using System.Diagnostics.Contracts;
using System.IO;
using System.Reflection;

namespace ReClassNET.Util
{
	public class PathUtil
	{
		public static string ExecutablePath => Environment.ProcessPath;
		public static string ExecutableFolderPath => Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

		private static readonly Lazy<string> temporaryFolderPath = new Lazy<string>(Path.GetTempPath);

		/// <summary>Gets the full pathname of the temporary folder.</summary>
		/// <remarks>%temp%</remarks>
		public static string TemporaryFolderPath => temporaryFolderPath.Value;

		private static readonly Lazy<string> settingsFolderPath = new Lazy<string>(() =>
		{
			string applicationData;
			try
			{
				applicationData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
			}
			catch (Exception)
			{
				applicationData = ExecutableFolderPath;
			}

			string localApplicationData;
			try
			{
				localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			}
			catch (Exception)
			{
				localApplicationData = applicationData;
			}

			return Path.Combine(localApplicationData, Constants.ApplicationName);
		});

		/// <summary>Gets the full pathname of the settings folder.</summary>
		/// <remarks>%localappdata%\ReClass.NET\</remarks>
		public static string SettingsFolderPath => settingsFolderPath.Value;

		private static readonly Lazy<string> launcherExecutablePath = new Lazy<string>(() =>
		{
			var path = Path.Combine(Directory.GetParent(ExecutableFolderPath).FullName, Constants.LauncherExecutableName);
			return !File.Exists(path) ? null : path;
		});

		/// <summary>Gets the full pathname of the launcher executable.</summary>
		public static string LauncherExecutablePath => launcherExecutablePath.Value;

		/// <summary>Converts a file url to a normal path.</summary>
		/// <param name="url">URL of the file.</param>
		/// <returns>The path part of the URL.</returns>
		public static string FileUrlToPath(string url)
		{
			Contract.Requires(url != null);

			if (url.StartsWith("file:///", StringComparison.OrdinalIgnoreCase))
			{
				url = new Uri(url, UriKind.Absolute).LocalPath;
			}

			url = url.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

			return url;
		}
	}
}
