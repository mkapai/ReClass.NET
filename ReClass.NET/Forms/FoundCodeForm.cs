using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Threading;
using ReClassNET.Debugger;
using ReClassNET.Extensions;
using ReClassNET.Memory;
using ReClassNET.Nodes;
using ReClassNET.UI;

namespace ReClassNET.Forms
{
	public partial class FoundCodeForm : Window
	{
		private class FoundCodeInfo
		{
			public ExceptionDebugInfo DebugInfo { get; set; }
			public DisassembledInstruction[] Instructions { get; set; }
		}

		private sealed class FoundCodeRecord : INotifyPropertyChanged
		{
			private int counter = 1;
			public int Counter
			{
				get => counter;
				set
				{
					if (counter == value) return;
					counter = value;
					PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Counter)));
				}
			}

			public string AddressStr { get; init; }
			public string Instruction { get; init; }
			public FoundCodeInfo Info { get; init; }

			public event PropertyChangedEventHandler PropertyChanged;
		}

		public delegate void StopEventHandler(object sender, EventArgs e);

		private readonly RemoteProcess process;
		private readonly ObservableCollection<FoundCodeRecord> recordItems = new();
		private readonly ListBox records = new();
		private readonly TextBox infoTextBox = new()
		{
			IsReadOnly = true,
			AcceptsReturn = true,
			FontFamily = UiTheme.GetMonoFontFamily()
		};
		private readonly TextBlock statusLabel = new() { [!TextBlock.TextProperty] = UiText.Bind("Active") };
		private readonly Ellipse statusDot = new() { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center };
		private volatile bool acceptNewRecords = true;

		public event StopEventHandler Stop;

		public FoundCodeForm(RemoteProcess process, IntPtr address, HardwareBreakpointTrigger trigger)
		{
			Contract.Requires(process != null);

			this.process = process;

			this[!TitleProperty] = UiText.Bind(trigger == HardwareBreakpointTrigger.Write ? "Find writes to {0}" : "Find accesses to {0}", address.ToString(Constants.AddressHexFormat));
			UiTheme.StyleWindow(this);
			Width = 760;
			Height = 600;

			var mono = UiTheme.GetMonoFontFamily();
			records.ItemsSource = recordItems;
			records.ItemTemplate = new FuncDataTemplate<FoundCodeRecord>((row, _) =>
			{
				if (row == null) return null;
				var rowGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("70,150,*") };
				var count = new TextBlock { FontFamily = mono, [!TextBlock.TextProperty] = new Binding(nameof(row.Counter)) };
				var addr = new TextBlock { FontFamily = mono, Text = row.AddressStr };
				UiTheme.BindResource(addr, TextBlock.ForegroundProperty, "AppSuccessBrush");
				var instr = new TextBlock { FontFamily = mono, Text = row.Instruction, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
				Grid.SetColumn(count, 0);
				Grid.SetColumn(addr, 1);
				Grid.SetColumn(instr, 2);
				rowGrid.Children.Add(count);
				rowGrid.Children.Add(addr);
				rowGrid.Children.Add(instr);
				return rowGrid;
			});
			records.SelectionChanged += foundCodeDataGridView_SelectionChanged;

			var headerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("70,150,*") };
			void AddCol(int col, string key)
			{
				var tb = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(key), FontWeight = Avalonia.Media.FontWeight.SemiBold, FontSize = 12 };
				tb.Classes.Add("muted");
				Grid.SetColumn(tb, col);
				headerGrid.Children.Add(tb);
			}
			AddCol(0, "Count");
			AddCol(1, "Address");
			AddCol(2, "Instruction");
			var listHeader = new Border { Classes = { "table-header" }, Child = headerGrid };

			var listDock = new DockPanel();
			DockPanel.SetDock(listHeader, Dock.Top);
			listDock.Children.Add(listHeader);
			listDock.Children.Add(records);
			var listBorder = new Border
			{
				BorderThickness = new Thickness(1),
				CornerRadius = new CornerRadius(6),
				ClipToBounds = true,
				Child = listDock
			};
			UiTheme.BindResource(listBorder, Border.BorderBrushProperty, "AppBorderBrush");

			var grid = new Grid { RowDefinitions = new RowDefinitions("*,6,*") };
			var splitter = new GridSplitter { ResizeDirection = GridResizeDirection.Rows };
			grid.Children.Add(listBorder);
			Grid.SetRow(splitter, 1);
			grid.Children.Add(splitter);
			Grid.SetRow(infoTextBox, 2);
			grid.Children.Add(infoTextBox);

			UiTheme.BindResource(statusDot, Shape.FillProperty, "AppSuccessBrush");
			var statusBadge = UiTheme.MakeBadge(statusLabel);
			var statusRow = Dialogs.Row(statusDot, statusBadge);

			var bottom = new DockPanel();
			var actions = Dialogs.RightRow(
				Dialogs.Button("Copy details", async () =>
				{
					if (!string.IsNullOrEmpty(infoTextBox.Text) && Clipboard != null)
						await Clipboard.SetTextAsync(infoTextBox.Text);
				}),
				Dialogs.Button("Stop", StopRecording),
				Dialogs.PrimaryButton("Create function", () => createFunctionButton_Click(this, EventArgs.Empty)),
				Dialogs.Button("Close", Close));
			DockPanel.SetDock(actions, Dock.Right);
			bottom.Children.Add(actions);
			bottom.Children.Add(statusRow);

			Content = Dialogs.Panel(grid, bottom: bottom);
			Closed += (_, _) => StopRecording();
		}

		private void foundCodeDataGridView_SelectionChanged(object sender, EventArgs e)
		{
			var info = GetSelectedInfo();
			if (info == null)
			{
				return;
			}

			var sb = new StringBuilder();

			for (var i = 0; i < 5; ++i)
			{
				if (info.Instructions[i] == null) continue;
				var code = $"{info.Instructions[i].Address.ToString(Constants.AddressHexFormat)} - {info.Instructions[i].Instruction}";
				if (i == 2)
				{
					sb.AppendLine(code + " <<<");
				}
				else
				{
					sb.AppendLine(code);
				}
			}

			sb.AppendLine();

#if RECLASSNET64
			sb.AppendLine($"RAX = {info.DebugInfo.Registers.Rax.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"RBX = {info.DebugInfo.Registers.Rbx.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"RCX = {info.DebugInfo.Registers.Rcx.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"RDX = {info.DebugInfo.Registers.Rdx.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"RDI = {info.DebugInfo.Registers.Rdi.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"RSI = {info.DebugInfo.Registers.Rsi.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"RSP = {info.DebugInfo.Registers.Rsp.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"RBP = {info.DebugInfo.Registers.Rbp.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"RIP = {info.DebugInfo.Registers.Rip.ToString(Constants.AddressHexFormat)}");

			sb.AppendLine($"R8  = {info.DebugInfo.Registers.R8.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"R9  = {info.DebugInfo.Registers.R9.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"R10 = {info.DebugInfo.Registers.R10.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"R11 = {info.DebugInfo.Registers.R11.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"R12 = {info.DebugInfo.Registers.R12.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"R13 = {info.DebugInfo.Registers.R13.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"R14 = {info.DebugInfo.Registers.R14.ToString(Constants.AddressHexFormat)}");
			sb.Append($"R15 = {info.DebugInfo.Registers.R15.ToString(Constants.AddressHexFormat)}");
#else
			sb.AppendLine($"EAX = {info.DebugInfo.Registers.Eax.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"EBX = {info.DebugInfo.Registers.Ebx.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"ECX = {info.DebugInfo.Registers.Ecx.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"EDX = {info.DebugInfo.Registers.Edx.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"EDI = {info.DebugInfo.Registers.Edi.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"ESI = {info.DebugInfo.Registers.Esi.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"ESP = {info.DebugInfo.Registers.Esp.ToString(Constants.AddressHexFormat)}");
			sb.AppendLine($"EBP = {info.DebugInfo.Registers.Ebp.ToString(Constants.AddressHexFormat)}");
			sb.Append($"EIP = {info.DebugInfo.Registers.Eip.ToString(Constants.AddressHexFormat)}");
#endif

			infoTextBox.Text = sb.ToString();
		}

		private void createFunctionButton_Click(object sender, EventArgs e)
		{
			var info = GetSelectedInfo();
			if (info == null)
			{
				return;
			}

			var disassembler = new Disassembler(process.CoreFunctions);
			var functionStartAddress = disassembler.RemoteGetFunctionStartAddress(process, info.DebugInfo.ExceptionAddress);
			if (functionStartAddress.IsNull())
			{
				Program.Logger.Log(Logger.LogLevel.Warning, UiText.Get("Could not find the start of the function."));

				return;
			}

			var node = LinkedWindowFeatures.CreateClassAtAddress(functionStartAddress, false);
			node.AddNode(new FunctionNode
			{
				Comment = info.Instructions[2]?.Instruction ?? string.Empty
			});
		}

		private FoundCodeInfo GetSelectedInfo() => (records.SelectedItem as FoundCodeRecord)?.Info;

		private void StopRecording()
		{
			acceptNewRecords = false;
			UiTheme.BindResource(statusDot, Shape.FillProperty, "AppTextMuted");
			statusLabel[!TextBlock.TextProperty] = UiText.Bind("Stopped");

			Stop?.Invoke(this, EventArgs.Empty);
		}

		public void AddRecord(ExceptionDebugInfo? context)
		{
			if (context == null || !acceptNewRecords)
			{
				return;
			}

			if (!Dispatcher.UIThread.CheckAccess())
			{
				Dispatcher.UIThread.Post(() => AddRecord(context));
				return;
			}

			var existing = recordItems.FirstOrDefault(r => r.Info.DebugInfo.ExceptionAddress == context.Value.ExceptionAddress);
			if (existing != null)
			{
				existing.Counter++;
				return;
			}

			var disassembler = new Disassembler(process.CoreFunctions);

			var causedByInstruction = disassembler.RemoteGetPreviousInstruction(process, context.Value.ExceptionAddress);
			if (causedByInstruction == null)
			{
				return;
			}

			var instructions = new DisassembledInstruction[5];
			instructions[2] = causedByInstruction;
			instructions[1] = disassembler.RemoteGetPreviousInstruction(process, instructions[2].Address);
			if (instructions[1] != null) instructions[0] = disassembler.RemoteGetPreviousInstruction(process, instructions[1].Address);

			var i = 3;
			foreach (var instruction in disassembler.RemoteDisassembleCode(process, context.Value.ExceptionAddress, 2 * Disassembler.MaximumInstructionLength, 2))
			{
				if (i >= instructions.Length) break;
				instructions[i++] = instruction;
			}

			var record = new FoundCodeRecord
			{
				AddressStr = causedByInstruction.Address.ToString(Constants.AddressHexFormat),
				Instruction = causedByInstruction.Instruction,
				Info = new FoundCodeInfo
				{
					DebugInfo = context.Value,
					Instructions = instructions
				}
			};
			recordItems.Add(record);
		}
	}
}
