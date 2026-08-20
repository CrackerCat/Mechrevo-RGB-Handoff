using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using CCUWinUI.Helpers;
using CCUWinUI.Pages.Lighting;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.WinUI.Controls;
using Helpers;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using Windows.Storage;
using Windows.UI;
using WinRT;
using WinRT.CCUWinUIVtableClasses;
using WinUIGallery.Helpers;
using WinUIGallery.Models;
using WinUIGallery.ViewModels;

namespace WinUIGallery.Pages.Lighting.KeyBoard
{
	// Token: 0x02000134 RID: 308
	[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
	[WinRTExposedType(typeof(WinUIGallery_Pages_Lighting_LightBar_SmartLightbarViewWinRTTypeDetails))]
	public sealed class SingleZoneKeyboardView : Page, IComponentConnector
	{
		// Token: 0x06001CA0 RID: 7328 RVA: 0x0007A824 File Offset: 0x00078A24
		public SingleZoneKeyboardView()
		{
			this.InitializeComponent();
			this.vm = Ioc.Default.GetRequiredService<LightViewModel>();
			this.vm.IsActive = true;
			LightViewModel lightViewModel = this.vm;
			lightViewModel.LightDataChange = (ChangedHandler)Delegate.Remove(lightViewModel.LightDataChange, new ChangedHandler(this.OnLightDataChange));
			LightViewModel lightViewModel2 = this.vm;
			lightViewModel2.LightDataChange = (ChangedHandler)Delegate.Combine(lightViewModel2.LightDataChange, new ChangedHandler(this.OnLightDataChange));
			this.vm.dispatcherQueue = base.DispatcherQueue;
			base.DataContext = this.vm;
			SolidColorPicker blackColorPicker = this.BlackColorPicker;
			blackColorPicker.ColorChangeEventHandler = (EventHandler)Delegate.Combine(blackColorPicker.ColorChangeEventHandler, new EventHandler(this.BrightnessChange));
			SolidColorPicker whiteColorPicker = this.WhiteColorPicker;
			whiteColorPicker.ColorChangeEventHandler = (EventHandler)Delegate.Combine(whiteColorPicker.ColorChangeEventHandler, new EventHandler(this.BrightnessChange));
			SolidColorPicker blackColorPicker2 = this.BlackColorPicker;
			blackColorPicker2.CaptureLostEventHandler = (EventHandler)Delegate.Combine(blackColorPicker2.CaptureLostEventHandler, new EventHandler(this.ColorPickerLostCapture));
			SolidColorPicker whiteColorPicker2 = this.WhiteColorPicker;
			whiteColorPicker2.CaptureLostEventHandler = (EventHandler)Delegate.Combine(whiteColorPicker2.CaptureLostEventHandler, new EventHandler(this.ColorPickerLostCapture));
			RainbowColorPicker rainbowColorPicker = this.RainbowColorPicker;
			rainbowColorPicker.ColorChangeEventHandler = (EventHandler)Delegate.Combine(rainbowColorPicker.ColorChangeEventHandler, new EventHandler(this.RainbowColorPickerChange));
			this.InitializeDefault32Colors();
			this.selectedColorRect = this.monoColor;
			this.ManaSelectColor = this.MColor_First;
		}

		// Token: 0x06001CA1 RID: 7329 RVA: 0x0007AA34 File Offset: 0x00078C34
		private async void Page_Loaded(object sender, RoutedEventArgs e)
		{
			await Task.Delay(0xC8);
			AnimationHelper.ExecutePullDownAnimation(0x258, this.TitleTrans, this.TitleScaleTrans, this.TitleImageTrans, this.TitleImageScaleTrans, this.ScrollTrans, this.TitleImageRotateTrans);
		}

		// Token: 0x06001CA2 RID: 7330 RVA: 0x0007AA6B File Offset: 0x00078C6B
		protected override void OnNavigatedTo(NavigationEventArgs e)
		{
			Task.Run(delegate
			{
				TopicSendToServerQueue.SendTopicToServer(new TopicSendInfo("Keyboard/Ctrl", new
				{
					Action = "GETSTATUS"
				}, false, null));
			});
		}

		// Token: 0x06001CA3 RID: 7331 RVA: 0x0007AA94 File Offset: 0x00078C94
		private void InitializeDefault32Colors()
		{
			int num = 0;
			foreach (COLOR_CELL color_CELL in DefaultColorRange.m_color_cell)
			{
				if (color_CELL.Index != 0x1EU || this.vm.APVersionCheck < 0x17)
				{
					Rectangle rectangle = new Rectangle();
					rectangle.Fill = new SolidColorBrush(Color.FromArgb(byte.MaxValue, color_CELL.R, color_CELL.G, color_CELL.B));
					rectangle.Width = 28.0;
					rectangle.Height = 28.0;
					rectangle.Opacity = 0.8;
					rectangle.RadiusX = 5.0;
					rectangle.RadiusY = 5.0;
					Grid grid = new Grid();
					grid.Name = "Mono_" + color_CELL.Index.ToString();
					grid.Children.Add(rectangle);
					if (num % 4 == 0)
					{
						grid.Margin = new Thickness(10.0, 2.0, 2.0, 2.0);
					}
					else
					{
						grid.Margin = new Thickness(2.0);
					}
					grid.PointerPressed += this.Grid_PointerPressed;
					this.Default32Colors.Children.Add(grid);
					num++;
				}
			}
		}

		// Token: 0x06001CA4 RID: 7332 RVA: 0x0007AC2C File Offset: 0x00078E2C
		private void OnLightDataChange(object sender, object v)
		{
			string text = sender as string;
			if (text != null && text == "Keyboard/Status")
			{
				try
				{
					DispatcherQueue dispatcherQueue = base.DispatcherQueue;
					if (dispatcherQueue != null)
					{
						dispatcherQueue.TryEnqueue(DispatcherQueuePriority.Normal, delegate
						{
							if (this.m_bFirstInKeyboardpage)
							{
								this.m_bFirstInKeyboardpage = false;
								this.InitalizeFirstIn();
								this.SetColorPicker(this.singleZoneKeyboard.color.ColorBuffer[0]);
							}
							this.LightSlider.CurrentValue = this.vm.KeyboardBrightness;
							if (this.singleZoneKeyboard != null)
							{
								this.singleZoneKeyboard.light = this.vm.KeyboardBrightness.ToString();
								ApplicationData.Current.LocalSettings.Values[this.singleZoneSaveString] = Json.Stringify(this.singleZoneKeyboard);
							}
						});
					}
				}
				catch
				{
				}
			}
		}

		// Token: 0x06001CA5 RID: 7333 RVA: 0x0007AC88 File Offset: 0x00078E88
		private void InitalizeFirstIn()
		{
			this.InitEffectDic();
			string text = (string)ApplicationData.Current.LocalSettings.Values[this.singleZoneSaveString];
			if (text == null)
			{
				this.singleZoneKeyboard = new MyKeyBoard();
				this.singleZoneKeyboard.mode = RGBKB_Mode.Lighting.ToString();
				this.singleZoneKeyboard.effect = RGBKB_Effect.Single.ToString();
				this.singleZoneKeyboard.light = (this.vm.IsAC ? "3" : "0");
				this.singleZoneKeyboard.color = new color
				{
					isCircular = true,
					ColorBlocks = this.GetColorList().Count,
					ColorBuffer = this.GetColorList().ToArray()
				};
				this.SetDefault(true);
				this.InitUISetting();
				this.setEffectFinally("Default");
				return;
			}
			if (text != null)
			{
				this.singleZoneKeyboard = Json.ToObject<MyKeyBoard>(text);
				if (string.IsNullOrEmpty(this.singleZoneKeyboard.mode))
				{
					this.singleZoneKeyboard.mode = RGBKB_Mode.Lighting.ToString();
				}
				this.InitUISetting();
			}
		}

		// Token: 0x06001CA6 RID: 7334 RVA: 0x0007ADB8 File Offset: 0x00078FB8
		private void SetDefault(bool isFirstIn = true)
		{
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler;
			if (isFirstIn)
			{
				this.singleZoneKeyboard.effect = RGBKB_Effect.Single.ToString();
				this.singleZoneKeyboard.ManualInterval = "10";
				this.singleZoneKeyboard.MonochromeIndex = this.customEffect.GetDefatultSingleZoneColor();
				this.singleZoneKeyboard.color = new color
				{
					isCircular = true,
					ColorBlocks = this.GetColorList().Count,
					ColorBuffer = this.GetColorList().ToArray()
				};
				if (Convert.ToInt32(this.singleZoneKeyboard.MonochromeIndex) < 0x21)
				{
					COLOR_CELL color_CELL = DefaultColorRange.m_color_cell[Convert.ToInt32(this.singleZoneKeyboard.MonochromeIndex)];
					this.singleZoneKeyboard.color.ColorBuffer[0].R = (int)color_CELL.R;
					this.singleZoneKeyboard.color.ColorBuffer[0].G = (int)color_CELL.G;
					this.singleZoneKeyboard.color.ColorBuffer[0].B = (int)color_CELL.B;
					this.singleZoneKeyboard.color.ColorBuffer[0].R_position = this.RainbowColorPicker.GetPositionFromRgb(color_CELL.R, color_CELL.G, color_CELL.B);
					this.singleZoneKeyboard.color.ColorBuffer[0].W_position = 0x64;
					this.singleZoneKeyboard.color.ColorBuffer[0].B_position = 0x64;
				}
				this.singleZoneKeyboard.ManualIndex1 = "1";
				this.singleZoneKeyboard.ManualIndex2 = "7";
				this.singleZoneKeyboard.ManualIndex3 = "13";
				this.singleZoneKeyboard.ManualIndex4 = "19";
				this.singleZoneKeyboard.ManualIndex5 = "25";
				this.singleZoneKeyboard.ManualIndex6 = "30";
				this.singleZoneKeyboard.BreathingIndex = "1";
				this.singleZoneKeyboard.DefaultData = "";
				try
				{
					if (this.vm.DefaultData != null)
					{
						this.singleZoneKeyboard.effect = this.Translate_EC_RGBKB_Effect(Convert.ToByte(this.vm.DefaultData.effect)).ToString();
						this.singleZoneKeyboard.ManualInterval = this.vm.DefaultData.ManualInterval;
						this.singleZoneKeyboard.MonochromeIndex = this.vm.DefaultData.MonochromeIndex;
						if (Convert.ToInt32(this.vm.DefaultData.MonochromeIndex) < 0x21)
						{
							COLOR_CELL color_CELL2 = DefaultColorRange.m_color_cell[Convert.ToInt32(this.singleZoneKeyboard.MonochromeIndex)];
							this.singleZoneKeyboard.color.ColorBuffer[0].R = (int)color_CELL2.R;
							this.singleZoneKeyboard.color.ColorBuffer[0].G = (int)color_CELL2.G;
							this.singleZoneKeyboard.color.ColorBuffer[0].B = (int)color_CELL2.B;
							RGB_S rgb_S = this.singleZoneKeyboard.color.ColorBuffer[0];
							defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
							defaultInterpolatedStringHandler.AppendFormatted<byte>(color_CELL2.R, "X2");
							defaultInterpolatedStringHandler.AppendFormatted<byte>(color_CELL2.G, "X2");
							defaultInterpolatedStringHandler.AppendFormatted<byte>(color_CELL2.B, "X2");
							rgb_S.SolidColorEnd = defaultInterpolatedStringHandler.ToStringAndClear();
							this.singleZoneKeyboard.color.ColorBuffer[0].R_position = this.RainbowColorPicker.GetPositionFromRgb(color_CELL2.R, color_CELL2.G, color_CELL2.B);
							this.singleZoneKeyboard.color.ColorBuffer[0].W_position = 0x64;
							this.singleZoneKeyboard.color.ColorBuffer[0].B_position = 0x64;
						}
						this.singleZoneKeyboard.ManualIndex1 = this.vm.DefaultData.ManualIndex1;
						this.singleZoneKeyboard.ManualIndex2 = this.vm.DefaultData.ManualIndex2;
						this.singleZoneKeyboard.ManualIndex3 = this.vm.DefaultData.ManualIndex3;
						this.singleZoneKeyboard.ManualIndex4 = this.vm.DefaultData.ManualIndex4;
						this.singleZoneKeyboard.ManualIndex5 = this.vm.DefaultData.ManualIndex5;
						this.singleZoneKeyboard.ManualIndex6 = this.vm.DefaultData.ManualIndex6;
						this.singleZoneKeyboard.BreathingIndex = this.vm.DefaultData.BreathingIndex;
					}
					goto IL_07F5;
				}
				catch (Exception ex)
				{
					defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0x1B, 2);
					defaultInterpolatedStringHandler.AppendFormatted(this.className);
					defaultInterpolatedStringHandler.AppendLiteral(" | SetDefault | exception: ");
					defaultInterpolatedStringHandler.AppendFormatted<Exception>(ex);
					NLogHelper.Fatal(defaultInterpolatedStringHandler.ToStringAndClear());
					goto IL_07F5;
				}
			}
			if (this.singleZoneKeyboard.effect == RGBKB_Effect.Single.ToString())
			{
				if (this.vm.DefaultData != null)
				{
					this.singleZoneKeyboard.MonochromeIndex = this.vm.DefaultData.MonochromeIndex;
					if (Convert.ToInt32(this.vm.DefaultData.MonochromeIndex) < 0x21)
					{
						COLOR_CELL color_CELL3 = DefaultColorRange.m_color_cell[Convert.ToInt32(this.singleZoneKeyboard.MonochromeIndex)];
						this.singleZoneKeyboard.color.ColorBuffer[0].R = (int)color_CELL3.R;
						this.singleZoneKeyboard.color.ColorBuffer[0].G = (int)color_CELL3.G;
						this.singleZoneKeyboard.color.ColorBuffer[0].B = (int)color_CELL3.B;
						RGB_S rgb_S2 = this.singleZoneKeyboard.color.ColorBuffer[0];
						defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
						defaultInterpolatedStringHandler.AppendFormatted<byte>(color_CELL3.R, "X2");
						defaultInterpolatedStringHandler.AppendFormatted<byte>(color_CELL3.G, "X2");
						defaultInterpolatedStringHandler.AppendFormatted<byte>(color_CELL3.B, "X2");
						rgb_S2.SolidColorEnd = defaultInterpolatedStringHandler.ToStringAndClear();
						this.singleZoneKeyboard.color.ColorBuffer[0].R_position = this.RainbowColorPicker.GetPositionFromRgb(color_CELL3.R, color_CELL3.G, color_CELL3.B);
						this.singleZoneKeyboard.color.ColorBuffer[0].W_position = 0x64;
						this.singleZoneKeyboard.color.ColorBuffer[0].B_position = 0x64;
					}
				}
				else
				{
					this.singleZoneKeyboard.MonochromeIndex = this.customEffect.GetDefatultSingleZoneColor();
					this.singleZoneKeyboard.color = new color
					{
						isCircular = true,
						ColorBlocks = this.GetColorList().Count,
						ColorBuffer = this.GetColorList().ToArray()
					};
				}
			}
			else if (this.singleZoneKeyboard.effect == RGBKB_Effect.Manual.ToString())
			{
				if (this.vm.DefaultData != null)
				{
					this.singleZoneKeyboard.ManualIndex1 = this.vm.DefaultData.ManualIndex1;
					this.singleZoneKeyboard.ManualIndex2 = this.vm.DefaultData.ManualIndex2;
					this.singleZoneKeyboard.ManualIndex3 = this.vm.DefaultData.ManualIndex3;
					this.singleZoneKeyboard.ManualIndex4 = this.vm.DefaultData.ManualIndex4;
					this.singleZoneKeyboard.ManualIndex5 = this.vm.DefaultData.ManualIndex5;
					this.singleZoneKeyboard.ManualIndex6 = this.vm.DefaultData.ManualIndex6;
				}
				else
				{
					this.singleZoneKeyboard.ManualIndex1 = "1";
					this.singleZoneKeyboard.ManualIndex2 = "7";
					this.singleZoneKeyboard.ManualIndex3 = "13";
					this.singleZoneKeyboard.ManualIndex4 = "19";
					this.singleZoneKeyboard.ManualIndex5 = "25";
					this.singleZoneKeyboard.ManualIndex6 = "30";
				}
			}
			IL_07F5:
			this.singleZoneKeyboard.MonochromeIndex = "33";
			defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0x27, 2);
			defaultInterpolatedStringHandler.AppendFormatted(this.className);
			defaultInterpolatedStringHandler.AppendLiteral(" | SetDefault | LightingKeboardStatus: ");
			defaultInterpolatedStringHandler.AppendFormatted<MyKeyBoard>(this.singleZoneKeyboard);
			NLogHelper.Info(defaultInterpolatedStringHandler.ToStringAndClear());
		}

