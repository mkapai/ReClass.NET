using System.Diagnostics.Contracts;
using System.Threading.Tasks;
using ReClassNET.Forms;

namespace ReClassNET.Debugger
{
	public static class RemoteDebuggerExtensions
	{
		public static async Task<bool> AskUserAndAttachDebugger(this RemoteDebugger debugger)
		{
			Contract.Requires(debugger != null);

			var attach = debugger.IsAttached || await Dialogs.Confirm(Program.MainForm, "Attach the debugger to the current process?");
			return debugger.StartDebuggerIfNeeded(() => attach);
		}
	}
}
