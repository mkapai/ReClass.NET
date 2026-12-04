using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using DrawingColor = System.Drawing.Color;

namespace ReClassNET.UI;

internal enum ThemeColorPreset
{
	ModernDark,
	ModernLight,
	Classic
}

internal static class UiTheme
{
	public static event Action ThemeChanged;

	public static FontFamily GetMonoFontFamily()
	{
		if (Program.MonoSpaceFont?.Font.FontFamily is { } f)
		{
			return f;
		}

		return new FontFamily(OperatingSystem.IsWindows()
			? "Cascadia Mono, Consolas, Courier New, monospace"
			: "JetBrains Mono, DejaVu Sans Mono, monospace");
	}

	public static FluentTheme CreateFluentTheme()
	{
		var theme = new FluentTheme();
		theme.Palettes[ThemeVariant.Dark] = new ColorPaletteResources
		{
			Accent = Color.Parse("#3B82F6"),
			RegionColor = Color.Parse("#14161B"),
			AltHigh = Color.Parse("#1C1F26"),
			AltLow = Color.Parse("#14161B"),
			AltMedium = Color.Parse("#181B22"),
			AltMediumHigh = Color.Parse("#222630"),
			AltMediumLow = Color.Parse("#16181F"),
			BaseHigh = Color.Parse("#E6EAF2"),
			BaseLow = Color.Parse("#2B3140"),
			BaseMedium = Color.Parse("#9AA5B8"),
			BaseMediumHigh = Color.Parse("#C4CCDB"),
			BaseMediumLow = Color.Parse("#5F6A7E"),
			ChromeLow = Color.Parse("#181B22"),
			ChromeMediumLow = Color.Parse("#1E222B"),
			ChromeMedium = Color.Parse("#242936"),
			ChromeHigh = Color.Parse("#32394A"),
			ListLow = Color.Parse("#1E222B"),
			ListMedium = Color.Parse("#273144")
		};
		theme.Palettes[ThemeVariant.Light] = new ColorPaletteResources
		{
			Accent = Color.Parse("#2563EB"),
			RegionColor = Color.Parse("#F5F7FA"),
			AltHigh = Color.Parse("#FFFFFF"),
			AltLow = Color.Parse("#F5F7FA"),
			AltMedium = Color.Parse("#EDF0F5"),
			AltMediumHigh = Color.Parse("#E4E8F0"),
			AltMediumLow = Color.Parse("#F8FAFC"),
			BaseHigh = Color.Parse("#181C24"),
			BaseLow = Color.Parse("#D0D7E2"),
			BaseMedium = Color.Parse("#5C6678"),
			BaseMediumHigh = Color.Parse("#374151"),
			BaseMediumLow = Color.Parse("#8B95A7"),
			ChromeLow = Color.Parse("#FFFFFF"),
			ChromeMediumLow = Color.Parse("#F3F5F9"),
			ChromeMedium = Color.Parse("#EAEEF5"),
			ChromeHigh = Color.Parse("#DCE2EC"),
			ListLow = Color.Parse("#EFF3F9"),
			ListMedium = Color.Parse("#DCE7F9")
		};
		return theme;
	}