		// Token: 0x06001CA7 RID: 7335 RVA: 0x0007B624 File Offset: 0x00079824
		private void InitUISetting()
		{
			this.selectedEffect = this.singleZoneKeyboard.effect ?? "Single";
			this.ChangeEffectColorCount(this.selectedEffect.ToLowerInvariant());
			this.isFromUser = false;
			foreach (UIElement uielement in this.EffectBtnsPane.Children)
			{
				RadioButton radioButton = uielement as RadioButton;
				if (radioButton != null && radioButton.Name == this.selectedEffect)
				{
					radioButton.IsChecked = new bool?(true);
					this.CurrentEffectTxt.Text = this.effectDic[this.selectedEffect];
					break;
				}
			}
			this.isFromUser = true;
			this.InitMonoColorIndex(this.singleZoneKeyboard);
			this.InitManualIndex(this.singleZoneKeyboard);
			this.LightSlider.CurrentValue = (double)Convert.ToInt32(this.singleZoneKeyboard.light);
		}

		// Token: 0x06001CA8 RID: 7336 RVA: 0x0007B728 File Offset: 0x00079928
		private void InitMonoColorIndex(MyKeyBoard LightStatus)
		{
			Rectangle rectangle = this.Mono_33.Children[0] as Rectangle;
			if (LightStatus != null)
			{
				rectangle.Fill = new SolidColorBrush(Color.FromArgb(byte.MaxValue, Convert.ToByte(LightStatus.color.ColorBuffer[0].R), Convert.ToByte(LightStatus.color.ColorBuffer[0].G), Convert.ToByte(LightStatus.color.ColorBuffer[0].B)));
			}
		}

		// Token: 0x06001CA9 RID: 7337 RVA: 0x0007B7AC File Offset: 0x000799AC
		private void InitManualIndex(MyKeyBoard lightingKeboardStatus)
		{
			this.InitManualColor(Convert.ToInt32(lightingKeboardStatus.ManualIndex1), this.M_1);
			this.InitManualColor(Convert.ToInt32(lightingKeboardStatus.ManualIndex2), this.M_2);
			this.InitManualColor(Convert.ToInt32(lightingKeboardStatus.ManualIndex3), this.M_3);
			this.InitManualColor(Convert.ToInt32(lightingKeboardStatus.ManualIndex4), this.M_4);
			this.InitManualColor(Convert.ToInt32(lightingKeboardStatus.ManualIndex5), this.M_5);
			this.InitManualColor(Convert.ToInt32(lightingKeboardStatus.ManualIndex6), this.M_6);
			this.ManualGrid_PointerPressed(this.M_1, null);
			if (this.singleZoneKeyboard.ManualInterval != null)
			{
				this.ManualSlider.CurrentValue = (double)Convert.ToInt32(this.singleZoneKeyboard.ManualInterval);
				return;
			}
			this.ManualSlider.CurrentValue = (double)Convert.ToInt32(5);
		}

		// Token: 0x06001CAA RID: 7338 RVA: 0x0007B88C File Offset: 0x00079A8C
		private void InitManualColor(int colorindex, StackPanel stack)
		{
			if (colorindex == -1)
			{
				colorindex = 0;
			}
			COLOR_CELL color_CELL = DefaultColorRange.m_color_cell.SingleOrDefault<COLOR_CELL>((COLOR_CELL n) => (ulong)n.Index == (ulong)((long)colorindex));
			if (color_CELL == null)
			{
				color_CELL = DefaultColorRange.m_color_cell[0];
			}
			SolidColorBrush solidColorBrush = new SolidColorBrush(Color.FromArgb(byte.MaxValue, color_CELL.R, color_CELL.G, color_CELL.B));
			(stack.Children[0] as Rectangle).Fill = solidColorBrush;
		}

