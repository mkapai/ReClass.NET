using System;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Text;
using ReClassNET.MemoryScanner;
using ReClassNET.MemoryScanner.Comparer;
using ReClassNET.Util;

namespace ReClassNET.Forms
{
	public partial class ScannerForm
	{
		private IScanComparer CreateComparer(ScanSettings settings)
		{
			Contract.Requires(settings != null);
			Contract.Ensures(Contract.Result<IScanComparer>() != null);

			var compareType = (ScanCompareType)compare.SelectedItem;
			var checkFirstInputField = compareType is not (ScanCompareType.Unknown or ScanCompareType.Changed or ScanCompareType.NotChanged or ScanCompareType.Increased or ScanCompareType.IncreasedOrEqual or ScanCompareType.Decreased or ScanCompareType.DecreasedOrEqual);
			var checkBothInputFields = compareType == ScanCompareType.Between || compareType == ScanCompareType.BetweenOrEqual;

			if (settings.ValueType == ScanValueType.Byte || settings.ValueType == ScanValueType.Short || settings.ValueType == ScanValueType.Integer || settings.ValueType == ScanValueType.Long)
			{
				var numberStyle = hex.IsChecked == true ? NumberStyles.HexNumber : NumberStyles.Integer;
				long value1 = 0;
				if (!long.TryParse((first.Text ?? ""), numberStyle, null, out value1) && checkFirstInputField) throw new FormatException(UiText.Format("Invalid scan value: {0}", first.Text));
				if (!long.TryParse((second.Text ?? ""), numberStyle, null, out var value2) && checkBothInputFields) throw new FormatException(UiText.Format("Invalid scan value: {0}", second.Text));

				if (compareType == ScanCompareType.Between || compareType == ScanCompareType.BetweenOrEqual)
				{
					if (value1 > value2)
					{
						Utils.Swap(ref value1, ref value2);
					}
				}

				switch (settings.ValueType)
				{
					case ScanValueType.Byte:
						return new ByteMemoryComparer(compareType, (byte)value1, (byte)value2);
					case ScanValueType.Short:
						return new ShortMemoryComparer(compareType, (short)value1, (short)value2, process.BitConverter);
					case ScanValueType.Integer:
						return new IntegerMemoryComparer(compareType, (int)value1, (int)value2, process.BitConverter);
					case ScanValueType.Long:
						return new LongMemoryComparer(compareType, value1, value2, process.BitConverter);
				}
			}
			else if (settings.ValueType == ScanValueType.Float || settings.ValueType == ScanValueType.Double)
			{
				int CalculateSignificantDigits(string input, NumberFormatInfo numberFormat)
				{
					Contract.Requires(input != null);
					Contract.Requires(numberFormat != null);

					var digits = 0;

					var decimalIndex = input.IndexOf(numberFormat.NumberDecimalSeparator, StringComparison.Ordinal);
					if (decimalIndex != -1)
					{
						digits = input.Length - 1 - decimalIndex;
					}

					return digits;
				}

				var nf1 = NumberFormat.GuessNumberFormat((first.Text ?? ""));
				double value1 = 0;
				if (!double.TryParse((first.Text ?? ""), NumberStyles.Float, nf1, out value1) && checkFirstInputField) throw new FormatException(UiText.Format("Invalid scan value: {0}", first.Text));
				var nf2 = NumberFormat.GuessNumberFormat((second.Text ?? ""));
				if (!double.TryParse((second.Text ?? ""), NumberStyles.Float, nf2, out var value2) && checkBothInputFields) throw new FormatException(UiText.Format("Invalid scan value: {0}", second.Text));

				if (compareType == ScanCompareType.Between || compareType == ScanCompareType.BetweenOrEqual)
				{
					if (value1 > value2)
					{
						Utils.Swap(ref value1, ref value2);
					}
				}

				var significantDigits = Math.Max(
					CalculateSignificantDigits((first.Text ?? ""), nf1),
					CalculateSignificantDigits((second.Text ?? ""), nf2)
				);

				var roundMode = (ScanRoundMode)round.SelectedItem;

				switch (settings.ValueType)
				{
					case ScanValueType.Float:
						return new FloatMemoryComparer(compareType, roundMode, significantDigits, (float)value1, (float)value2, process.BitConverter);
					case ScanValueType.Double:
						return new DoubleMemoryComparer(compareType, roundMode, significantDigits, value1, value2, process.BitConverter);
				}
			}
			else if (settings.ValueType == ScanValueType.ArrayOfBytes)
			{
				var pattern = BytePattern.Parse((first.Text ?? ""));

				return new ArrayOfBytesMemoryComparer(pattern);
			}
			else if (settings.ValueType == ScanValueType.String || settings.ValueType == ScanValueType.Regex)
			{
				if (string.IsNullOrEmpty((first.Text ?? "")))
				{
					throw new FormatException(UiText.Format("Invalid scan value: {0}", first.Text));
				}

				var encoding = (Encoding)encodingBox.SelectedItem;
				if (settings.ValueType == ScanValueType.String)
				{
					return new StringMemoryComparer((first.Text ?? ""), encoding, caseSensitive.IsChecked == true);
				}
				else
				{
					return new RegexStringMemoryComparer((first.Text ?? ""), encoding, caseSensitive.IsChecked == true);
				}
			}

			throw new InvalidOperationException();
		}

	}
}
