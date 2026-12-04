using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Input.Platform;
using ReClassNET.Logger;
using ReClassNET.Nodes;
using ReClassNET.Project;

namespace ReClassNET.DataExchange.ReClass
{
	public class ReClassClipboard
	{
		/// <summary>The clipboard format string.</summary>
		private static readonly DataFormat<byte[]> ClipboardFormat = DataFormat.CreateBytesApplicationFormat("ReClass.NET.Nodes");

		/// <summary>Checks if ReClass.NET nodes are present in the clipboard.</summary>


		/// <summary>Copies the nodes to the clipboard.</summary>
		/// <param name="nodes">The nodes to copy.</param>
		/// <param name="logger">The logger.</param>
		public static async Task Copy(IEnumerable<BaseNode> nodes, ILogger logger)
		{
			Contract.Requires(nodes != null);
			Contract.Requires(logger != null);

			using var ms = new MemoryStream();

			ReClassNetFile.SerializeNodesToStream(ms, nodes, logger);

			var clipboard = Program.MainForm?.Clipboard;
			if (clipboard == null) return;
			var transfer = new DataTransfer();
			transfer.Add(DataTransferItem.Create(ClipboardFormat, ms.ToArray()));
			await clipboard.SetDataAsync(transfer);
		}

		/// <summary>Pastes nodes from the clipboard.</summary>
		/// <param name="templateProject">The project to resolve class references.</param>
		/// <param name="logger">The logger.</param>
		/// <returns>A list of <see cref="ClassNode"/> and <see cref="BaseNode"/>. If no data was present, both lists are empty.</returns>
		public static async Task<Tuple<List<ClassNode>, List<BaseNode>>> Paste(ReClassNetProject templateProject, ILogger logger)
		{
			Contract.Requires(templateProject != null);
			Contract.Requires(logger != null);
			Contract.Ensures(Contract.Result<Tuple<List<ClassNode>, List<BaseNode>>>() != null);

			var clipboard = Program.MainForm?.Clipboard;
			if (clipboard != null && await clipboard.TryGetValueAsync(ClipboardFormat) is byte[] data)
			{
				using var ms = new MemoryStream(data);

				return ReClassNetFile.DeserializeNodesFromStream(ms, templateProject, logger);
			}

			return Tuple.Create(new List<ClassNode>(), new List<BaseNode>());
		}
	}
}