		// Token: 0x06001CAB RID: 7339 RVA: 0x0007B918 File Offset: 0x00079B18
		private List<RGB_S> GetColorList()
		{
			List<RGB_S> list = new List<RGB_S>();
			for (int i = 0; i < 7; i++)
			{
				list.Add(new RGB_S
				{
					ID = Convert.ToUInt32(i),
					R = 0xFF,
					G = 0,
					B = 0
				});
			}
			return list;
		}

		// Token: 0x06001CAC RID: 7340 RVA: 0x0007B968 File Offset: 0x00079B68
		private RGBKB_Effect Translate_EC_RGBKB_Effect(byte effect)
		{
			switch (effect)
			{
			case 1:
				return RGBKB_Effect.Single;
			case 2:
				return RGBKB_Effect.Breathing;
			case 3:
				return RGBKB_Effect.Rainbow;
			default:
				if (effect != 0x40)
				{
					return RGBKB_Effect.Single;
				}
				return RGBKB_Effect.Manual;
			}
		}

		// Token: 0x06001CAD RID: 7341 RVA: 0x0007B990 File Offset: 0x00079B90
		private uint ColorToIndex(StackPanel stack)
		{
			SolidColorBrush solidColorBrush = (SolidColorBrush)(stack.Children[0] as Rectangle).Fill;
			Color color = solidColorBrush.Color;
			COLOR_CELL color_CELL = DefaultColorRange.m_color_cell.SingleOrDefault<COLOR_CELL>((COLOR_CELL n) => (n.R == color.R) & (n.G == color.G) & (n.B == color.B));
			if (color_CELL != null)
			{
				return color_CELL.Index;
			}
			return 1U;
		}

		// Token: 0x06001CAE RID: 7342 RVA: 0x0007B9F0 File Offset: 0x00079BF0
		private void ChangeEffectColorCount(string effect)
		{
			this.RestoreBtn.Visibility = Visibility.Visible;
			if (effect == "rainbow")
			{
				this.ShowColorSelector(false);
				this.ManualSliderGrid.Visibility = Visibility.Collapsed;
				this.MonoPanel.Visibility = Visibility.Collapsed;
				this.SeparatorLine.Visibility = Visibility.Collapsed;
				this.RestoreBtn.Visibility = Visibility.Collapsed;
				return;
			}
			if (effect == "manual")
			{
				this.ShowColorSelector(true);
				this.MonoPanel.Visibility = Visibility.Collapsed;
				this.ColorPickerPane.Visibility = Visibility.Collapsed;
				this.ManualSliderGrid.Visibility = Visibility.Visible;
				this.ColorChangeTxt.Visibility = Visibility.Visible;
				this.SingleColorTxt.Visibility = Visibility.Collapsed;
				this.SeparatorLine.Visibility = Visibility.Visible;
				return;
			}
			if (effect == "single")
			{
				this.ShowColorSelector(true);
				this.selectedColorRect = this.monoColor;
				this.Default32Colors.Visibility = Visibility.Collapsed;
				this.ManualIndexGrid.Visibility = Visibility.Collapsed;
				this.ManualSliderGrid.Visibility = Visibility.Collapsed;
				this.ColorChangeTxt.Visibility = Visibility.Collapsed;
				this.SingleColorTxt.Visibility = Visibility.Visible;
				this.SeparatorLine.Visibility = Visibility.Visible;
			}
		}

		// Token: 0x06001CAF RID: 7343 RVA: 0x0007BB14 File Offset: 0x00079D14
		private void ShowColorSelector(bool isShow)
		{
			Visibility visibility = (isShow ? Visibility.Visible : Visibility.Collapsed);
			this.MonoPanel.Visibility = visibility;
			this.ManualIndexGrid.Visibility = visibility;
			this.ColorPickerPane.Visibility = visibility;
			this.Default32Colors.Visibility = visibility;
			this.ColorSelector.HorizontalAlignment = (isShow ? HorizontalAlignment.Center : HorizontalAlignment.Right);
			this.RestoreBtn.Margin = (isShow ? new Thickness(0.0) : new Thickness(0.0, 0.0, 60.0, 0.0));
		}

		// Token: 0x06001CB0 RID: 7344 RVA: 0x0007BBB4 File Offset: 0x00079DB4
		private void LayoutDataToLightingKeboardStatus()
		{
			this.singleZoneKeyboard.effect = this.selectedEffect;
			this.singleZoneKeyboard.light = this.LightSlider.CurrentValue.ToString();
			this.singleZoneKeyboard.MonochromeIndex = this.SingleColorSelectedIndex.Split('_', StringSplitOptions.None).Last<string>();
			this.singleZoneKeyboard.ManualIndex1 = this.ColorToIndex(this.M_1).ToString();
			this.singleZoneKeyboard.ManualIndex2 = this.ColorToIndex(this.M_2).ToString();
			this.singleZoneKeyboard.ManualIndex3 = this.ColorToIndex(this.M_3).ToString();
			this.singleZoneKeyboard.ManualIndex4 = this.ColorToIndex(this.M_4).ToString();
			this.singleZoneKeyboard.ManualIndex5 = this.ColorToIndex(this.M_5).ToString();
			this.singleZoneKeyboard.ManualIndex6 = this.ColorToIndex(this.M_6).ToString();
			this.singleZoneKeyboard.ManualInterval = this.ManualSlider.CurrentValue.ToString();
		}

		// Token: 0x06001CB1 RID: 7345 RVA: 0x0007BCE8 File Offset: 0x00079EE8
		private void setEffectFinally(string whoCalls)
		{
			NLogHelper.Info(this.className + " | setEffectFinally | whoCalls = " + whoCalls);
			this.LayoutDataToLightingKeboardStatus();
			this.singleZoneKeyboard.function = MyKeyBoardCmd.SetEffectALL;
			if (this.singleZoneKeyboard.mode == null)
			{
				this.singleZoneKeyboard.mode = "Lighting";
			}
			TopicSendToServerQueue.SendTopicToServer(new TopicSendInfo("Keyboard/Ctrl", this.singleZoneKeyboard, false, null));
			ApplicationData.Current.LocalSettings.Values[this.singleZoneSaveString] = Json.Stringify(this.singleZoneKeyboard);
		}

		// Token: 0x06001CB2 RID: 7346 RVA: 0x0007BD7C File Offset: 0x00079F7C
		private void LightEffectSwitch_Toggled(object sender, RoutedEventArgs e)
		{
			if (this.focusFlag)
			{
				this.focusFlag = false;
				this.vm.KEYBOARDSwitch = !this.vm.KEYBOARDSwitch;
				this.vm.ToggleKBBL(this.singleZoneKeyboard);
				this.focusFlag = true;
			}
		}

		// Token: 0x06001CB3 RID: 7347 RVA: 0x0007BDC9 File Offset: 0x00079FC9
		private void LightEffectSwitch_PointerMoved(object sender, RoutedEventArgs e)
		{
			this.focusFlag = true;
		}

		// Token: 0x06001CB4 RID: 7348 RVA: 0x0007BDD2 File Offset: 0x00079FD2
		private void LightEffectSwitch_PointerExited(object sender, RoutedEventArgs e)
		{
			this.focusFlag = false;
		}

		// Token: 0x06001CB5 RID: 7349 RVA: 0x0007BDDC File Offset: 0x00079FDC
		private void InitEffectDic()
		{
			this.effectDic.Clear();
			foreach (RGBKB_Effect rgbkb_Effect in this.effectlist)
			{
				string text = rgbkb_Effect.ToString();
				string text2 = "";
				string text3;
				if (rgbkb_Effect.ToString().ToLowerInvariant().Contains("single"))
				{
					text3 = "str" + rgbkb_Effect.ToString();
				}
				else
				{
					text3 = "strSingleZoneEffect" + rgbkb_Effect.ToString();
				}
				PropertyInfo property = this.vm.GetType().GetProperty(text3);
				if (property != null)
				{
					text2 = property.GetValue(this.vm).ToString();
				}
				this.effectDic.Add(text, text2);
			}
		}

		// Token: 0x06001CB6 RID: 7350 RVA: 0x0007BEE4 File Offset: 0x0007A0E4
		private void Effect_Checked(object sender, RoutedEventArgs e)
		{
			if (!this.isFromUser)
			{
				return;
			}
			RadioButton radioButton = sender as RadioButton;
			if (radioButton != null)
			{
				this.singleZoneKeyboard.effect = radioButton.Name;
				this.selectedEffect = radioButton.Name;
				this.CurrentEffectTxt.Text = this.effectDic[this.selectedEffect];
				this.ChangeEffectColorCount(this.selectedEffect.ToLowerInvariant());
				this.setEffectFinally("Effect Change");
			}
		}

		// Token: 0x06001CB7 RID: 7351 RVA: 0x0007BF5F File Offset: 0x0007A15F
		private void ChangeBackground(string effectName)
		{
		}