	public static void RegisterResources(IResourceDictionary resources)
	{
		var dark = new ResourceDictionary
		{
			["AppWindowBg"] = Brush("#14161B"),
			["AppSidebarBg"] = Brush("#181B22"),
			["AppToolbarBg"] = Brush("#1C1F26"),
			["AppSurfaceBg"] = Brush("#181B22"),
			["AppCardBg"] = Brush("#1D212A"),
			["AppHeaderBg"] = Brush("#212631"),
			["AppStatusBarBg"] = Brush("#111318"),
			["AppBorderBrush"] = Brush("#2C3240"),
			["AppSubtleBorderBrush"] = Brush("#232834"),
			["AppSplitterBrush"] = Brush("#262B38"),
			["AppAccentBrush"] = Brush("#3B82F6"),
			["AppAccentHoverBrush"] = Brush("#60A5FA"),
			["AppAccentSubtleBrush"] = Brush("#1E304D"),
			["AppTextPrimary"] = Brush("#E6EAF2"),
			["AppTextSecondary"] = Brush("#A6B0C3"),
			["AppTextMuted"] = Brush("#6E788C"),
			["AppSuccessBrush"] = Brush("#4ADE80"),
			["AppWarningBrush"] = Brush("#FBBF24"),
			["AppDangerBrush"] = Brush("#F87171"),
			["AppRowHoverBrush"] = Brush("#242936")
		};

		var light = new ResourceDictionary
		{
			["AppWindowBg"] = Brush("#F5F7FA"),
			["AppSidebarBg"] = Brush("#FFFFFF"),
			["AppToolbarBg"] = Brush("#FFFFFF"),
			["AppSurfaceBg"] = Brush("#FFFFFF"),
			["AppCardBg"] = Brush("#FFFFFF"),
			["AppHeaderBg"] = Brush("#EFF2F7"),
			["AppStatusBarBg"] = Brush("#E9EEF5"),
			["AppBorderBrush"] = Brush("#D8DFE9"),
			["AppSubtleBorderBrush"] = Brush("#E5E9F0"),
			["AppSplitterBrush"] = Brush("#DCE2EC"),
			["AppAccentBrush"] = Brush("#2563EB"),
			["AppAccentHoverBrush"] = Brush("#1D4ED8"),
			["AppAccentSubtleBrush"] = Brush("#DBEAFE"),
			["AppTextPrimary"] = Brush("#181C24"),
			["AppTextSecondary"] = Brush("#4B5565"),
			["AppTextMuted"] = Brush("#7A8496"),
			["AppSuccessBrush"] = Brush("#16A34A"),
			["AppWarningBrush"] = Brush("#D97706"),
			["AppDangerBrush"] = Brush("#DC2626"),
			["AppRowHoverBrush"] = Brush("#EEF2F8")
		};

		resources.ThemeDictionaries[ThemeVariant.Dark] = dark;
		resources.ThemeDictionaries[ThemeVariant.Light] = light;
	}

	private static SolidColorBrush Brush(string hex) => new(Color.Parse(hex));