		// Token: 0x06001CB8 RID: 7352 RVA: 0x0007BF64 File Offset: 0x0007A164
		private void Restore_Click(object sender, RoutedEventArgs e)
		{
			this.SetDefault(false);
			this.InitUISetting();
			RGB_S rgb_S = this.singleZoneKeyboard.color.ColorBuffer[0];
			this.RainbowColorPicker.SetSelector(rgb_S.R_position);
			this.WhiteColorPicker.SetStartColor(rgb_S.SolidColorEnd.ToColor());
			this.WhiteColorPicker.SetSelectorByPercent(0x64);
			this.BlackColorPicker.SetStartColor(rgb_S.SolidColorEnd.ToColor());
			this.BlackColorPicker.SetSelectorByPercent(0x64);
			TextBlock colorRgbText = this.ColorRgbText;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<int>(rgb_S.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<int>(rgb_S.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<int>(rgb_S.B, "X2");
			colorRgbText.Text = defaultInterpolatedStringHandler.ToStringAndClear();
			this.setEffectFinally("Default");
		}

		// Token: 0x06001CB9 RID: 7353 RVA: 0x0007C044 File Offset: 0x0007A244
		private void ColorSelectClear()
		{
			(this.Mono_33.Children[1] as Border).BorderBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
		}

		// Token: 0x06001CBA RID: 7354 RVA: 0x0007C070 File Offset: 0x0007A270
		private void Grid_PointerPressed(object sender, PointerRoutedEventArgs e)
		{
			Grid grid = sender as Grid;
			COLOR_CELL color_CELL = DefaultColorRange.m_color_cell.SingleOrDefault<COLOR_CELL>((COLOR_CELL n) => (ulong)n.Index == (ulong)((long)Convert.ToInt32(grid.Name.Split('_', StringSplitOptions.None).Last<string>())));
			if (color_CELL == null)
			{
				color_CELL = DefaultColorRange.m_color_cell[0];
			}
			this.ManaSelectColor.Fill = new SolidColorBrush(Color.FromArgb(byte.MaxValue, color_CELL.R, color_CELL.G, color_CELL.B));
			this.setEffectFinally("ManualColorIndexSelected");
		}

		// Token: 0x06001CBB RID: 7355 RVA: 0x0007C0EC File Offset: 0x0007A2EC
		private void Grid_PointerExited(object sender, PointerRoutedEventArgs e)
		{
		}

		// Token: 0x06001CBC RID: 7356 RVA: 0x0007C0EE File Offset: 0x0007A2EE
		private void Grid_PointerEntered(object sender, PointerRoutedEventArgs e)
		{
		}

		// Token: 0x06001CBD RID: 7357 RVA: 0x0007C0F0 File Offset: 0x0007A2F0
		private void ManualColorSelectClear()
		{
			foreach (UIElement uielement in this.ManualIndexPanel.Children)
			{
				StackPanel stackPanel = uielement as StackPanel;
				Rectangle rectangle = stackPanel.Children[0] as Rectangle;
				UIElement uielement2 = stackPanel.Children[1] as Canvas;
				if (rectangle.Width == 40.0)
				{
					AnimationHelper.CreateCollapseStoryboard(stackPanel, rectangle).Begin();
				}
				uielement2.Visibility = Visibility.Collapsed;
			}
		}

		// Token: 0x06001CBE RID: 7358 RVA: 0x0007C188 File Offset: 0x0007A388
		private void ManualGrid_PointerPressed(object sender, PointerRoutedEventArgs e)
		{
			StackPanel stackPanel = sender as StackPanel;
			Rectangle rectangle = stackPanel.Children[0] as Rectangle;
			UIElement uielement = stackPanel.Children[1] as Canvas;
			this.ManualColorSelectClear();
			AnimationHelper.CreateExpandStoryboard(stackPanel, rectangle).Begin();
			uielement.Visibility = Visibility.Visible;
			this.ManualSelectedIndex = stackPanel.Name.Split("_", StringSplitOptions.None).Last<string>();
			this.ManaSelectColor = rectangle;
		}

		// Token: 0x06001CBF RID: 7359 RVA: 0x0007C1FC File Offset: 0x0007A3FC
		private void ManualGrid_PointerExited(object sender, PointerRoutedEventArgs e)
		{
			StackPanel stackPanel = sender as StackPanel;
			Rectangle rectangle = stackPanel.Children[0] as Rectangle;
			UIElement uielement = stackPanel.Children[1];
			if (this.ManualSelectedIndex != stackPanel.Name.Split("_", StringSplitOptions.None).Last<string>())
			{
				AnimationHelper.CreateCollapseStoryboard(stackPanel, rectangle).Begin();
			}
		}

		// Token: 0x06001CC0 RID: 7360 RVA: 0x0007C260 File Offset: 0x0007A460
		private void ManualGrid_PointerEntered(object sender, PointerRoutedEventArgs e)
		{
			StackPanel stackPanel = sender as StackPanel;
			Rectangle rectangle = stackPanel.Children[0] as Rectangle;
			UIElement uielement = stackPanel.Children[1];
			AnimationHelper.CreateExpandStoryboard(stackPanel, rectangle).Begin();
		}

		// Token: 0x06001CC1 RID: 7361 RVA: 0x0007C29D File Offset: 0x0007A49D
		private void ManualSlider_PointerCaptureLost(object sender, RoutedEventArgs e)
		{
			this.setEffectFinally("ManualChanged");
		}

		// Token: 0x06001CC2 RID: 7362 RVA: 0x0007C2AA File Offset: 0x0007A4AA
		private void LightingSlider_PointerCaptureLost(object sender, RoutedEventArgs e)
		{
			this.SetLight();
		}

		// Token: 0x06001CC3 RID: 7363 RVA: 0x0007C2B4 File Offset: 0x0007A4B4
		private void SetLight()
		{
			if (this.singleZoneKeyboard == null)
			{
				this.singleZoneKeyboard = new MyKeyBoard();
				this.singleZoneKeyboard.mode = RGBKB_Mode.Lighting.ToString();
			}
			this.singleZoneKeyboard.light = Convert.ToInt32(this.LightSlider.CurrentValue).ToString();
			this.singleZoneKeyboard.function = MyKeyBoardCmd.SetLightingLevel;
			ApplicationData.Current.LocalSettings.Values[this.singleZoneSaveString] = Json.Stringify(this.singleZoneKeyboard);
			TopicSendToServerQueue.SendTopicToServer(new TopicSendInfo("Keyboard/Ctrl", this.singleZoneKeyboard, false, null));
		}

		// Token: 0x06001CC4 RID: 7364 RVA: 0x0007C360 File Offset: 0x0007A560
		private void SetColorPicker(Color color)
		{
			byte b = (byte)Convert.ToInt32(0xFF);
			byte b2 = (byte)Convert.ToInt32(0x96);
			byte b3 = (byte)Convert.ToInt32(0x96);
			byte b4 = (byte)Convert.ToInt32(0x96);
			this.WhiteColorPicker.SetStartColor(color);
			this.WhiteColorPicker.SetEndColor(Color.FromArgb(b, b2, b3, b4));
			this.BlackColorPicker.SetStartColor(color);
			this.BlackColorPicker.SetEndColor(Colors.Black);
			this.WhiteColorPicker.SetSelector(-1);
			this.BlackColorPicker.SetSelector(-1);
			this.monoColor.Fill = new SolidColorBrush(color);
			TextBlock colorRgbText = this.ColorRgbText;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.B, "X2");
			colorRgbText.Text = defaultInterpolatedStringHandler.ToStringAndClear();
			this.singleZoneKeyboard.color.ColorBuffer[0].R = (int)color.R;
			this.singleZoneKeyboard.color.ColorBuffer[0].G = (int)color.G;
			this.singleZoneKeyboard.color.ColorBuffer[0].B = (int)color.B;
			RGB_S rgb_S = this.singleZoneKeyboard.color.ColorBuffer[0];
			defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.B, "X2");
			rgb_S.SolidColorEnd = defaultInterpolatedStringHandler.ToStringAndClear();
			this.singleZoneKeyboard.color.ColorBuffer[0].W_position = 0x64;
			this.singleZoneKeyboard.color.ColorBuffer[0].B_position = 0x64;
		}