	public static Styles CreateAppStyles()
	{
		var styles = new Styles();

		styles.Add(new Style(x => x.OfType<Window>())
		{
			Setters =
			{
				new Setter(TemplatedControl.FontSizeProperty, 13.0)
			}
		});

		styles.Add(new Style(x => x.OfType<Button>())
		{
			Setters =
			{
				new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
				new Setter(TemplatedControl.PaddingProperty, new Thickness(12, 6)),
				new Setter(Layoutable.VerticalAlignmentProperty, VerticalAlignment.Center),
				new Setter(TemplatedControl.FontSizeProperty, 13.0)
			}
		});

		styles.Add(new Style(x => x.OfType<Button>().Class("accent"))
		{
			Setters =
			{
				new Setter(TemplatedControl.BackgroundProperty, new DynamicResourceExtension("AppAccentBrush")),
				new Setter(TemplatedControl.ForegroundProperty, Brushes.White),
				new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0))
			}
		});

		styles.Add(new Style(x => x.OfType<Button>().Class("accent").Class(":pointerover").Template().OfType<ContentPresenter>())
		{
			Setters =
			{
				new Setter(ContentPresenter.BackgroundProperty, new DynamicResourceExtension("AppAccentHoverBrush")),
				new Setter(ContentPresenter.ForegroundProperty, Brushes.White)
			}
		});

		styles.Add(new Style(x => x.OfType<Button>().Class("toolbar-btn"))
		{
			Setters =
			{
				new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
				new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0)),
				new Setter(TemplatedControl.PaddingProperty, new Thickness(5, 4)),
				new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(5)),
				new Setter(Layoutable.MinWidthProperty, 26.0),
				new Setter(Layoutable.MinHeightProperty, 26.0)
			}
		});

		styles.Add(new Style(x => x.OfType<Button>().Class("toolbar-btn").Class(":pointerover").Template().OfType<ContentPresenter>())
		{
			Setters =
			{
				new Setter(ContentPresenter.BackgroundProperty, new DynamicResourceExtension("AppRowHoverBrush"))
			}
		});

		styles.Add(new Style(x => x.OfType<Button>().Class("icon-btn"))
		{
			Setters =
			{
				new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
				new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0)),
				new Setter(TemplatedControl.PaddingProperty, new Thickness(4)),
				new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(5))
			}
		});

		styles.Add(new Style(x => x.OfType<Button>().Class("icon-btn").Class(":pointerover").Template().OfType<ContentPresenter>())
		{
			Setters =
			{
				new Setter(ContentPresenter.BackgroundProperty, new DynamicResourceExtension("AppRowHoverBrush"))
			}
		});

		styles.Add(new Style(x => x.OfType<Button>().Class("pill-btn"))
		{
			Setters =
			{
				new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
				new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
				new Setter(TemplatedControl.BorderBrushProperty, new DynamicResourceExtension("AppSubtleBorderBrush")),
				new Setter(TemplatedControl.PaddingProperty, new Thickness(8, 2)),
				new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(10)),
				new Setter(TemplatedControl.FontSizeProperty, 11.5)
			}
		});

		styles.Add(new Style(x => x.OfType<Button>().Class("pill-btn").Class(":pointerover").Template().OfType<ContentPresenter>())
		{
			Setters =
			{
				new Setter(ContentPresenter.BackgroundProperty, new DynamicResourceExtension("AppRowHoverBrush"))
			}
		});

		styles.Add(new Style(x => x.OfType<TextBox>())
		{
			Setters =
			{
				new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
				new Setter(TemplatedControl.PaddingProperty, new Thickness(8, 5)),
				new Setter(TemplatedControl.FontSizeProperty, 13.0)
			}
		});

		styles.Add(new Style(x => x.OfType<ComboBox>())
		{
			Setters =
			{
				new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
				new Setter(TemplatedControl.PaddingProperty, new Thickness(10, 5)),
				new Setter(TemplatedControl.FontSizeProperty, 13.0)
			}
		});

		styles.Add(new Style(x => x.OfType<TabItem>())
		{
			Setters =
			{
				new Setter(TemplatedControl.FontSizeProperty, 13.0),
				new Setter(TemplatedControl.PaddingProperty, new Thickness(12, 6))
			}
		});

		styles.Add(new Style(x => x.OfType<ListBoxItem>())
		{
			Setters =
			{
				new Setter(TemplatedControl.PaddingProperty, new Thickness(8, 5)),
				new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(4))
			}
		});

		styles.Add(new Style(x => x.OfType<TreeViewItem>())
		{
			Setters =
			{
				new Setter(TemplatedControl.PaddingProperty, new Thickness(4, 3)),
				new Setter(TemplatedControl.FontSizeProperty, 13.0)
			}
		});

		styles.Add(new Style(x => x.OfType<Border>().Class("card"))
		{
			Setters =
			{
				new Setter(Border.BackgroundProperty, new DynamicResourceExtension("AppCardBg")),
				new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("AppBorderBrush")),
				new Setter(Border.BorderThicknessProperty, new Thickness(1)),
				new Setter(Border.CornerRadiusProperty, new CornerRadius(8)),
				new Setter(Decorator.PaddingProperty, new Thickness(14))
			}
		});

		styles.Add(new Style(x => x.OfType<Border>().Class("table-header"))
		{
			Setters =
			{
				new Setter(Border.BackgroundProperty, new DynamicResourceExtension("AppHeaderBg")),
				new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("AppBorderBrush")),
				new Setter(Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1)),
				new Setter(Decorator.PaddingProperty, new Thickness(10, 6))
			}
		});

		styles.Add(new Style(x => x.OfType<TextBlock>().Class("section-title"))
		{
			Setters =
			{
				new Setter(TextBlock.FontWeightProperty, FontWeight.SemiBold),
				new Setter(TextBlock.FontSizeProperty, 13.0),
				new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("AppTextPrimary"))
			}
		});

		styles.Add(new Style(x => x.OfType<TextBlock>().Class("muted"))
		{
			Setters =
			{
				new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("AppTextMuted")),
				new Setter(TextBlock.FontSizeProperty, 12.0)
			}
		});

		styles.Add(new Style(x => x.OfType<TextBlock>().Class("mono"))
		{
			Setters =
			{
				new Setter(TextBlock.FontFamilyProperty, GetMonoFontFamily())
			}
		});

		styles.Add(new Style(x => x.OfType<GridSplitter>())
		{
			Setters =
			{
				new Setter(TemplatedControl.BackgroundProperty, new DynamicResourceExtension("AppSplitterBrush"))
			}
		});

		styles.Add(new Style(x => x.OfType<GridSplitter>().Class(":pointerover"))
		{
			Setters =
			{
				new Setter(TemplatedControl.BackgroundProperty, new DynamicResourceExtension("AppAccentBrush"))
			}
		});

		return styles;
	}

	public static void StyleWindow(Window window)
	{
		if (window == null) return;
		BindResource(window, TemplatedControl.BackgroundProperty, "AppWindowBg");
		window.Icon ??= Forms.Dialogs.AppIcon;
		window.Topmost = Program.Settings?.StayOnTop == true;
	}

	public static void BindResource(AvaloniaObject target, AvaloniaProperty property, string resourceKey)
	{
		if (Application.Current is { } app)
		{
			target.Bind(property, app.GetResourceObservable(resourceKey));
		}
	}

	public static Border MakeDivider(bool vertical = true)
	{
		var border = new Border
		{
			Margin = vertical ? new Thickness(4, 3) : new Thickness(0, 4)
		};
		if (vertical)
		{
			border.Width = 1;
			border.VerticalAlignment = VerticalAlignment.Stretch;
		}
		else
		{
			border.Height = 1;
			border.HorizontalAlignment = HorizontalAlignment.Stretch;
		}
		BindResource(border, Border.BackgroundProperty, "AppBorderBrush");
		return border;
	}

	public static Border MakeBadge(TextBlock label)
	{
		label.FontSize = 11.5;
		var border = new Border
		{
			CornerRadius = new CornerRadius(10),
			Padding = new Thickness(8, 2),
			BorderThickness = new Thickness(1),
			VerticalAlignment = VerticalAlignment.Center,
			Child = label
		};
		BindResource(border, Border.BackgroundProperty, "AppHeaderBg");
		BindResource(border, Border.BorderBrushProperty, "AppBorderBrush");
		return border;
	}

	public static bool IsDarkThemeActive()
	{
		var app = Application.Current;
		if (app == null) return true;
		var variant = app.ActualThemeVariant;
		if (variant == ThemeVariant.Light) return false;
		if (variant == ThemeVariant.Dark) return true;
		return !string.Equals(Program.Settings?.AppTheme, "Light", StringComparison.OrdinalIgnoreCase);
	}

	private static bool isApplyingTheme;

	public static void ApplyTheme(string themeName, Settings settings = null, bool syncCanvasIfPreset = false)
	{
		if (isApplyingTheme) return;
		isApplyingTheme = true;
		try
		{
			if (Application.Current is { } app)
			{
				var target = themeName switch
				{
					"Light" => ThemeVariant.Light,
					"System" => ThemeVariant.Default,
					_ => ThemeVariant.Dark
				};
				if (app.RequestedThemeVariant != target)
					app.RequestedThemeVariant = target;
			}

			if (syncCanvasIfPreset && settings != null && MatchesAnyPreset(settings))
			{
				var useDark = themeName switch
				{
					"Light" => false,
					"Dark" => true,
					_ => IsDarkThemeActive()
				};
				ApplyColorPreset(settings, useDark ? ThemeColorPreset.ModernDark : ThemeColorPreset.ModernLight);
			}

			ThemeChanged?.Invoke();
			Program.MainForm?.InvalidateMemoryView();
		}
		finally
		{
			isApplyingTheme = false;
		}
	}

	public static void ApplyColorPreset(Settings settings, ThemeColorPreset preset)
	{
		if (settings == null) return;
		switch (preset)
		{
			case ThemeColorPreset.ModernDark:
				settings.BackgroundColor = DrawingColor.FromArgb(24, 26, 32);
				settings.SelectedColor = DrawingColor.FromArgb(38, 52, 74);
				settings.HiddenColor = DrawingColor.FromArgb(46, 52, 64);
				settings.OffsetColor = DrawingColor.FromArgb(224, 108, 117);
				settings.AddressColor = DrawingColor.FromArgb(108, 198, 134);
				settings.HexColor = DrawingColor.FromArgb(200, 209, 223);
				settings.TypeColor = DrawingColor.FromArgb(97, 175, 239);
				settings.NameColor = DrawingColor.FromArgb(229, 192, 123);
				settings.ValueColor = DrawingColor.FromArgb(209, 154, 102);
				settings.IndexColor = DrawingColor.FromArgb(86, 182, 194);
				settings.CommentColor = DrawingColor.FromArgb(106, 153, 85);
				settings.TextColor = DrawingColor.FromArgb(152, 195, 121);
				settings.VTableColor = DrawingColor.FromArgb(198, 120, 221);
				settings.PluginColor = DrawingColor.FromArgb(224, 108, 159);
				break;

			case ThemeColorPreset.ModernLight:
				settings.BackgroundColor = DrawingColor.FromArgb(250, 251, 253);
				settings.SelectedColor = DrawingColor.FromArgb(219, 234, 254);
				settings.HiddenColor = DrawingColor.FromArgb(226, 232, 240);
				settings.OffsetColor = DrawingColor.FromArgb(207, 34, 46);
				settings.AddressColor = DrawingColor.FromArgb(17, 128, 72);
				settings.HexColor = DrawingColor.FromArgb(36, 41, 47);
				settings.TypeColor = DrawingColor.FromArgb(9, 105, 218);
				settings.NameColor = DrawingColor.FromArgb(102, 57, 186);
				settings.ValueColor = DrawingColor.FromArgb(188, 76, 0);
				settings.IndexColor = DrawingColor.FromArgb(13, 122, 143);
				settings.CommentColor = DrawingColor.FromArgb(90, 122, 100);
				settings.TextColor = DrawingColor.FromArgb(10, 48, 105);
				settings.VTableColor = DrawingColor.FromArgb(130, 80, 223);
				settings.PluginColor = DrawingColor.FromArgb(191, 57, 137);
				break;

			case ThemeColorPreset.Classic:
				settings.BackgroundColor = DrawingColor.FromArgb(255, 255, 255);
				settings.SelectedColor = DrawingColor.FromArgb(240, 240, 240);
				settings.HiddenColor = DrawingColor.FromArgb(240, 240, 240);
				settings.OffsetColor = DrawingColor.FromArgb(255, 0, 0);
				settings.AddressColor = DrawingColor.FromArgb(0, 200, 0);
				settings.HexColor = DrawingColor.FromArgb(0, 0, 0);
				settings.TypeColor = DrawingColor.FromArgb(0, 0, 255);
				settings.NameColor = DrawingColor.FromArgb(32, 32, 128);
				settings.ValueColor = DrawingColor.FromArgb(255, 128, 0);
				settings.IndexColor = DrawingColor.FromArgb(32, 200, 200);
				settings.CommentColor = DrawingColor.FromArgb(0, 200, 0);
				settings.TextColor = DrawingColor.FromArgb(0, 0, 255);
				settings.VTableColor = DrawingColor.FromArgb(0, 255, 0);
				settings.PluginColor = DrawingColor.FromArgb(255, 0, 255);
				break;
		}
	}

	public static bool MatchesAnyPreset(Settings settings)
	{
		if (settings == null) return false;
		var rgb = settings.BackgroundColor.ToArgb() & 0xFFFFFF;
		return rgb == (DrawingColor.FromArgb(24, 26, 32).ToArgb() & 0xFFFFFF)
			|| rgb == (DrawingColor.FromArgb(250, 251, 253).ToArgb() & 0xFFFFFF)
			|| rgb == (DrawingColor.FromArgb(255, 255, 255).ToArgb() & 0xFFFFFF);
	}
}