		// Token: 0x06001CC5 RID: 7365 RVA: 0x0007C544 File Offset: 0x0007A744
		private void SetColorPicker(RGB_S RGB_Color)
		{
			byte b = (byte)Convert.ToInt32(0xFF);
			byte b2 = (byte)Convert.ToInt32(0x96);
			byte b3 = (byte)Convert.ToInt32(0x96);
			byte b4 = (byte)Convert.ToInt32(0x96);
			int num = Convert.ToInt32(RGB_Color.R_position);
			int num2 = Convert.ToInt32(RGB_Color.W_position);
			int num3 = Convert.ToInt32(RGB_Color.B_position);
			this.RainbowColorPicker.SetSelector(num);
			Color color;
			if (string.IsNullOrEmpty(RGB_Color.SolidColorEnd))
			{
				color = this.RainbowColorPicker.GetCurrentColor();
			}
			else
			{
				color = RGB_Color.SolidColorEnd.ToColor();
			}
			Color color2 = Color.FromArgb(byte.MaxValue, (byte)RGB_Color.R, (byte)RGB_Color.G, (byte)RGB_Color.B);
			this.WhiteColorPicker.SetStartColor(color);
			this.WhiteColorPicker.SetEndColor(Color.FromArgb(b, b2, b3, b4));
			this.BlackColorPicker.SetStartColor(color);
			this.BlackColorPicker.SetEndColor(Colors.Black);
			this.WhiteColorPicker.SetSelectorByPercent(num2);
			this.BlackColorPicker.SetSelectorByPercent(num3);
			this.monoColor.Fill = new SolidColorBrush(color2);
			TextBlock colorRgbText = this.ColorRgbText;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<int>(RGB_Color.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<int>(RGB_Color.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<int>(RGB_Color.B, "X2");
			colorRgbText.Text = defaultInterpolatedStringHandler.ToStringAndClear();
		}

		// Token: 0x06001CC6 RID: 7366 RVA: 0x0007C6BC File Offset: 0x0007A8BC
		private void RainbowColorPickerChange(object sender, EventArgs e)
		{
			if (this.colorselectFrequcy_lock)
			{
				this.colorselectFrequcy_lock = false;
				this.SetColorPicker((Color)sender);
				this.singleZoneKeyboard.color.ColorBuffer[0].R_position = this.RainbowColorPicker.xPosition;
				this.setEffectFinally("ColorPicker");
				Task.Run(delegate
				{
					Thread.Sleep(this.colorselectFrequcy);
					this.colorselectFrequcy_lock = true;
				});
			}
		}

		// Token: 0x06001CC7 RID: 7367 RVA: 0x0007C724 File Offset: 0x0007A924
		private void RectangleClear_PointerPressed(object sender, PointerRoutedEventArgs e)
		{
			if (sender is Rectangle)
			{
				Color color = ((SolidColorBrush)((Rectangle)sender).Fill).Color;
				this.SetColorPicker(color);
				int positionFromRgb = this.RainbowColorPicker.GetPositionFromRgb(color.R, color.G, color.B);
				this.RainbowColorPicker.SetSelector(positionFromRgb);
				this.singleZoneKeyboard.color.ColorBuffer[0].R_position = positionFromRgb;
				this.setEffectFinally("MonoCustomer Change");
			}
		}

		// Token: 0x06001CC8 RID: 7368 RVA: 0x0007C7A8 File Offset: 0x0007A9A8
		private void BrightnessChange(object sender, EventArgs e)
		{
			Color color = (Color)sender;
			this.selectedColorRect.Fill = new SolidColorBrush(color);
			TextBlock colorRgbText = this.ColorRgbText;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.B, "X2");
			colorRgbText.Text = defaultInterpolatedStringHandler.ToStringAndClear();
			this.singleZoneKeyboard.color.ColorBuffer[0].R = (int)color.R;
			this.singleZoneKeyboard.color.ColorBuffer[0].G = (int)color.G;
			this.singleZoneKeyboard.color.ColorBuffer[0].B = (int)color.B;
			this.singleZoneKeyboard.color.ColorBuffer[0].W_position = this.WhiteColorPicker.percentValue;
			this.singleZoneKeyboard.color.ColorBuffer[0].B_position = this.BlackColorPicker.percentValue;
		}

		// Token: 0x06001CC9 RID: 7369 RVA: 0x0007C8BF File Offset: 0x0007AABF
		private void ColorPickerLostCapture(object sender, EventArgs e)
		{
			this.setEffectFinally("Brightness");
		}

		// Token: 0x06001CCA RID: 7370 RVA: 0x0007C8CC File Offset: 0x0007AACC
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public void InitializeComponent()
		{
			if (this._contentLoaded)
			{
				return;
			}
			this._contentLoaded = true;
			Uri uri = new Uri("ms-appx:///Pages/Lighting/KeyBoard/SingleZoneKeyboardView.xaml");
			Application.LoadComponent(this, uri, ComponentResourceLocation.Application);
		}

		// Token: 0x06001CCB RID: 7371 RVA: 0x0007C8FC File Offset: 0x0007AAFC
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public void Connect(int connectionId, object target)
		{
			switch (connectionId)
			{
			case 1:
				target.As<Page>().Loaded += this.Page_Loaded;
				break;
			case 2:
				this.ScrollTrans = target.As<TranslateTransform>();
				break;
			case 4:
				this.BlurGrid_Down = target.As<Grid>();
				break;
			case 6:
				this.SeparatorLine = target.As<Rectangle>();
				break;
			case 7:
				this.ColorSelector = target.As<Grid>();
				break;
			case 8:
				this.ColorSelectorGrid = target.As<StackPanel>();
				break;
			case 9:
				this.RestoreBtn = target.As<Button>();
				this.RestoreBtn.Click += this.Restore_Click;
				break;
			case 0xA:
				this.MonoPanel = target.As<StackPanel>();
				break;
			case 0xB:
				this.ManualIndexGrid = target.As<StackPanel>();
				break;
			case 0xC:
				this.ColorPickerPane = target.As<StackPanel>();
				break;
			case 0xD:
				this.Default32Colors = target.As<WrapPanel>();
				break;
			case 0xE:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_PointerPressed;
				break;
			case 0xF:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_PointerPressed;
				break;
			case 0x10:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_PointerPressed;
				break;
			case 0x11:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_PointerPressed;
				break;
			case 0x12:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_PointerPressed;
				break;
			case 0x13:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_PointerPressed;
				break;
			case 0x14:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_PointerPressed;
				break;
			case 0x16:
				this.RainbowColorPicker = target.As<RainbowColorPicker>();
				break;
			case 0x18:
				this.WhiteColorPicker = target.As<SolidColorPicker>();
				break;
			case 0x19:
				this.BlackColorPicker = target.As<SolidColorPicker>();
				break;
			case 0x1A:
				this.ColorRgbText = target.As<TextBlock>();
				break;
			case 0x1B:
				this.ColorChangeTxt = target.As<TextBlock>();
				break;
			case 0x1C:
				this.ManualIndexPanel = target.As<StackPanel>();
				break;
			case 0x1D:
				this.M_1 = target.As<StackPanel>();
				this.M_1.PointerPressed += this.ManualGrid_PointerPressed;
				this.M_1.PointerExited += this.ManualGrid_PointerExited;
				this.M_1.PointerEntered += this.ManualGrid_PointerEntered;
				break;
			case 0x1E:
				this.M_2 = target.As<StackPanel>();
				this.M_2.PointerPressed += this.ManualGrid_PointerPressed;
				this.M_2.PointerExited += this.ManualGrid_PointerExited;
				this.M_2.PointerEntered += this.ManualGrid_PointerEntered;
				break;
			case 0x1F:
				this.M_3 = target.As<StackPanel>();
				this.M_3.PointerPressed += this.ManualGrid_PointerPressed;
				this.M_3.PointerExited += this.ManualGrid_PointerExited;
				this.M_3.PointerEntered += this.ManualGrid_PointerEntered;
				break;
			case 0x20:
				this.M_4 = target.As<StackPanel>();
				this.M_4.PointerPressed += this.ManualGrid_PointerPressed;
				this.M_4.PointerExited += this.ManualGrid_PointerExited;
				this.M_4.PointerEntered += this.ManualGrid_PointerEntered;
				break;
			case 0x21:
				this.M_5 = target.As<StackPanel>();
				this.M_5.PointerPressed += this.ManualGrid_PointerPressed;
				this.M_5.PointerExited += this.ManualGrid_PointerExited;
				this.M_5.PointerEntered += this.ManualGrid_PointerEntered;
				break;
			case 0x22:
				this.M_6 = target.As<StackPanel>();
				this.M_6.PointerPressed += this.ManualGrid_PointerPressed;
				this.M_6.PointerExited += this.ManualGrid_PointerExited;
				this.M_6.PointerEntered += this.ManualGrid_PointerEntered;
				break;
			case 0x23:
				this.MColor_First = target.As<Rectangle>();
				break;
			case 0x24:
				this.Mono_33 = target.As<StackPanel>();
				break;
			case 0x25:
				this.SingleColorTxt = target.As<TextBlock>();
				break;
			case 0x26:
				this.monoColor = target.As<Rectangle>();
				break;
			case 0x28:
				this.ManualSliderGrid = target.As<StackPanel>();
				break;
			case 0x2A:
				this.LightSlider = target.As<LightingSlider>();
				this.LightSlider.PointerCaptureLost += this.LightingSlider_PointerCaptureLost;
				break;
			case 0x2B:
				this.ManualIndexSlider = target.As<StackPanel>();
				break;
			case 0x2D:
				this.ManualSlider = target.As<LightingSlider>();
				this.ManualSlider.PointerCaptureLost += this.ManualSlider_PointerCaptureLost;
				break;
			case 0x31:
				this.BlurGrid = target.As<Grid>();
				break;
			case 0x32:
				this.UpLayer = target.As<Image>();
				break;
			case 0x34:
				this.EffectBtnsPane = target.As<WrapPanel>();
				break;
			case 0x35:
				this.Single = target.As<RadioButton>();
				this.Single.Checked += this.Effect_Checked;
				break;
			case 0x36:
				this.Rainbow = target.As<RadioButton>();
				this.Rainbow.Checked += this.Effect_Checked;
				break;
			case 0x37:
				this.Manual = target.As<RadioButton>();
				this.Manual.Checked += this.Effect_Checked;
				break;
			case 0x39:
				this.CurrentEffectTxt = target.As<TextBlock>();
				break;
			case 0x3A:
				this.TitleImageScaleTrans = target.As<ScaleTransform>();
				break;
			case 0x3B:
				this.PowerImg = target.As<Image>();
				break;
			case 0x3C:
				this.TitleImageRotateTrans = target.As<RotateTransform>();
				break;
			case 0x3D:
				this.TitleImageTrans = target.As<TranslateTransform>();
				break;
			case 0x3E:
				this.Title = target.As<TextBlock>();
				break;
			case 0x3F:
				this.TitleScaleTrans = target.As<ScaleTransform>();
				break;
			case 0x40:
				this.TitleTrans = target.As<TranslateTransform>();
				break;
			}
			this._contentLoaded = true;
		}

		// Token: 0x06001CCC RID: 7372 RVA: 0x0007CFF4 File Offset: 0x0007B1F4
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public IComponentConnector GetBindingConnector(int connectionId, object target)
		{
			IComponentConnector componentConnector = null;
			if (connectionId == 1)
			{
				FrameworkElement frameworkElement = (Page)target;
				SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings singleZoneKeyboardView_obj1_Bindings = new SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings();
				componentConnector = singleZoneKeyboardView_obj1_Bindings;
				singleZoneKeyboardView_obj1_Bindings.SetDataRoot(this);
				singleZoneKeyboardView_obj1_Bindings.SetConverterLookupRoot(this);
				this.Bindings = singleZoneKeyboardView_obj1_Bindings;
				frameworkElement.Loading += singleZoneKeyboardView_obj1_Bindings.Loading;
			}
			return componentConnector;
		}

		// Token: 0x04000D16 RID: 3350
		private LightViewModel vm;

		// Token: 0x04000D17 RID: 3351
		private MyKeyBoard singleZoneKeyboard;

		// Token: 0x04000D18 RID: 3352
		internal const byte EFFECT_STATIC = 1;

		// Token: 0x04000D19 RID: 3353
		internal const byte EFFECT_BREATHING = 2;

		// Token: 0x04000D1A RID: 3354
		internal const byte EFFECT_RAINBOW = 3;

		// Token: 0x04000D1B RID: 3355
		internal const byte EFFECT_MANUAL = 0x40;

		// Token: 0x04000D1C RID: 3356
		private string className = MethodBase.GetCurrentMethod().DeclaringType.Name;

		// Token: 0x04000D1D RID: 3357
		private string selectedEffect;

		// Token: 0x04000D1E RID: 3358
		private string SingleColorSelectedIndex = "Mono_33";

		// Token: 0x04000D1F RID: 3359
		private string ManualSelectedIndex = "0";

		// Token: 0x04000D20 RID: 3360
		private Rectangle selectedColorRect;

		// Token: 0x04000D21 RID: 3361
		private Rectangle ManaSelectColor;

		// Token: 0x04000D22 RID: 3362
		private string singleZoneSaveString = "SingleKeyboardSave";

		// Token: 0x04000D23 RID: 3363
		private const string ImagePath = "ms-appx:///Assets/Image/effect/";

		// Token: 0x04000D24 RID: 3364
		private InitCustomEffect customEffect = new InitCustomEffect();

		// Token: 0x04000D25 RID: 3365
		private List<CustomEffectSwitch> effects = new List<CustomEffectSwitch>();

		// Token: 0x04000D26 RID: 3366
		private bool m_bFirstInKeyboardpage = true;

		// Token: 0x04000D27 RID: 3367
		private bool focusFlag;

		// Token: 0x04000D28 RID: 3368
		private List<RGBKB_Effect> effectlist = new List<RGBKB_Effect>
		{
			RGBKB_Effect.Single,
			RGBKB_Effect.Rainbow,
			RGBKB_Effect.Manual
		};

		// Token: 0x04000D29 RID: 3369
		private Dictionary<string, string> effectDic = new Dictionary<string, string>();

		// Token: 0x04000D2A RID: 3370
		private bool isFromUser;

		// Token: 0x04000D2B RID: 3371
		private bool colorselectFrequcy_lock = true;

		// Token: 0x04000D2C RID: 3372
		private int colorselectFrequcy = 0x64;

		// Token: 0x04000D2D RID: 3373
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TranslateTransform ScrollTrans;

		// Token: 0x04000D2E RID: 3374
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid BlurGrid_Down;

		// Token: 0x04000D2F RID: 3375
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Rectangle SeparatorLine;

		// Token: 0x04000D30 RID: 3376
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid ColorSelector;

		// Token: 0x04000D31 RID: 3377
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ColorSelectorGrid;

		// Token: 0x04000D32 RID: 3378
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Button RestoreBtn;

		// Token: 0x04000D33 RID: 3379
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel MonoPanel;

		// Token: 0x04000D34 RID: 3380
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ManualIndexGrid;

		// Token: 0x04000D35 RID: 3381
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ColorPickerPane;

		// Token: 0x04000D36 RID: 3382
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private WrapPanel Default32Colors;

		// Token: 0x04000D37 RID: 3383
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private RainbowColorPicker RainbowColorPicker;

		// Token: 0x04000D38 RID: 3384
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private SolidColorPicker WhiteColorPicker;

		// Token: 0x04000D39 RID: 3385
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private SolidColorPicker BlackColorPicker;

		// Token: 0x04000D3A RID: 3386
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock ColorRgbText;

		// Token: 0x04000D3B RID: 3387
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock ColorChangeTxt;

		// Token: 0x04000D3C RID: 3388
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ManualIndexPanel;

		// Token: 0x04000D3D RID: 3389
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel M_1;

		// Token: 0x04000D3E RID: 3390
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel M_2;

		// Token: 0x04000D3F RID: 3391
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel M_3;

		// Token: 0x04000D40 RID: 3392
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel M_4;

		// Token: 0x04000D41 RID: 3393
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel M_5;

		// Token: 0x04000D42 RID: 3394
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel M_6;

		// Token: 0x04000D43 RID: 3395
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Rectangle MColor_First;

		// Token: 0x04000D44 RID: 3396
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel Mono_33;

		// Token: 0x04000D45 RID: 3397
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock SingleColorTxt;

		// Token: 0x04000D46 RID: 3398
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Rectangle monoColor;

		// Token: 0x04000D47 RID: 3399
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ManualSliderGrid;

		// Token: 0x04000D48 RID: 3400
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private LightingSlider LightSlider;

		// Token: 0x04000D49 RID: 3401
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ManualIndexSlider;

		// Token: 0x04000D4A RID: 3402
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private LightingSlider ManualSlider;

		// Token: 0x04000D4B RID: 3403
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid BlurGrid;

		// Token: 0x04000D4C RID: 3404
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Image UpLayer;

		// Token: 0x04000D4D RID: 3405
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private WrapPanel EffectBtnsPane;

		// Token: 0x04000D4E RID: 3406
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private RadioButton Single;

		// Token: 0x04000D4F RID: 3407
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private RadioButton Rainbow;

		// Token: 0x04000D50 RID: 3408
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private RadioButton Manual;

		// Token: 0x04000D51 RID: 3409
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock CurrentEffectTxt;

		// Token: 0x04000D52 RID: 3410
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private ScaleTransform TitleImageScaleTrans;

		// Token: 0x04000D53 RID: 3411
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Image PowerImg;

		// Token: 0x04000D54 RID: 3412
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private RotateTransform TitleImageRotateTrans;

		// Token: 0x04000D55 RID: 3413
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TranslateTransform TitleImageTrans;

		// Token: 0x04000D56 RID: 3414
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock Title;

		// Token: 0x04000D57 RID: 3415
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private ScaleTransform TitleScaleTrans;

		// Token: 0x04000D58 RID: 3416
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TranslateTransform TitleTrans;

		// Token: 0x04000D59 RID: 3417
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private bool _contentLoaded;

		// Token: 0x04000D5A RID: 3418
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private SingleZoneKeyboardView.ISingleZoneKeyboardView_Bindings Bindings;

		// Token: 0x020003A3 RID: 931
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private interface ISingleZoneKeyboardView_Bindings
		{
			// Token: 0x060030B3 RID: 12467
			void Initialize();

			// Token: 0x060030B4 RID: 12468
			void Update();

			// Token: 0x060030B5 RID: 12469
			void StopTracking();

			// Token: 0x060030B6 RID: 12470
			void DisconnectUnloadedObject(int connectionId);
		}

		// Token: 0x020003A4 RID: 932
		private interface ISingleZoneKeyboardView_BindingsScopeConnector
		{
			// Token: 0x1700087F RID: 2175
			// (get) Token: 0x060030B7 RID: 12471
			// (set) Token: 0x060030B8 RID: 12472
			WeakReference Parent { get; set; }

			// Token: 0x060030B9 RID: 12473
			bool ContainsElement(int connectionId);

			// Token: 0x060030BA RID: 12474
			void RegisterForElementConnection(int connectionId, IComponentConnector connector);
		}

		// Token: 0x020003A5 RID: 933
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		private static class XamlBindingSetters
		{
			// Token: 0x060030BB RID: 12475 RVA: 0x000DA9D2 File Offset: 0x000D8BD2
			public static void Set_Microsoft_UI_Xaml_Controls_RowDefinition_Height(RowDefinition obj, GridLength value)
			{
				obj.Height = value;
			}

			// Token: 0x060030BC RID: 12476 RVA: 0x000DA9DB File Offset: 0x000D8BDB
			public static void Set_Microsoft_UI_Xaml_Controls_ToggleSwitch_IsOn(ToggleSwitch obj, bool value)
			{
				obj.IsOn = value;
			}

			// Token: 0x060030BD RID: 12477 RVA: 0x000DA9E4 File Offset: 0x000D8BE4
			public static void Set_Microsoft_UI_Xaml_UIElement_Visibility(UIElement obj, Visibility value)
			{
				obj.Visibility = value;
			}

			// Token: 0x060030BE RID: 12478 RVA: 0x000DA9ED File Offset: 0x000D8BED
			public static void Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(ContentControl obj, object value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = XamlBindingHelper.ConvertValue(typeof(object), targetNullValue);
				}
				obj.Content = value;
			}

			// Token: 0x060030BF RID: 12479 RVA: 0x000DAA0E File Offset: 0x000D8C0E
			public static void Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(TextBlock obj, string value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = targetNullValue;
				}
				obj.Text = value ?? string.Empty;
			}
		}

		// Token: 0x020003A6 RID: 934
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		[WinRTRuntimeClassName("Microsoft.UI.Xaml.Markup.IComponentConnector")]
		[WinRTExposedType(typeof(CCUWinUI_Controls_TurboSubModePicker_TurboSubModePicker_obj1_BindingsWinRTTypeDetails))]
		private class SingleZoneKeyboardView_obj1_Bindings : IComponentConnector, SingleZoneKeyboardView.ISingleZoneKeyboardView_Bindings
		{
			// Token: 0x060030C0 RID: 12480 RVA: 0x000DAA29 File Offset: 0x000D8C29
			public SingleZoneKeyboardView_obj1_Bindings()
			{
				this.bindingsTracking = new SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings.SingleZoneKeyboardView_obj1_BindingsTracking(this);
			}

			// Token: 0x060030C1 RID: 12481 RVA: 0x000DAA40 File Offset: 0x000D8C40
			public void Connect(int connectionId, object target)
			{
				if (connectionId <= 9)
				{
					if (connectionId == 3)
					{
						this.obj3 = target.As<RowDefinition>();
						return;
					}
					if (connectionId == 5)
					{
						this.obj5 = target.As<Grid>();
						return;
					}
					if (connectionId != 9)
					{
						return;
					}
					this.obj9 = target.As<Button>();
					return;
				}
				else if (connectionId <= 0x17)
				{
					if (connectionId == 0x15)
					{
						this.obj21 = target.As<TextBlock>();
						return;
					}
					if (connectionId != 0x17)
					{
						return;
					}
					this.obj23 = target.As<StackPanel>();
					return;
				}
				else
				{
					if (connectionId != 0x1B)
					{
						switch (connectionId)
						{
						case 0x25:
							this.obj37 = target.As<TextBlock>();
							return;
						case 0x26:
						case 0x28:
						case 0x2A:
						case 0x2B:
						case 0x2D:
						case 0x31:
						case 0x32:
						case 0x39:
						case 0x3A:
						case 0x3B:
						case 0x3C:
						case 0x3D:
							break;
						case 0x27:
							this.obj39 = target.As<StackPanel>();
							return;
						case 0x29:
							this.obj41 = target.As<TextBlock>();
							return;
						case 0x2C:
							this.obj44 = target.As<TextBlock>();
							return;
						case 0x2E:
							this.obj46 = target.As<TextBlock>();
							return;
						case 0x2F:
							this.obj47 = target.As<TextBlock>();
							return;
						case 0x30:
							this.obj48 = target.As<ToggleSwitch>();
							this.bindingsTracking.RegisterTwoWayListener_48(this.obj48);
							return;
						case 0x33:
							this.obj51 = target.As<Rectangle>();
							return;
						case 0x34:
							this.obj52 = target.As<WrapPanel>();
							return;
						case 0x35:
							this.obj53 = target.As<RadioButton>();
							return;
						case 0x36:
							this.obj54 = target.As<RadioButton>();
							return;
						case 0x37:
							this.obj55 = target.As<RadioButton>();
							return;
						case 0x38:
							this.obj56 = target.As<StackPanel>();
							return;
						case 0x3E:
							this.obj62 = target.As<TextBlock>();
							break;
						default:
							return;
						}
						return;
					}
					this.obj27 = target.As<TextBlock>();
					return;
				}
			}

			// Token: 0x060030C2 RID: 12482 RVA: 0x000DAC0D File Offset: 0x000D8E0D
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			public IComponentConnector GetBindingConnector(int connectionId, object target)
			{
				return null;
			}

			// Token: 0x060030C3 RID: 12483 RVA: 0x000DAC10 File Offset: 0x000D8E10
			public void Initialize()
			{
				if (!this.initialized)
				{
					this.Update();
				}
			}

			// Token: 0x060030C4 RID: 12484 RVA: 0x000DAC20 File Offset: 0x000D8E20
			public void Update()
			{
				this.Update_(this.dataRoot, int.MinValue);
				this.initialized = true;
			}

			// Token: 0x060030C5 RID: 12485 RVA: 0x000DAC3A File Offset: 0x000D8E3A
			public void StopTracking()
			{
				this.bindingsTracking.ReleaseAllListeners();
				this.initialized = false;
			}

			// Token: 0x060030C6 RID: 12486 RVA: 0x000DAC4E File Offset: 0x000D8E4E
			public void DisconnectUnloadedObject(int connectionId)
			{
				throw new ArgumentException("No unloadable elements to disconnect.");
			}

			// Token: 0x060030C7 RID: 12487 RVA: 0x000DAC5A File Offset: 0x000D8E5A
			public bool SetDataRoot(object newDataRoot)
			{
				this.bindingsTracking.ReleaseAllListeners();
				if (newDataRoot != null)
				{
					this.dataRoot = newDataRoot.As<SingleZoneKeyboardView>();
					return true;
				}
				return false;
			}

			// Token: 0x060030C8 RID: 12488 RVA: 0x000DAC79 File Offset: 0x000D8E79
			public void Activated(object obj, WindowActivatedEventArgs data)
			{
				this.Initialize();
			}

			// Token: 0x060030C9 RID: 12489 RVA: 0x000DAC81 File Offset: 0x000D8E81
			public void Loading(FrameworkElement src, object data)
			{
				this.Initialize();
			}

			// Token: 0x060030CA RID: 12490 RVA: 0x000DAC89 File Offset: 0x000D8E89
			public void SetConverterLookupRoot(FrameworkElement rootElement)
			{
				this.converterLookupRoot = new WeakReference<FrameworkElement>(rootElement);
			}

			// Token: 0x060030CB RID: 12491 RVA: 0x000DAC98 File Offset: 0x000D8E98
			public IValueConverter LookupConverter(string key)
			{
				if (this.localResources == null)
				{
					FrameworkElement frameworkElement;
					this.converterLookupRoot.TryGetTarget(out frameworkElement);
					this.localResources = frameworkElement.Resources;
					this.converterLookupRoot = null;
				}
				return (IValueConverter)(this.localResources.ContainsKey(key) ? this.localResources[key] : Application.Current.Resources[key]);
			}

			// Token: 0x060030CC RID: 12492 RVA: 0x000DAD05 File Offset: 0x000D8F05
			private void Update_(SingleZoneKeyboardView obj, int phase)
			{
				if (obj != null && (phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm(obj.vm, phase);
				}
			}

			// Token: 0x060030CD RID: 12493 RVA: 0x000DAD28 File Offset: 0x000D8F28
			private void Update_vm(LightViewModel obj, int phase)
			{
				this.bindingsTracking.UpdateChildListeners_vm(obj);
				if (obj != null && (phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_KEYBOARDSwitch(obj.KEYBOARDSwitch, phase);
					this.Update_vm_strDefault(obj.strDefault, phase);
					this.Update_vm_strColorReference(obj.strColorReference, phase);
					this.Update_vm_ColorPickerSupport(obj.ColorPickerSupport, phase);
					this.Update_vm_strColorChange(obj.strColorChange, phase);
					this.Update_vm_strBacklightColor(obj.strBacklightColor, phase);
					this.Update_vm_strkeyboardBrightness(obj.strkeyboardBrightness, phase);
					this.Update_vm_strSingleZoneManualIntervalInfo(obj.strSingleZoneManualIntervalInfo, phase);
					this.Update_vm_strKBLightInfo(obj.strKBLightInfo, phase);
					this.Update_vm_strKBLight(obj.strKBLight, phase);
					this.Update_vm_strSingle(obj.strSingle, phase);
					this.Update_vm_strSingleZoneEffectRainbow(obj.strSingleZoneEffectRainbow, phase);
					this.Update_vm_strSingleZoneEffectManual(obj.strSingleZoneEffectManual, phase);
				}
			}

			// Token: 0x060030CE RID: 12494 RVA: 0x000DADFC File Offset: 0x000D8FFC
			private void Update_vm_KEYBOARDSwitch(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_KEYBOARDSwitch_Cast_KEYBOARDSwitch_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_RowDefinition_Height(this.obj3, (GridLength)this.LookupConverter("BooleanToHeightConverter").Convert(obj, typeof(GridLength), null, null));
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ToggleSwitch_IsOn(this.obj48, obj);
				}
			}

			// Token: 0x060030CF RID: 12495 RVA: 0x000DAE68 File Offset: 0x000D9068
			private void Update_vm_KEYBOARDSwitch_Cast_KEYBOARDSwitch_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj5, obj);
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj39, obj);
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj51, obj);
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj52, obj);
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj56, obj);
				}
			}

			// Token: 0x060030D0 RID: 12496 RVA: 0x000DAEBA File Offset: 0x000D90BA
			private void Update_vm_strDefault(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj9, obj, null);
				}
			}

			// Token: 0x060030D1 RID: 12497 RVA: 0x000DAED2 File Offset: 0x000D90D2
			private void Update_vm_strColorReference(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj21, obj, null);
				}
			}

			// Token: 0x060030D2 RID: 12498 RVA: 0x000DAEEA File Offset: 0x000D90EA
			private void Update_vm_ColorPickerSupport(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_ColorPickerSupport_Cast_ColorPickerSupport_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x060030D3 RID: 12499 RVA: 0x000DAF03 File Offset: 0x000D9103
			private void Update_vm_ColorPickerSupport_Cast_ColorPickerSupport_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj23, obj);
				}
			}

			// Token: 0x060030D4 RID: 12500 RVA: 0x000DAF1A File Offset: 0x000D911A
			private void Update_vm_strColorChange(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj27, obj, null);
				}
			}

			// Token: 0x060030D5 RID: 12501 RVA: 0x000DAF32 File Offset: 0x000D9132
			private void Update_vm_strBacklightColor(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj37, obj, null);
				}
			}

			// Token: 0x060030D6 RID: 12502 RVA: 0x000DAF4A File Offset: 0x000D914A
			private void Update_vm_strkeyboardBrightness(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj41, obj, null);
				}
			}

			// Token: 0x060030D7 RID: 12503 RVA: 0x000DAF62 File Offset: 0x000D9162
			private void Update_vm_strSingleZoneManualIntervalInfo(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj44, obj, null);
				}
			}

			// Token: 0x060030D8 RID: 12504 RVA: 0x000DAF7A File Offset: 0x000D917A
			private void Update_vm_strKBLightInfo(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj46, obj, null);
				}
			}

			// Token: 0x060030D9 RID: 12505 RVA: 0x000DAF92 File Offset: 0x000D9192
			private void Update_vm_strKBLight(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj47, obj, null);
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj62, obj, null);
				}
			}

			// Token: 0x060030DA RID: 12506 RVA: 0x000DAFB7 File Offset: 0x000D91B7
			private void Update_vm_strSingle(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj53, obj, null);
				}
			}

			// Token: 0x060030DB RID: 12507 RVA: 0x000DAFCF File Offset: 0x000D91CF
			private void Update_vm_strSingleZoneEffectRainbow(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj54, obj, null);
				}
			}

			// Token: 0x060030DC RID: 12508 RVA: 0x000DAFE7 File Offset: 0x000D91E7
			private void Update_vm_strSingleZoneEffectManual(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					SingleZoneKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj55, obj, null);
				}
			}

			// Token: 0x060030DD RID: 12509 RVA: 0x000DAFFF File Offset: 0x000D91FF
			private void UpdateTwoWay_48_IsOn()
			{
				if (this.initialized && this.dataRoot != null && this.dataRoot.vm != null)
				{
					this.dataRoot.vm.KEYBOARDSwitch = this.obj48.IsOn;
				}
			}

			// Token: 0x04001E37 RID: 7735
			private SingleZoneKeyboardView dataRoot;

			// Token: 0x04001E38 RID: 7736
			private bool initialized;

			// Token: 0x04001E39 RID: 7737
			private const int NOT_PHASED = -0x80000000;

			// Token: 0x04001E3A RID: 7738
			private const int DATA_CHANGED = 0x40000000;

			// Token: 0x04001E3B RID: 7739
			private ResourceDictionary localResources;

			// Token: 0x04001E3C RID: 7740
			private WeakReference<FrameworkElement> converterLookupRoot;

			// Token: 0x04001E3D RID: 7741
			private RowDefinition obj3;

			// Token: 0x04001E3E RID: 7742
			private Grid obj5;

			// Token: 0x04001E3F RID: 7743
			private Button obj9;

			// Token: 0x04001E40 RID: 7744
			private TextBlock obj21;

			// Token: 0x04001E41 RID: 7745
			private StackPanel obj23;

			// Token: 0x04001E42 RID: 7746
			private TextBlock obj27;

			// Token: 0x04001E43 RID: 7747
			private TextBlock obj37;

			// Token: 0x04001E44 RID: 7748
			private StackPanel obj39;

			// Token: 0x04001E45 RID: 7749
			private TextBlock obj41;

			// Token: 0x04001E46 RID: 7750
			private TextBlock obj44;

			// Token: 0x04001E47 RID: 7751
			private TextBlock obj46;

			// Token: 0x04001E48 RID: 7752
			private TextBlock obj47;

			// Token: 0x04001E49 RID: 7753
			private ToggleSwitch obj48;

			// Token: 0x04001E4A RID: 7754
			private Rectangle obj51;

			// Token: 0x04001E4B RID: 7755
			private WrapPanel obj52;

			// Token: 0x04001E4C RID: 7756
			private RadioButton obj53;

			// Token: 0x04001E4D RID: 7757
			private RadioButton obj54;

			// Token: 0x04001E4E RID: 7758
			private RadioButton obj55;

			// Token: 0x04001E4F RID: 7759
			private StackPanel obj56;

			// Token: 0x04001E50 RID: 7760
			private TextBlock obj62;

			// Token: 0x04001E51 RID: 7761
			private SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings.SingleZoneKeyboardView_obj1_BindingsTracking bindingsTracking;

			// Token: 0x020004A5 RID: 1189
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			private class SingleZoneKeyboardView_obj1_BindingsTracking
			{
				// Token: 0x060036FE RID: 14078 RVA: 0x00108F35 File Offset: 0x00107135
				public SingleZoneKeyboardView_obj1_BindingsTracking(SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings obj)
				{
					this.weakRefToBindingObj = new WeakReference<SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings>(obj);
				}

				// Token: 0x060036FF RID: 14079 RVA: 0x00108F4C File Offset: 0x0010714C
				public SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings TryGetBindingObject()
				{
					SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings singleZoneKeyboardView_obj1_Bindings = null;
					if (this.weakRefToBindingObj != null)
					{
						this.weakRefToBindingObj.TryGetTarget(out singleZoneKeyboardView_obj1_Bindings);
						if (singleZoneKeyboardView_obj1_Bindings == null)
						{
							this.weakRefToBindingObj = null;
							this.ReleaseAllListeners();
						}
					}
					return singleZoneKeyboardView_obj1_Bindings;
				}

				// Token: 0x06003700 RID: 14080 RVA: 0x00108F82 File Offset: 0x00107182
				public void ReleaseAllListeners()
				{
					this.UpdateChildListeners_vm(null);
				}

				// Token: 0x06003701 RID: 14081 RVA: 0x00108F8C File Offset: 0x0010718C
				public void PropertyChanged_vm(object sender, PropertyChangedEventArgs e)
				{
					SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings singleZoneKeyboardView_obj1_Bindings = this.TryGetBindingObject();
					if (singleZoneKeyboardView_obj1_Bindings != null)
					{
						string propertyName = e.PropertyName;
						LightViewModel lightViewModel = sender as LightViewModel;
						if (string.IsNullOrEmpty(propertyName))
						{
							if (lightViewModel != null)
							{
								singleZoneKeyboardView_obj1_Bindings.Update_vm_KEYBOARDSwitch(lightViewModel.KEYBOARDSwitch, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strDefault(lightViewModel.strDefault, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strColorReference(lightViewModel.strColorReference, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_ColorPickerSupport(lightViewModel.ColorPickerSupport, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strColorChange(lightViewModel.strColorChange, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strBacklightColor(lightViewModel.strBacklightColor, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strkeyboardBrightness(lightViewModel.strkeyboardBrightness, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strSingleZoneManualIntervalInfo(lightViewModel.strSingleZoneManualIntervalInfo, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strKBLightInfo(lightViewModel.strKBLightInfo, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strKBLight(lightViewModel.strKBLight, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strSingle(lightViewModel.strSingle, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strSingleZoneEffectRainbow(lightViewModel.strSingleZoneEffectRainbow, 0x40000000);
								singleZoneKeyboardView_obj1_Bindings.Update_vm_strSingleZoneEffectManual(lightViewModel.strSingleZoneEffectManual, 0x40000000);
								return;
							}
						}
						else if (propertyName != null)
						{
							int length = propertyName.Length;
							if (length <= 0x12)
							{
								if (length != 9)
								{
									if (length != 0xA)
									{
										switch (length)
										{
										case 0xE:
										{
											char c = propertyName[3];
											if (c != 'B')
											{
												if (c != 'C')
												{
													if (c != 'K')
													{
														return;
													}
													if (!(propertyName == "strKBLightInfo"))
													{
														return;
													}
													if (lightViewModel != null)
													{
														singleZoneKeyboardView_obj1_Bindings.Update_vm_strKBLightInfo(lightViewModel.strKBLightInfo, 0x40000000);
														return;
													}
												}
												else
												{
													if (!(propertyName == "strColorChange"))
													{
														return;
													}
													if (lightViewModel != null)
													{
														singleZoneKeyboardView_obj1_Bindings.Update_vm_strColorChange(lightViewModel.strColorChange, 0x40000000);
														return;
													}
												}
											}
											else
											{
												if (!(propertyName == "KEYBOARDSwitch"))
												{
													return;
												}
												if (lightViewModel != null)
												{
													singleZoneKeyboardView_obj1_Bindings.Update_vm_KEYBOARDSwitch(lightViewModel.KEYBOARDSwitch, 0x40000000);
													return;
												}
											}
											break;
										}
										case 0xF:
										case 0x10:
											break;
										case 0x11:
										{
											char c = propertyName[3];
											if (c != 'B')
											{
												if (c != 'C')
												{
													return;
												}
												if (!(propertyName == "strColorReference"))
												{
													return;
												}
												if (lightViewModel != null)
												{
													singleZoneKeyboardView_obj1_Bindings.Update_vm_strColorReference(lightViewModel.strColorReference, 0x40000000);
													return;
												}
											}
											else
											{
												if (!(propertyName == "strBacklightColor"))
												{
													return;
												}
												if (lightViewModel != null)
												{
													singleZoneKeyboardView_obj1_Bindings.Update_vm_strBacklightColor(lightViewModel.strBacklightColor, 0x40000000);
													return;
												}
											}
											break;
										}
										case 0x12:
											if (!(propertyName == "ColorPickerSupport"))
											{
												return;
											}
											if (lightViewModel != null)
											{
												singleZoneKeyboardView_obj1_Bindings.Update_vm_ColorPickerSupport(lightViewModel.ColorPickerSupport, 0x40000000);
												return;
											}
											break;
										default:
											return;
										}
									}
									else
									{
										char c = propertyName[3];
										if (c != 'D')
										{
											if (c != 'K')
											{
												return;
											}
											if (!(propertyName == "strKBLight"))
											{
												return;
											}
											if (lightViewModel != null)
											{
												singleZoneKeyboardView_obj1_Bindings.Update_vm_strKBLight(lightViewModel.strKBLight, 0x40000000);
												return;
											}
										}
										else
										{
											if (!(propertyName == "strDefault"))
											{
												return;
											}
											if (lightViewModel != null)
											{
												singleZoneKeyboardView_obj1_Bindings.Update_vm_strDefault(lightViewModel.strDefault, 0x40000000);
												return;
											}
										}
									}
								}
								else
								{
									if (!(propertyName == "strSingle"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										singleZoneKeyboardView_obj1_Bindings.Update_vm_strSingle(lightViewModel.strSingle, 0x40000000);
										return;
									}
								}
							}
							else if (length <= 0x19)
							{
								if (length != 0x15)
								{
									if (length != 0x19)
									{
										return;
									}
									if (!(propertyName == "strSingleZoneEffectManual"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										singleZoneKeyboardView_obj1_Bindings.Update_vm_strSingleZoneEffectManual(lightViewModel.strSingleZoneEffectManual, 0x40000000);
									}
								}
								else
								{
									if (!(propertyName == "strkeyboardBrightness"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										singleZoneKeyboardView_obj1_Bindings.Update_vm_strkeyboardBrightness(lightViewModel.strkeyboardBrightness, 0x40000000);
										return;
									}
								}
							}
							else if (length != 0x1A)
							{
								if (length != 0x1F)
								{
									return;
								}
								if (!(propertyName == "strSingleZoneManualIntervalInfo"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									singleZoneKeyboardView_obj1_Bindings.Update_vm_strSingleZoneManualIntervalInfo(lightViewModel.strSingleZoneManualIntervalInfo, 0x40000000);
									return;
								}
							}
							else
							{
								if (!(propertyName == "strSingleZoneEffectRainbow"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									singleZoneKeyboardView_obj1_Bindings.Update_vm_strSingleZoneEffectRainbow(lightViewModel.strSingleZoneEffectRainbow, 0x40000000);
									return;
								}
							}
						}
					}
				}

				// Token: 0x06003702 RID: 14082 RVA: 0x00109354 File Offset: 0x00107554
				public void UpdateChildListeners_vm(LightViewModel obj)
				{
					if (obj != this.cache_vm)
					{
						if (this.cache_vm != null)
						{
							((INotifyPropertyChanged)this.cache_vm).PropertyChanged -= this.PropertyChanged_vm;
							this.cache_vm = null;
						}
						if (obj != null)
						{
							this.cache_vm = obj;
							((INotifyPropertyChanged)obj).PropertyChanged += this.PropertyChanged_vm;
						}
					}
				}

				// Token: 0x06003703 RID: 14083 RVA: 0x001093AC File Offset: 0x001075AC
				public void RegisterTwoWayListener_48(ToggleSwitch sourceObject)
				{
					sourceObject.RegisterPropertyChangedCallback(ToggleSwitch.IsOnProperty, delegate(DependencyObject sender, DependencyProperty prop)
					{
						SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings singleZoneKeyboardView_obj1_Bindings = this.TryGetBindingObject();
						if (singleZoneKeyboardView_obj1_Bindings != null)
						{
							singleZoneKeyboardView_obj1_Bindings.UpdateTwoWay_48_IsOn();
						}
					});
				}

				// Token: 0x04002230 RID: 8752
				private WeakReference<SingleZoneKeyboardView.SingleZoneKeyboardView_obj1_Bindings> weakRefToBindingObj;

				// Token: 0x04002231 RID: 8753
				private LightViewModel cache_vm;
			}
		}
	}
}
