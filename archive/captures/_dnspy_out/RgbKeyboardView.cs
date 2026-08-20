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
using WinUIGallery.Config;
using WinUIGallery.Helpers;
using WinUIGallery.Models;
using WinUIGallery.ViewControls;
using WinUIGallery.ViewModels;

namespace WinUIGallery.Pages.Lighting.KeyBoard
{
	// Token: 0x02000132 RID: 306
	[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
	[WinRTExposedType(typeof(WinUIGallery_Pages_Lighting_LightBar_SmartLightbarViewWinRTTypeDetails))]
	public sealed class RgbKeyboardView : Page, IComponentConnector
	{
		// Token: 0x06001C71 RID: 7281 RVA: 0x00077954 File Offset: 0x00075B54
		public RgbKeyboardView()
		{
			this.InitializeComponent();
			this.vm = Ioc.Default.GetRequiredService<LightViewModel>();
			this.vm.IsActive = true;
			this.vm.dispatcherQueue = base.DispatcherQueue;
			base.DataContext = this.vm;
			LightViewModel lightViewModel = this.vm;
			lightViewModel.LightDataChange = (ChangedHandler)Delegate.Remove(lightViewModel.LightDataChange, new ChangedHandler(this.OnLightDataChange));
			LightViewModel lightViewModel2 = this.vm;
			lightViewModel2.LightDataChange = (ChangedHandler)Delegate.Combine(lightViewModel2.LightDataChange, new ChangedHandler(this.OnLightDataChange));
			this.rgbKeyboard = new MyKeyBoard();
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
			FourZoneRainbowColorPicker rainbowColorPicker_FourZone = this.RainbowColorPicker_FourZone;
			rainbowColorPicker_FourZone.ColorChangeEventHandler = (EventHandler)Delegate.Combine(rainbowColorPicker_FourZone.ColorChangeEventHandler, new EventHandler(this.RainbowColorPickerChange));
			this.DefaultColorList = this.customEffect.GetDefaultColor(false, 0);
			this.DefaultFourZoneColorList = this.customEffect.GetDefaultColor(false, 0);
		}

		// Token: 0x06001C72 RID: 7282 RVA: 0x00077CFC File Offset: 0x00075EFC
		private async void Page_Loaded(object sender, RoutedEventArgs e)
		{
			await Task.Delay(0xC8);
			AnimationHelper.ExecutePullDownAnimation(0x258, this.TitleTrans, this.TitleScaleTrans, this.TitleImageTrans, this.TitleImageScaleTrans, this.ScrollTrans, this.TitleImageRotateTrans);
		}

		// Token: 0x06001C73 RID: 7283 RVA: 0x00077D33 File Offset: 0x00075F33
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

		// Token: 0x06001C74 RID: 7284 RVA: 0x00077D5C File Offset: 0x00075F5C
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
								if (this.vm.Keyboard_FourZone_TypeSupport)
								{
									this.DefaultColorList = this.DefaultFourZoneColorList;
								}
								this.InitalizeFirstIn(this.vm.KeyboardBrightness);
							}
							this.BrightnessSlider.CurrentValue = this.vm.KeyboardBrightness;
							if (this.rgbKeyboard != null)
							{
								this.rgbKeyboard.light = this.vm.KeyboardBrightness.ToString();
								ApplicationData.Current.LocalSettings.Values["KeyboardSave"] = Json.Stringify(this.rgbKeyboard);
							}
						});
					}
				}
				catch
				{
				}
			}
		}

		// Token: 0x06001C75 RID: 7285 RVA: 0x00077DB8 File Offset: 0x00075FB8
		private void InitalizeFirstIn(double brightness)
		{
			this.InitializeEffectGrid();
			this.selectedColorCell = this.FirstColor;
			string text = (string)ApplicationData.Current.LocalSettings.Values["KeyboardSave"];
			if (text == null)
			{
				this.rgbKeyboard = new MyKeyBoard();
				this.rgbKeyboard.effect = this.customEffect.GetDefaultEffect();
				this.rgbKeyboard.direction = RGBKB_Direction.None.ToString();
				this.rgbKeyboard.light = (this.vm.IsAC ? this.customEffect.GetDefaultKeyboardLight() : "0");
				this.rgbKeyboard.speed = this.customEffect.GetDefaultKeyboardSpeed();
			}
			else
			{
				this.rgbKeyboard = Json.ToObject<MyKeyBoard>(text);
				this.rgbKeyboard.light = brightness.ToString();
			}
			this.InitUISetting();
			this.ColorSelectorCell_PointerPressed(this.FirstColorPane, null);
			this.SendToServer();
		}

		// Token: 0x06001C76 RID: 7286 RVA: 0x00077EB0 File Offset: 0x000760B0
		private void InitUISetting()
		{
			this.selectedEffectName = this.rgbKeyboard.effect ?? "Single";
			if (this.selectedEffectName == "colorfulwave")
			{
				this.selectedEffectName = "wave";
				this.vm.ColorfulWaveSwitch = true;
			}
			string direction = this.rgbKeyboard.direction;
			this.SetDirection(this.selectedEffectName);
			this.ChangeEffectColorCount(this.selectedEffectName.ToLowerInvariant());
			this.isFromUser = false;
			foreach (UIElement uielement in this.EffectWrapGrid.Children)
			{
				RadioButton radioButton = uielement as RadioButton;
				if (radioButton != null && radioButton.Name == this.selectedEffectName)
				{
					radioButton.IsChecked = new bool?(true);
					this.CurrentEffectTxt.Text = this.effectDic[this.selectedEffectName];
					break;
				}
			}
			this.isFromUser = true;
			bool flag = false;
			foreach (object obj in this.DirectionBtnsGv.Items)
			{
				CustomDirectionButtonInfo customDirectionButtonInfo = obj as CustomDirectionButtonInfo;
				if (customDirectionButtonInfo != null && customDirectionButtonInfo.Title == direction)
				{
					this.DirectionBtnsGv.SelectedItem = customDirectionButtonInfo;
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				this.DirectionBtnsGv.SelectedItem = this.DirectionBtnsGv.Items.FirstOrDefault<object>();
			}
			int num = 0;
			if (this.rgbKeyboard.color != null)
			{
				foreach (RGB_S rgb_S in this.rgbKeyboard.color.ColorBuffer)
				{
					byte b = Convert.ToByte(rgb_S.R);
					byte b2 = Convert.ToByte(rgb_S.G);
					byte b3 = Convert.ToByte(rgb_S.B);
					((this.ColorSelector.Children[num] as StackPanel).Children[0] as Rectangle).Fill = new SolidColorBrush(Color.FromArgb(byte.MaxValue, b, b2, b3));
					num++;
				}
			}
			else
			{
				this.rgbKeyboard.color = new color
				{
					isCircular = true,
					ColorBlocks = this.ColorSelector.Children.Count,
					ColorBuffer = new RGB_S[this.ColorSelector.Children.Count]
				};
				foreach (Color color in this.DefaultColorList)
				{
					byte b4 = Convert.ToByte(color.R);
					byte b5 = Convert.ToByte(color.G);
					byte b6 = Convert.ToByte(color.B);
					int num2;
					if (!this.vm.Keyboard_FourZone_TypeSupport)
					{
						num2 = this.RainbowColorPicker.GetPositionFromRgb(b4, b5, b6);
					}
					else
					{
						num2 = this.RainbowColorPicker_FourZone.CalculatePositionFromRgb(b4, b5, b6);
					}
					RGB_S[] colorBuffer2 = this.rgbKeyboard.color.ColorBuffer;
					int num3 = num;
					RGB_S rgb_S2 = new RGB_S();
					rgb_S2.ID = (uint)num;
					rgb_S2.R = (int)b4;
					rgb_S2.G = (int)b5;
					rgb_S2.B = (int)b6;
					DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
					defaultInterpolatedStringHandler.AppendFormatted<byte>(color.R, "X2");
					defaultInterpolatedStringHandler.AppendFormatted<byte>(color.G, "X2");
					defaultInterpolatedStringHandler.AppendFormatted<byte>(color.B, "X2");
					rgb_S2.SolidColorEnd = defaultInterpolatedStringHandler.ToStringAndClear();
					rgb_S2.R_position = num2;
					rgb_S2.W_position = 0x64;
					rgb_S2.B_position = 0x64;
					colorBuffer2[num3] = rgb_S2;
					((this.ColorSelector.Children[num] as StackPanel).Children[0] as Rectangle).Fill = new SolidColorBrush(Color.FromArgb(byte.MaxValue, b4, b5, b6));
					num++;
				}
			}
			this.BrightnessSlider.CurrentValue = (double)Convert.ToInt32(this.rgbKeyboard.light);
			this.SpeedSlider.CurrentValue = (double)Convert.ToInt32(this.rgbKeyboard.speed);
		}

		// Token: 0x06001C77 RID: 7287 RVA: 0x00078324 File Offset: 0x00076524
		private void ChangeEffectColorCount(string effect)
		{
			List<string> list = new List<string> { "single", "gaming" };
			if (this.vm.Keyboard_FourZone_TypeSupport)
			{
				this.ColorSelectorGrid.Visibility = Visibility.Visible;
				this.ColorSelectorHideOrShow(true);
				this.WelcomeBtn.Visibility = Visibility.Visible;
				this.Brightness.Visibility = Visibility.Visible;
				this.Speed.Visibility = Visibility.Visible;
				if (effect == "rainbow")
				{
					this.ColorSelectorHideOrShow(false);
					this.Speed.Visibility = Visibility.Collapsed;
					this.maxColor = 0;
				}
				else if (effect == "wave")
				{
					this.ColorSelectorHideOrShow(false);
					this.maxColor = 0;
				}
				else if (list.Contains(effect))
				{
					this.Speed.Visibility = Visibility.Collapsed;
					this.maxColor = 4;
				}
				else if (effect == "sine")
				{
					this.ColorSelectorHideOrShow(false);
					this.WelcomeBtn.Visibility = Visibility.Collapsed;
				}
				else if (effect == "interlace")
				{
					this.maxColor = 6;
				}
				else
				{
					this.maxColor = 7;
				}
				if (effect != "rainbow" && effect != "single")
				{
					this.Brightness.Visibility = Visibility.Visible;
					this.Speed.Visibility = Visibility.Visible;
				}
				if (effect != "rainbow" && effect != "sine" && effect != "wave")
				{
					this.ColorSelectorHideOrShow(true);
				}
			}
			else if (this.vm.Keyboard_MEZone_2nd_TypeSupport)
			{
				this.ColorSelectorGrid.Visibility = Visibility.Visible;
				this.ColorSelectorHideOrShow(true);
				this.Brightness.Visibility = Visibility.Visible;
				this.Speed.Visibility = Visibility.Visible;
				this.WelcomeBtn.Visibility = Visibility.Visible;
				this.SyncSameButton.Visibility = Visibility.Visible;
				this.ColorfulWave.Visibility = Visibility.Collapsed;
				if (effect == "gaming")
				{
					this.Speed.Visibility = Visibility.Collapsed;
					this.maxColor = 4;
				}
				else if (effect == "single")
				{
					this.Speed.Visibility = Visibility.Collapsed;
					this.maxColor = 1;
					this.SyncSameButton.Visibility = Visibility.Collapsed;
				}
				else if (effect == "rainbow")
				{
					this.ColorSelectorHideOrShow(false);
					this.Speed.Visibility = Visibility.Collapsed;
				}
				else if (effect == "wave")
				{
					this.ColorSelectorHideOrShow(false);
					if (this.config.settings.customizeTarget == 8)
					{
						this.ColorfulWave.Visibility = Visibility.Visible;
						if (this.vm.ColorfulWaveSwitch)
						{
							this.ColorSelectorHideOrShow(false);
						}
					}
				}
				else if (effect == "sine")
				{
					this.ColorSelectorHideOrShow(false);
					this.WelcomeBtn.Visibility = Visibility.Collapsed;
				}
				else if (effect == "interlace")
				{
					this.maxColor = 6;
				}
				else
				{
					this.maxColor = 7;
				}
			}
			if (effect == "usermode")
			{
				this.Brightness.Visibility = Visibility.Collapsed;
				this.Speed.Visibility = Visibility.Collapsed;
				this.Direction.Visibility = Visibility.Collapsed;
				this.SeparatorLine.Visibility = Visibility.Collapsed;
				this.ColorSelectorGrid.Visibility = Visibility.Collapsed;
			}
			if (this.maxColor == 1)
			{
				this.SingleColorTxt.Visibility = Visibility.Visible;
				this.ColorChangeTxt.Visibility = Visibility.Collapsed;
			}
			else
			{
				this.SingleColorTxt.Visibility = Visibility.Collapsed;
				this.ColorChangeTxt.Visibility = Visibility.Visible;
			}
			int num = 0;
			foreach (UIElement uielement in this.ColorSelector.Children)
			{
				if (uielement is StackPanel)
				{
					if (num < this.maxColor)
					{
						uielement.Visibility = Visibility.Visible;
					}
					else
					{
						uielement.Visibility = Visibility.Collapsed;
					}
					num++;
				}
			}
		}

		// Token: 0x06001C78 RID: 7288 RVA: 0x000786F0 File Offset: 0x000768F0
		private void ColorSelectorHideOrShow(bool isShow)
		{
			Visibility visibility = (isShow ? Visibility.Visible : Visibility.Collapsed);
			this.SeparatorLine.Visibility = visibility;
			this.ColorSelectorGrid.HorizontalAlignment = (isShow ? HorizontalAlignment.Center : HorizontalAlignment.Right);
			this.WelcomeBtn.Margin = (isShow ? new Thickness(0.0) : new Thickness(0.0, 0.0, 60.0, 0.0));
			this.ColorBtnPane.Visibility = visibility;
			this.ColorSelectorPane.Visibility = visibility;
		}

		// Token: 0x06001C79 RID: 7289 RVA: 0x00078784 File Offset: 0x00076984
		private List<RGB_S> GetColorList()
		{
			List<RGB_S> list = new List<RGB_S>();
			uint num = 0U;
			foreach (UIElement uielement in this.ColorSelector.Children)
			{
				Brush fill = ((uielement as StackPanel).Children[0] as Rectangle).Fill;
				if (uielement.Visibility == Visibility.Visible)
				{
					Color color = (fill as SolidColorBrush).Color;
					list.Add(new RGB_S
					{
						ID = num,
						R = (int)color.R,
						G = (int)color.G,
						B = (int)color.B
					});
					num += 1U;
				}
			}
			return list;
		}

		// Token: 0x06001C7A RID: 7290 RVA: 0x00078844 File Offset: 0x00076A44
		private void SetColorPicker(Color color)
		{
			this.WhiteColorPicker.SetStartColor(color);
			this.WhiteColorPicker.SetEndColor(color.GetMiddleToWhiteHsl());
			this.BlackColorPicker.SetStartColor(color);
			this.BlackColorPicker.SetEndColor(Colors.Black);
			this.WhiteColorPicker.SetSelector(-1);
			this.BlackColorPicker.SetSelector(-1);
			this.selectedColorCell.Fill = new SolidColorBrush(color);
			TextBlock colorRgbText = this.ColorRgbText;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.B, "X2");
			colorRgbText.Text = defaultInterpolatedStringHandler.ToStringAndClear();
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].R = (int)color.R;
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].G = (int)color.G;
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].B = (int)color.B;
			RGB_S rgb_S = this.rgbKeyboard.color.ColorBuffer[this.selectedIndex];
			defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.B, "X2");
			rgb_S.SolidColorEnd = defaultInterpolatedStringHandler.ToStringAndClear();
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].W_position = 0x64;
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].B_position = 0x64;
		}

		// Token: 0x06001C7B RID: 7291 RVA: 0x00078A14 File Offset: 0x00076C14
		private void SendToServer()
		{
			if (this.rgbKeyboard != null)
			{
				this.rgbKeyboard.mode = "Lighting";
				this.rgbKeyboard.function = MyKeyBoardCmd.SetEffectALL;
				this.vm.KeyboardBrightness = this.BrightnessSlider.CurrentValue;
				this.rgbKeyboard.light = Convert.ToInt32(this.BrightnessSlider.CurrentValue).ToString();
				this.rgbKeyboard.speed = Convert.ToInt32(this.SpeedSlider.CurrentValue).ToString();
				this.rgbKeyboard.nv_save = "0";
				this.rgbKeyboard.color.ColorBlocks = this.ColorSelector.Children.Count;
				this.rgbKeyboard.color.isCircular = true;
				this.rgbKeyboard.alphabet = "";
				TopicSendToServerQueue.SendTopicToServer(new TopicSendInfo("Keyboard/Ctrl", this.rgbKeyboard, false, null));
				ApplicationData.Current.LocalSettings.Values["KeyboardSave"] = Json.Stringify(this.rgbKeyboard);
			}
		}

		// Token: 0x06001C7C RID: 7292 RVA: 0x00078B34 File Offset: 0x00076D34
		private void InitEffectDic()
		{
			this.effectDic.Clear();
			foreach (RGBKB_Effect rgbkb_Effect in MyKeyboardTypeInfo.CreateInstance.GetEffectList())
			{
				string text = rgbkb_Effect.ToString();
				string text2 = "";
				string text3;
				if (this.vm.Keyboard_FourZone_TypeSupport && text == "Single")
				{
					text3 = "strFour" + text + "Color";
				}
				else
				{
					text3 = "str" + text;
				}
				PropertyInfo property = this.vm.GetType().GetProperty(text3);
				if (property != null)
				{
					text2 = property.GetValue(this.vm).ToString();
				}
				this.effectDic.Add(text, text2);
			}
			if (this.vm.Keyboard_MEZone_2nd_TypeSupport)
			{
				if (this.vm.APVersionCheck >= 0x19)
				{
					foreach (string text4 in this.newEffects)
					{
						string text5 = "str" + text4;
						string text6 = "";
						PropertyInfo property2 = this.vm.GetType().GetProperty(text5);
						if (property2 != null)
						{
							text6 = property2.GetValue(this.vm).ToString();
						}
						this.effectDic.Add(text4, text6);
					}
				}
				string text7 = "UserMode";
				string strUserMode = this.vm.strUserMode;
				this.effectDic.Add(text7, strUserMode);
			}
		}

		// Token: 0x06001C7D RID: 7293 RVA: 0x00078CE4 File Offset: 0x00076EE4
		private void InitializeEffectGrid()
		{
			this.InitEffectDic();
			foreach (KeyValuePair<string, string> keyValuePair in this.effectDic)
			{
				RadioButton radioButton = new RadioButton();
				radioButton.Name = keyValuePair.Key.ToString();
				radioButton.Content = keyValuePair.Value.ToString();
				radioButton.Margin = new Thickness(15.0, 0.0, 0.0, 0.0);
				if (Application.Current.Resources.ContainsKey("CustomRadioButtonStyle"))
				{
					radioButton.Style = Application.Current.Resources["CustomRadioButtonStyle"] as Style;
				}
				radioButton.GroupName = "Effect";
				if (radioButton.Name != "UserMode")
				{
					radioButton.Checked += this.Effect_Checked;
				}
				else
				{
					radioButton.Checked += this.UserModeEffect_Checked;
					radioButton.Click += this.UserModeEffect_Checked;
				}
				this.EffectWrapGrid.Children.Add(radioButton);
			}
		}

		// Token: 0x06001C7E RID: 7294 RVA: 0x00078E3C File Offset: 0x0007703C
		private void Effect_Checked(object sender, RoutedEventArgs e)
		{
			if (!this.isFromUser)
			{
				return;
			}
			RadioButton radioButton = sender as RadioButton;
			if (radioButton != null)
			{
				this.rgbKeyboard.effect = radioButton.Name;
				this.selectedEffectName = radioButton.Name;
				this.CurrentEffectTxt.Text = this.effectDic[this.selectedEffectName];
				this.ChangeEffectColorCount(this.selectedEffectName.ToLowerInvariant());
				this.SetDirection(this.selectedEffectName);
				this.ColorSelectorCell_PointerPressed(this.FirstColorPane, null);
				this.rgbKeyboard.direction = this.directions.FirstOrDefault<CustomDirectionButtonInfo>().Title;
				this.DirectionBtnsGv.SelectedItem = this.DirectionBtnsGv.Items.FirstOrDefault<object>();
				this.SendToServer();
			}
		}

		// Token: 0x06001C7F RID: 7295 RVA: 0x00078F04 File Offset: 0x00077104
		private async void UserModeEffect_Checked(object sender, RoutedEventArgs e)
		{
			this.rgbKeyboard.effect = "UserMode";
			this.ChangeEffectColorCount("usermode");
			ApplicationData.Current.LocalSettings.Values["KeyboardSave"] = Json.Stringify(this.rgbKeyboard);
			this.RgbKeyboardGrid.Visibility = Visibility.Collapsed;
			this.UserModePage.Navigate(typeof(UserModeKeyBoardView));
			await Task.Delay(0xC8);
			this.UserModeGrid.Visibility = Visibility.Visible;
		}

		// Token: 0x06001C80 RID: 7296 RVA: 0x00078F3B File Offset: 0x0007713B
		private void BackBtn_Click(object sender, RoutedEventArgs e)
		{
			this.UserModeGrid.Visibility = Visibility.Collapsed;
			this.RgbKeyboardGrid.Visibility = Visibility.Visible;
		}

		// Token: 0x06001C81 RID: 7297 RVA: 0x00078F55 File Offset: 0x00077155
		private void ChangeBackground(string effectName)
		{
		}

		// Token: 0x06001C82 RID: 7298 RVA: 0x00078F57 File Offset: 0x00077157
		private void ColorfulWaveSwitch_Checked(object sender, RoutedEventArgs e)
		{
			this.vm.ColorfulWaveSwitch = true;
			this.ColorSelectorHideOrShow(false);
			this.rgbKeyboard.effect = "colorfulwave";
		}

		// Token: 0x06001C83 RID: 7299 RVA: 0x00078F7C File Offset: 0x0007717C
		private void ColorfulWaveSwitch_Unchecked(object sender, RoutedEventArgs e)
		{
			this.vm.ColorfulWaveSwitch = false;
			this.ColorSelectorHideOrShow(true);
			this.rgbKeyboard.effect = "wave";
		}

		// Token: 0x06001C84 RID: 7300 RVA: 0x00078FA4 File Offset: 0x000771A4
		private void SyncSameBtn_Click(object sender, RoutedEventArgs e)
		{
			Brush fill = this.FirstColor.Fill;
			int num = 0;
			RGB_S rgb_S = this.rgbKeyboard.color.ColorBuffer[0];
			foreach (UIElement uielement in this.ColorSelector.Children)
			{
				((uielement as StackPanel).Children[0] as Rectangle).Fill = fill;
				if (num > 0)
				{
					this.rgbKeyboard.color.ColorBuffer[num].R = rgb_S.R;
					this.rgbKeyboard.color.ColorBuffer[num].G = rgb_S.G;
					this.rgbKeyboard.color.ColorBuffer[num].B = rgb_S.B;
					this.rgbKeyboard.color.ColorBuffer[num].SolidColorEnd = rgb_S.SolidColorEnd;
					this.rgbKeyboard.color.ColorBuffer[num].R_position = rgb_S.R_position;
					this.rgbKeyboard.color.ColorBuffer[num].W_position = rgb_S.W_position;
					this.rgbKeyboard.color.ColorBuffer[num].B_position = rgb_S.B_position;
				}
				num++;
			}
			this.ColorSelectorCell_PointerPressed(this.ColorSelector.Children[this.selectedIndex] as StackPanel, null);
			this.SendToServer();
		}

		// Token: 0x06001C85 RID: 7301 RVA: 0x0007913C File Offset: 0x0007733C
		private void RestoreBtn_Click(object sender, RoutedEventArgs e)
		{
			int num = 0;
			foreach (Color color in this.DefaultColorList)
			{
				byte b = Convert.ToByte(color.R);
				byte b2 = Convert.ToByte(color.G);
				byte b3 = Convert.ToByte(color.B);
				int num2;
				if (!this.vm.Keyboard_FourZone_TypeSupport)
				{
					num2 = this.RainbowColorPicker.GetPositionFromRgb(b, b2, b3);
				}
				else
				{
					num2 = this.RainbowColorPicker_FourZone.CalculatePositionFromRgb(b, b2, b3);
				}
				RGB_S[] colorBuffer = this.rgbKeyboard.color.ColorBuffer;
				int num3 = num;
				RGB_S rgb_S = new RGB_S();
				rgb_S.ID = (uint)num;
				rgb_S.R = (int)b;
				rgb_S.G = (int)b2;
				rgb_S.B = (int)b3;
				DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
				defaultInterpolatedStringHandler.AppendFormatted<byte>(color.R, "X2");
				defaultInterpolatedStringHandler.AppendFormatted<byte>(color.G, "X2");
				defaultInterpolatedStringHandler.AppendFormatted<byte>(color.B, "X2");
				rgb_S.SolidColorEnd = defaultInterpolatedStringHandler.ToStringAndClear();
				rgb_S.R_position = num2;
				rgb_S.W_position = 0x64;
				rgb_S.B_position = 0x64;
				colorBuffer[num3] = rgb_S;
				((this.ColorSelector.Children[num] as StackPanel).Children[0] as Rectangle).Fill = new SolidColorBrush(Color.FromArgb(byte.MaxValue, b, b2, b3));
				num++;
			}
			this.ColorSelectorCell_PointerPressed(this.ColorSelector.Children[this.selectedIndex] as StackPanel, null);
			this.SendToServer();
		}

		// Token: 0x06001C86 RID: 7302 RVA: 0x00079304 File Offset: 0x00077504
		private void ClearSelecterColorCell()
		{
			foreach (UIElement uielement in this.ColorSelector.Children)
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

		// Token: 0x06001C87 RID: 7303 RVA: 0x0007939C File Offset: 0x0007759C
		private void ColorSelectorCell_PointerPressed(object sender, PointerRoutedEventArgs e)
		{
			StackPanel stackPanel = sender as StackPanel;
			Rectangle rectangle = stackPanel.Children[0] as Rectangle;
			UIElement uielement = stackPanel.Children[1] as Canvas;
			this.ClearSelecterColorCell();
			AnimationHelper.CreateExpandStoryboard(stackPanel, rectangle).Begin();
			uielement.Visibility = Visibility.Visible;
			this.selectedColorCell = rectangle;
			this.selectedIndex = Convert.ToInt32(stackPanel.Tag);
			if (!this.vm.Keyboard_FourZone_TypeSupport)
			{
				this.RainbowColorPicker.SetSelector(this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].R_position);
			}
			else
			{
				this.RainbowColorPicker_FourZone.SetSelector(this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].R_position);
			}
			Color color;
			if (string.IsNullOrEmpty(this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].SolidColorEnd))
			{
				if (!this.vm.Keyboard_FourZone_TypeSupport)
				{
					color = this.RainbowColorPicker.GetCurrentColor();
				}
				else
				{
					color = this.RainbowColorPicker_FourZone.GetCurrentColor();
				}
			}
			else
			{
				color = this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].SolidColorEnd.ToColor();
			}
			this.WhiteColorPicker.SetStartColor(color);
			this.WhiteColorPicker.SetEndColor(color.GetMiddleToWhiteHsl());
			this.BlackColorPicker.SetStartColor(color);
			this.WhiteColorPicker.SetSelectorByPercent(this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].W_position);
			this.BlackColorPicker.SetSelectorByPercent(this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].B_position);
			Color color2 = ((SolidColorBrush)rectangle.Fill).Color;
			TextBlock colorRgbText = this.ColorRgbText;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color2.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color2.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color2.B, "X2");
			colorRgbText.Text = defaultInterpolatedStringHandler.ToStringAndClear();
		}

		// Token: 0x06001C88 RID: 7304 RVA: 0x000795AC File Offset: 0x000777AC
		private void ColorSelectorCell_PointerExited(object sender, PointerRoutedEventArgs e)
		{
			StackPanel stackPanel = sender as StackPanel;
			Rectangle rectangle = stackPanel.Children[0] as Rectangle;
			UIElement uielement = stackPanel.Children[1];
			if (this.selectedColorCell != rectangle)
			{
				AnimationHelper.CreateCollapseStoryboard(stackPanel, rectangle).Begin();
			}
		}

		// Token: 0x06001C89 RID: 7305 RVA: 0x000795FC File Offset: 0x000777FC
		private void ColorSelectorCell_PointerEntered(object sender, PointerRoutedEventArgs e)
		{
			StackPanel stackPanel = sender as StackPanel;
			Rectangle rectangle = stackPanel.Children[0] as Rectangle;
			UIElement uielement = stackPanel.Children[1];
			AnimationHelper.CreateExpandStoryboard(stackPanel, rectangle).Begin();
		}

		// Token: 0x06001C8A RID: 7306 RVA: 0x0007963C File Offset: 0x0007783C
		private void RectangleClear_MouseLeftButtonDown(object sender, PointerRoutedEventArgs e)
		{
			if (sender is Rectangle)
			{
				Color color = ((SolidColorBrush)(sender as Rectangle).Fill).Color;
				this.SetColorPicker(color);
				int num;
				if (!this.vm.Keyboard_FourZone_TypeSupport)
				{
					num = this.RainbowColorPicker.GetPositionFromRgb(color.R, color.G, color.B);
					this.RainbowColorPicker.SetSelector(num);
				}
				else
				{
					num = this.RainbowColorPicker_FourZone.CalculatePositionFromRgb(color.R, color.G, color.B);
					this.RainbowColorPicker_FourZone.SetSelector(num);
				}
				this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].R_position = num;
				this.SendToServer();
			}
		}

		// Token: 0x06001C8B RID: 7307 RVA: 0x00079700 File Offset: 0x00077900
		private async void SaveWelcome_Click(object sender, RoutedEventArgs e)
		{
			this.vm.SetRgbKBWelcome(this.rgbKeyboard);
			this.WelcomeModeSuccess(this);
			await Task.Delay(0x7D0);
		}

		// Token: 0x06001C8C RID: 7308 RVA: 0x00079738 File Offset: 0x00077938
		private async void WelcomeModeSuccess(object sender)
		{
			await new ContentDialog
			{
				Content = new TextBlock
				{
					Text = this.vm.strWelcomeAsync,
					FontSize = 18.0,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				},
				PrimaryButtonText = "OK",
				HorizontalContentAlignment = HorizontalAlignment.Center,
				VerticalContentAlignment = VerticalAlignment.Center,
				Style = (Application.Current.Resources["SuccessContentDialogStyle"] as Style),
				XamlRoot = base.XamlRoot
			}.ShowAsync();
		}

		// Token: 0x06001C8D RID: 7309 RVA: 0x0007976F File Offset: 0x0007796F
		private void Slider_PointerCaptureLost(object sender, RoutedEventArgs e)
		{
			this.SendToServer();
		}

		// Token: 0x06001C8E RID: 7310 RVA: 0x00079778 File Offset: 0x00077978
		private void SetDirection(string effectName)
		{
			this.directions.Clear();
			foreach (RGBKB_Direction rgbkb_Direction in this.vm.GetHidKeyboardDirectionList(effectName))
			{
				CustomDirectionButtonInfo customDirectionButtonInfo = new CustomDirectionButtonInfo();
				customDirectionButtonInfo.Title = rgbkb_Direction.ToString();
				customDirectionButtonInfo.Uri = new Uri("ms-appx:///Assets/Image/effect/" + this.directionMappingImgName(rgbkb_Direction.ToString()));
				this.directions.Add(customDirectionButtonInfo);
			}
			if (this.directions.Count == 1)
			{
				this.Direction.Visibility = Visibility.Collapsed;
			}
			else
			{
				this.Direction.Visibility = Visibility.Visible;
			}
			this.DirectionBtnsGv.ItemsSource = new List<CustomDirectionButtonInfo>(this.directions);
		}

		// Token: 0x06001C8F RID: 7311 RVA: 0x00079860 File Offset: 0x00077A60
		private string directionMappingImgName(string direction, string suffix)
		{
			string text = "btn-none-" + suffix + ".png";
			if (direction.Equals(RGBKB_Direction.RightLeft.ToString()))
			{
				text = "btn-L-" + suffix + ".png";
			}
			else if (direction.Equals(RGBKB_Direction.LeftRight.ToString()))
			{
				text = "btn-R-" + suffix + ".png";
			}
			else if (direction.Equals(RGBKB_Direction.DownUp.ToString()))
			{
				text = "btn-up-" + suffix + ".png";
			}
			else if (direction.Equals(RGBKB_Direction.UpDown.ToString()))
			{
				text = "btn-down-" + suffix + ".png";
			}
			else if (direction.Equals(RGBKB_Direction.None.ToString()))
			{
				text = "btn-none-" + suffix + ".png";
			}
			else if (direction.Equals(RGBKB_Direction.OnKeyPressed.ToString()))
			{
				text = "btn-click-" + suffix + ".png";
			}
			return text;
		}

		// Token: 0x06001C90 RID: 7312 RVA: 0x00079980 File Offset: 0x00077B80
		private string directionMappingImgName(string direction)
		{
			string text = "btn-none-n.png";
			if (direction.Equals(RGBKB_Direction.RightLeft.ToString()))
			{
				text = "btn-L-n.png";
			}
			else if (direction.Equals(RGBKB_Direction.LeftRight.ToString()))
			{
				text = "btn-R-n.png";
			}
			else if (direction.Equals(RGBKB_Direction.DownUp.ToString()))
			{
				text = "btn-up-n.png";
			}
			else if (direction.Equals(RGBKB_Direction.UpDown.ToString()))
			{
				text = "btn-down-n.png";
			}
			else if (direction.Equals(RGBKB_Direction.None.ToString()))
			{
				text = "btn-none-n.png";
			}
			else if (direction.Equals(RGBKB_Direction.OnKeyPressed.ToString()))
			{
				text = "btn-click-n.png";
			}
			return text;
		}

		// Token: 0x06001C91 RID: 7313 RVA: 0x00079A50 File Offset: 0x00077C50
		private void DirectionBtn_Checked(object sender, RoutedEventArgs e)
		{
			ImageRadioButton imageRadioButton = sender as ImageRadioButton;
			if (imageRadioButton != null)
			{
				this.rgbKeyboard.direction = Convert.ToString(imageRadioButton.Tag);
				this.SendToServer();
			}
		}

		// Token: 0x06001C92 RID: 7314 RVA: 0x00079A8C File Offset: 0x00077C8C
		private void DirectionBtnsGv_ItemClick(object sender, ItemClickEventArgs e)
		{
			CustomDirectionButtonInfo customDirectionButtonInfo = e.ClickedItem as CustomDirectionButtonInfo;
			if (customDirectionButtonInfo != null)
			{
				this.rgbKeyboard.direction = customDirectionButtonInfo.Title;
				this.SendToServer();
			}
		}

		// Token: 0x06001C93 RID: 7315 RVA: 0x00079AC0 File Offset: 0x00077CC0
		private void RainbowColorPickerChange(object sender, EventArgs e)
		{
			if (this.colorselectFrequcy_lock)
			{
				this.colorselectFrequcy_lock = false;
				this.SetColorPicker((Color)sender);
				if (!this.vm.Keyboard_FourZone_TypeSupport)
				{
					this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].R_position = this.RainbowColorPicker.xPosition;
				}
				else
				{
					this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].R_position = this.RainbowColorPicker_FourZone.xPosition;
				}
				this.SendToServer();
				Task.Run(delegate
				{
					Thread.Sleep(this.colorselectFrequcy);
					this.colorselectFrequcy_lock = true;
				});
			}
		}

		// Token: 0x06001C94 RID: 7316 RVA: 0x00079B60 File Offset: 0x00077D60
		private void BrightnessChange(object sender, EventArgs e)
		{
			Color color = (Color)sender;
			this.selectedColorCell.Fill = new SolidColorBrush(color);
			TextBlock colorRgbText = this.ColorRgbText;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.R, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.G, "X2");
			defaultInterpolatedStringHandler.AppendFormatted<byte>(color.B, "X2");
			colorRgbText.Text = defaultInterpolatedStringHandler.ToStringAndClear();
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].R = (int)color.R;
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].G = (int)color.G;
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].B = (int)color.B;
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].W_position = this.WhiteColorPicker.percentValue;
			this.rgbKeyboard.color.ColorBuffer[this.selectedIndex].B_position = this.BlackColorPicker.percentValue;
		}

		// Token: 0x06001C95 RID: 7317 RVA: 0x00079C90 File Offset: 0x00077E90
		private void ColorPickerLostCapture(object sender, EventArgs e)
		{
			this.SendToServer();
		}

		// Token: 0x06001C96 RID: 7318 RVA: 0x00079C98 File Offset: 0x00077E98
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public void InitializeComponent()
		{
			if (this._contentLoaded)
			{
				return;
			}
			this._contentLoaded = true;
			Uri uri = new Uri("ms-appx:///Pages/Lighting/KeyBoard/RgbKeyboardView.xaml");
			Application.LoadComponent(this, uri, ComponentResourceLocation.Application);
		}

		// Token: 0x06001C97 RID: 7319 RVA: 0x00079CC8 File Offset: 0x00077EC8
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public void Connect(int connectionId, object target)
		{
			switch (connectionId)
			{
			case 1:
				target.As<Page>().Loaded += this.Page_Loaded;
				break;
			case 3:
				target.As<ImageRadioButton>().Checked += this.DirectionBtn_Checked;
				break;
			case 6:
				this.RgbKeyboardGrid = target.As<Grid>();
				break;
			case 7:
				this.UserModeGrid = target.As<Grid>();
				break;
			case 8:
				target.As<Button>().Click += this.BackBtn_Click;
				break;
			case 9:
				this.UserModePage = target.As<Frame>();
				break;
			case 0xC:
				this.ScrollTrans = target.As<TranslateTransform>();
				break;
			case 0xE:
				this.BlurGrid_Down = target.As<Grid>();
				break;
			case 0xF:
				this.SettingContent = target.As<Grid>();
				break;
			case 0x11:
				this.SeparatorLine = target.As<Rectangle>();
				break;
			case 0x12:
				this.ColorSelectorGrid = target.As<Grid>();
				break;
			case 0x13:
				this.ColorSelectorPane = target.As<StackPanel>();
				break;
			case 0x14:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x15:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x16:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x17:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x18:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x19:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x1A:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x1B:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x1C:
				target.As<Rectangle>().PointerPressed += this.RectangleClear_MouseLeftButtonDown;
				break;
			case 0x1E:
				this.RainbowColorPicker_FourZone = target.As<FourZoneRainbowColorPicker>();
				break;
			case 0x1F:
				this.RainbowColorPicker = target.As<RainbowColorPicker>();
				break;
			case 0x21:
				this.WhiteColorPicker = target.As<SolidColorPicker>();
				break;
			case 0x22:
				this.BlackColorPicker = target.As<SolidColorPicker>();
				break;
			case 0x23:
				this.ColorRgbText = target.As<TextBlock>();
				break;
			case 0x24:
				this.ColorSelector = target.As<StackPanel>();
				break;
			case 0x25:
				this.ColorChangeTxt = target.As<TextBlock>();
				break;
			case 0x26:
				this.SingleColorTxt = target.As<TextBlock>();
				break;
			case 0x27:
				this.FirstColorPane = target.As<StackPanel>();
				this.FirstColorPane.PointerPressed += this.ColorSelectorCell_PointerPressed;
				this.FirstColorPane.PointerExited += this.ColorSelectorCell_PointerExited;
				this.FirstColorPane.PointerEntered += this.ColorSelectorCell_PointerEntered;
				break;
			case 0x28:
			{
				StackPanel stackPanel = target.As<StackPanel>();
				stackPanel.PointerPressed += this.ColorSelectorCell_PointerPressed;
				stackPanel.PointerExited += this.ColorSelectorCell_PointerExited;
				stackPanel.PointerEntered += this.ColorSelectorCell_PointerEntered;
				break;
			}
			case 0x29:
			{
				StackPanel stackPanel2 = target.As<StackPanel>();
				stackPanel2.PointerPressed += this.ColorSelectorCell_PointerPressed;
				stackPanel2.PointerExited += this.ColorSelectorCell_PointerExited;
				stackPanel2.PointerEntered += this.ColorSelectorCell_PointerEntered;
				break;
			}
			case 0x2A:
			{
				StackPanel stackPanel3 = target.As<StackPanel>();
				stackPanel3.PointerPressed += this.ColorSelectorCell_PointerPressed;
				stackPanel3.PointerExited += this.ColorSelectorCell_PointerExited;
				stackPanel3.PointerEntered += this.ColorSelectorCell_PointerEntered;
				break;
			}
			case 0x2B:
			{
				StackPanel stackPanel4 = target.As<StackPanel>();
				stackPanel4.PointerPressed += this.ColorSelectorCell_PointerPressed;
				stackPanel4.PointerExited += this.ColorSelectorCell_PointerExited;
				stackPanel4.PointerEntered += this.ColorSelectorCell_PointerEntered;
				break;
			}
			case 0x2C:
			{
				StackPanel stackPanel5 = target.As<StackPanel>();
				stackPanel5.PointerPressed += this.ColorSelectorCell_PointerPressed;
				stackPanel5.PointerExited += this.ColorSelectorCell_PointerExited;
				stackPanel5.PointerEntered += this.ColorSelectorCell_PointerEntered;
				break;
			}
			case 0x2D:
			{
				StackPanel stackPanel6 = target.As<StackPanel>();
				stackPanel6.PointerPressed += this.ColorSelectorCell_PointerPressed;
				stackPanel6.PointerExited += this.ColorSelectorCell_PointerExited;
				stackPanel6.PointerEntered += this.ColorSelectorCell_PointerEntered;
				break;
			}
			case 0x2E:
				this.FirstColor = target.As<Rectangle>();
				break;
			case 0x2F:
				this.ColorBtnPane = target.As<StackPanel>();
				break;
			case 0x30:
				this.WelcomeBtn = target.As<Button>();
				this.WelcomeBtn.Click += this.SaveWelcome_Click;
				break;
			case 0x31:
				this.RestoreButton = target.As<Button>();
				this.RestoreButton.Click += this.RestoreBtn_Click;
				break;
			case 0x32:
				this.SyncSameButton = target.As<Button>();
				this.SyncSameButton.Click += this.SyncSameBtn_Click;
				break;
			case 0x34:
				this.ColorfulWave = target.As<StackPanel>();
				break;
			case 0x35:
				this.Brightness = target.As<StackPanel>();
				break;
			case 0x36:
				this.Speed = target.As<StackPanel>();
				break;
			case 0x38:
				this.SpeedSlider = target.As<LightingSlider>();
				this.SpeedSlider.PointerCaptureLost += this.Slider_PointerCaptureLost;
				break;
			case 0x3A:
				this.BrightnessSlider = target.As<LightingSlider>();
				this.BrightnessSlider.PointerCaptureLost += this.Slider_PointerCaptureLost;
				break;
			case 0x3B:
			{
				CheckBox checkBox = target.As<CheckBox>();
				checkBox.Checked += this.ColorfulWaveSwitch_Checked;
				checkBox.Unchecked += this.ColorfulWaveSwitch_Unchecked;
				break;
			}
			case 0x3C:
				this.Direction = target.As<StackPanel>();
				break;
			case 0x3E:
				this.DirectionBtnsGv = target.As<GridView>();
				this.DirectionBtnsGv.ItemClick += this.DirectionBtnsGv_ItemClick;
				break;
			case 0x42:
				this.BlurGrid = target.As<Grid>();
				break;
			case 0x43:
				this.UpLayer = target.As<Image>();
				break;
			case 0x46:
				this.EffectWrapGrid = target.As<WrapPanel>();
				break;
			case 0x47:
				this.CurrentEffectTxt = target.As<TextBlock>();
				break;
			case 0x48:
				this.TitleImageScaleTrans = target.As<ScaleTransform>();
				break;
			case 0x49:
				this.PowerImg = target.As<Image>();
				break;
			case 0x4A:
				this.TitleImageRotateTrans = target.As<RotateTransform>();
				break;
			case 0x4B:
				this.TitleImageTrans = target.As<TranslateTransform>();
				break;
			case 0x4C:
				this.Title = target.As<TextBlock>();
				break;
			case 0x4D:
				this.TitleScaleTrans = target.As<ScaleTransform>();
				break;
			case 0x4E:
				this.TitleTrans = target.As<TranslateTransform>();
				break;
			}
			this._contentLoaded = true;
		}

		// Token: 0x06001C98 RID: 7320 RVA: 0x0007A488 File Offset: 0x00078688
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public IComponentConnector GetBindingConnector(int connectionId, object target)
		{
			IComponentConnector componentConnector = null;
			switch (connectionId)
			{
			case 1:
			{
				FrameworkElement frameworkElement = (Page)target;
				RgbKeyboardView.RgbKeyboardView_obj1_Bindings rgbKeyboardView_obj1_Bindings = new RgbKeyboardView.RgbKeyboardView_obj1_Bindings();
				componentConnector = rgbKeyboardView_obj1_Bindings;
				rgbKeyboardView_obj1_Bindings.SetDataRoot(this);
				rgbKeyboardView_obj1_Bindings.SetConverterLookupRoot(this);
				this.Bindings = rgbKeyboardView_obj1_Bindings;
				frameworkElement.Loading += rgbKeyboardView_obj1_Bindings.Loading;
				break;
			}
			case 3:
			{
				ImageRadioButton imageRadioButton = (ImageRadioButton)target;
				RgbKeyboardView.RgbKeyboardView_obj3_Bindings rgbKeyboardView_obj3_Bindings = new RgbKeyboardView.RgbKeyboardView_obj3_Bindings();
				componentConnector = rgbKeyboardView_obj3_Bindings;
				rgbKeyboardView_obj3_Bindings.SetDataRoot(imageRadioButton.DataContext);
				imageRadioButton.DataContextChanged += rgbKeyboardView_obj3_Bindings.DataContextChangedHandler;
				DataTemplate.SetExtensionInstance(imageRadioButton, rgbKeyboardView_obj3_Bindings);
				XamlBindingHelper.SetDataTemplateComponent(imageRadioButton, rgbKeyboardView_obj3_Bindings);
				break;
			}
			case 5:
			{
				BitmapIcon bitmapIcon = (BitmapIcon)target;
				RgbKeyboardView.RgbKeyboardView_obj5_Bindings rgbKeyboardView_obj5_Bindings = new RgbKeyboardView.RgbKeyboardView_obj5_Bindings();
				componentConnector = rgbKeyboardView_obj5_Bindings;
				rgbKeyboardView_obj5_Bindings.SetDataRoot(bitmapIcon.DataContext);
				bitmapIcon.DataContextChanged += rgbKeyboardView_obj5_Bindings.DataContextChangedHandler;
				DataTemplate.SetExtensionInstance(bitmapIcon, rgbKeyboardView_obj5_Bindings);
				XamlBindingHelper.SetDataTemplateComponent(bitmapIcon, rgbKeyboardView_obj5_Bindings);
				break;
			}
			}
			return componentConnector;
		}

		// Token: 0x04000CCA RID: 3274
		private LightViewModel vm;

		// Token: 0x04000CCB RID: 3275
		private MyKeyBoard rgbKeyboard;

		// Token: 0x04000CCC RID: 3276
		private Rectangle selectedColorCell;

		// Token: 0x04000CCD RID: 3277
		private string selectedEffectName;

		// Token: 0x04000CCE RID: 3278
		private const string rgbSaveString = "KeyboardSave";

		// Token: 0x04000CCF RID: 3279
		private AppConfig config = AppConfig.CreateInstance("");

		// Token: 0x04000CD0 RID: 3280
		private List<CustomEffectSwitch> effects = new List<CustomEffectSwitch>();

		// Token: 0x04000CD1 RID: 3281
		private List<CustomDirectionButtonInfo> directions = new List<CustomDirectionButtonInfo>();

		// Token: 0x04000CD2 RID: 3282
		private InitCustomEffect customEffect = new InitCustomEffect();

		// Token: 0x04000CD3 RID: 3283
		private List<Color> DefaultColorList = new List<Color>
		{
			Color.FromArgb(byte.MaxValue, byte.MaxValue, 0, 0),
			Color.FromArgb(byte.MaxValue, byte.MaxValue, 0xA5, 0),
			Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, 0),
			Color.FromArgb(byte.MaxValue, 0, byte.MaxValue, 0),
			Color.FromArgb(byte.MaxValue, 0, byte.MaxValue, byte.MaxValue),
			Color.FromArgb(byte.MaxValue, 0, 0, byte.MaxValue),
			Color.FromArgb(byte.MaxValue, 0x8B, 0, byte.MaxValue)
		};

		// Token: 0x04000CD4 RID: 3284
		private List<Color> DefaultFourZoneColorList = new List<Color>
		{
			Color.FromArgb(byte.MaxValue, byte.MaxValue, 0, 0),
			Color.FromArgb(byte.MaxValue, byte.MaxValue, 0x64, 0),
			Color.FromArgb(byte.MaxValue, byte.MaxValue, 0xA5, 0),
			Color.FromArgb(byte.MaxValue, 0, byte.MaxValue, 0),
			Color.FromArgb(byte.MaxValue, 0, byte.MaxValue, byte.MaxValue),
			Color.FromArgb(byte.MaxValue, 0, 0, byte.MaxValue),
			Color.FromArgb(byte.MaxValue, 0x8B, 0, byte.MaxValue)
		};

		// Token: 0x04000CD5 RID: 3285
		private bool m_bFirstInKeyboardpage = true;

		// Token: 0x04000CD6 RID: 3286
		private int maxColor = 7;

		// Token: 0x04000CD7 RID: 3287
		private const string ImagePath = "ms-appx:///Assets/Image/effect/";

		// Token: 0x04000CD8 RID: 3288
		private string[] newEffects = new string[] { RGBKB_Effect.Sine.ToString() };

		// Token: 0x04000CD9 RID: 3289
		private Dictionary<string, string> effectDic = new Dictionary<string, string>();

		// Token: 0x04000CDA RID: 3290
		private bool isFromUser;

		// Token: 0x04000CDB RID: 3291
		private int selectedIndex;

		// Token: 0x04000CDC RID: 3292
		private bool colorselectFrequcy_lock = true;

		// Token: 0x04000CDD RID: 3293
		private int colorselectFrequcy = 0x64;

		// Token: 0x04000CDE RID: 3294
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid RgbKeyboardGrid;

		// Token: 0x04000CDF RID: 3295
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid UserModeGrid;

		// Token: 0x04000CE0 RID: 3296
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Frame UserModePage;

		// Token: 0x04000CE1 RID: 3297
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TranslateTransform ScrollTrans;

		// Token: 0x04000CE2 RID: 3298
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid BlurGrid_Down;

		// Token: 0x04000CE3 RID: 3299
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid SettingContent;

		// Token: 0x04000CE4 RID: 3300
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Rectangle SeparatorLine;

		// Token: 0x04000CE5 RID: 3301
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid ColorSelectorGrid;

		// Token: 0x04000CE6 RID: 3302
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ColorSelectorPane;

		// Token: 0x04000CE7 RID: 3303
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private FourZoneRainbowColorPicker RainbowColorPicker_FourZone;

		// Token: 0x04000CE8 RID: 3304
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private RainbowColorPicker RainbowColorPicker;

		// Token: 0x04000CE9 RID: 3305
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private SolidColorPicker WhiteColorPicker;

		// Token: 0x04000CEA RID: 3306
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private SolidColorPicker BlackColorPicker;

		// Token: 0x04000CEB RID: 3307
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock ColorRgbText;

		// Token: 0x04000CEC RID: 3308
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ColorSelector;

		// Token: 0x04000CED RID: 3309
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock ColorChangeTxt;

		// Token: 0x04000CEE RID: 3310
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock SingleColorTxt;

		// Token: 0x04000CEF RID: 3311
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel FirstColorPane;

		// Token: 0x04000CF0 RID: 3312
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Rectangle FirstColor;

		// Token: 0x04000CF1 RID: 3313
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ColorBtnPane;

		// Token: 0x04000CF2 RID: 3314
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Button WelcomeBtn;

		// Token: 0x04000CF3 RID: 3315
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Button RestoreButton;

		// Token: 0x04000CF4 RID: 3316
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Button SyncSameButton;

		// Token: 0x04000CF5 RID: 3317
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel ColorfulWave;

		// Token: 0x04000CF6 RID: 3318
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel Brightness;

		// Token: 0x04000CF7 RID: 3319
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel Speed;

		// Token: 0x04000CF8 RID: 3320
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private LightingSlider SpeedSlider;

		// Token: 0x04000CF9 RID: 3321
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private LightingSlider BrightnessSlider;

		// Token: 0x04000CFA RID: 3322
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private StackPanel Direction;

		// Token: 0x04000CFB RID: 3323
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private GridView DirectionBtnsGv;

		// Token: 0x04000CFC RID: 3324
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Grid BlurGrid;

		// Token: 0x04000CFD RID: 3325
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Image UpLayer;

		// Token: 0x04000CFE RID: 3326
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private WrapPanel EffectWrapGrid;

		// Token: 0x04000CFF RID: 3327
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock CurrentEffectTxt;

		// Token: 0x04000D00 RID: 3328
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private ScaleTransform TitleImageScaleTrans;

		// Token: 0x04000D01 RID: 3329
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Image PowerImg;

		// Token: 0x04000D02 RID: 3330
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private RotateTransform TitleImageRotateTrans;

		// Token: 0x04000D03 RID: 3331
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TranslateTransform TitleImageTrans;

		// Token: 0x04000D04 RID: 3332
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TextBlock Title;

		// Token: 0x04000D05 RID: 3333
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private ScaleTransform TitleScaleTrans;

		// Token: 0x04000D06 RID: 3334
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private TranslateTransform TitleTrans;

		// Token: 0x04000D07 RID: 3335
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private bool _contentLoaded;

		// Token: 0x04000D08 RID: 3336
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private RgbKeyboardView.IRgbKeyboardView_Bindings Bindings;

		// Token: 0x02000393 RID: 915
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private interface IRgbKeyboardView_Bindings
		{
			// Token: 0x06003026 RID: 12326
			void Initialize();

			// Token: 0x06003027 RID: 12327
			void Update();

			// Token: 0x06003028 RID: 12328
			void StopTracking();

			// Token: 0x06003029 RID: 12329
			void DisconnectUnloadedObject(int connectionId);
		}

		// Token: 0x02000394 RID: 916
		private interface IRgbKeyboardView_BindingsScopeConnector
		{
			// Token: 0x1700087D RID: 2173
			// (get) Token: 0x0600302A RID: 12330
			// (set) Token: 0x0600302B RID: 12331
			WeakReference Parent { get; set; }

			// Token: 0x0600302C RID: 12332
			bool ContainsElement(int connectionId);

			// Token: 0x0600302D RID: 12333
			void RegisterForElementConnection(int connectionId, IComponentConnector connector);
		}

		// Token: 0x02000395 RID: 917
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		private static class XamlBindingSetters
		{
			// Token: 0x0600302E RID: 12334 RVA: 0x000D92A7 File Offset: 0x000D74A7
			public static void Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(TextBlock obj, string value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = targetNullValue;
				}
				obj.Text = value ?? string.Empty;
			}

			// Token: 0x0600302F RID: 12335 RVA: 0x000D92C2 File Offset: 0x000D74C2
			public static void Set_Microsoft_UI_Xaml_Controls_RowDefinition_Height(RowDefinition obj, GridLength value)
			{
				obj.Height = value;
			}

			// Token: 0x06003030 RID: 12336 RVA: 0x000D92CB File Offset: 0x000D74CB
			public static void Set_Microsoft_UI_Xaml_Controls_ToggleSwitch_IsOn(ToggleSwitch obj, bool value)
			{
				obj.IsOn = value;
			}

			// Token: 0x06003031 RID: 12337 RVA: 0x000D92D4 File Offset: 0x000D74D4
			public static void Set_Microsoft_UI_Xaml_UIElement_Visibility(UIElement obj, Visibility value)
			{
				obj.Visibility = value;
			}

			// Token: 0x06003032 RID: 12338 RVA: 0x000D92DD File Offset: 0x000D74DD
			public static void Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(ContentControl obj, object value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = XamlBindingHelper.ConvertValue(typeof(object), targetNullValue);
				}
				obj.Content = value;
			}

			// Token: 0x06003033 RID: 12339 RVA: 0x000D92FE File Offset: 0x000D74FE
			public static void Set_Microsoft_UI_Xaml_Controls_Primitives_ToggleButton_IsChecked(ToggleButton obj, bool? value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = new bool?((bool)XamlBindingHelper.ConvertValue(typeof(bool), targetNullValue));
				}
				obj.IsChecked = value;
			}

			// Token: 0x06003034 RID: 12340 RVA: 0x000D932F File Offset: 0x000D752F
			public static void Set_Microsoft_UI_Xaml_Controls_Control_IsEnabled(Control obj, bool value)
			{
				obj.IsEnabled = value;
			}

			// Token: 0x06003035 RID: 12341 RVA: 0x000D9338 File Offset: 0x000D7538
			public static void Set_Microsoft_UI_Xaml_FrameworkElement_Tag(FrameworkElement obj, object value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = XamlBindingHelper.ConvertValue(typeof(object), targetNullValue);
				}
				obj.Tag = value;
			}

			// Token: 0x06003036 RID: 12342 RVA: 0x000D9359 File Offset: 0x000D7559
			public static void Set_WinUIGallery_ViewControls_ImageRadioButton_NormalImage(ImageRadioButton obj, ImageSource value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = (ImageSource)XamlBindingHelper.ConvertValue(typeof(ImageSource), targetNullValue);
				}
				obj.NormalImage = value;
			}

			// Token: 0x06003037 RID: 12343 RVA: 0x000D9385 File Offset: 0x000D7585
			public static void Set_WinUIGallery_ViewControls_ImageRadioButton_HoverImage(ImageRadioButton obj, ImageSource value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = (ImageSource)XamlBindingHelper.ConvertValue(typeof(ImageSource), targetNullValue);
				}
				obj.HoverImage = value;
			}

			// Token: 0x06003038 RID: 12344 RVA: 0x000D93B1 File Offset: 0x000D75B1
			public static void Set_WinUIGallery_ViewControls_ImageRadioButton_CheckedImage(ImageRadioButton obj, ImageSource value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = (ImageSource)XamlBindingHelper.ConvertValue(typeof(ImageSource), targetNullValue);
				}
				obj.CheckedImage = value;
			}

			// Token: 0x06003039 RID: 12345 RVA: 0x000D93DD File Offset: 0x000D75DD
			public static void Set_Microsoft_UI_Xaml_Controls_BitmapIcon_UriSource(BitmapIcon obj, Uri value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = (Uri)XamlBindingHelper.ConvertValue(typeof(Uri), targetNullValue);
				}
				obj.UriSource = value;
			}

			// Token: 0x0600303A RID: 12346 RVA: 0x000D9409 File Offset: 0x000D7609
			public static void Set_Microsoft_UI_Xaml_UIElement_Opacity(UIElement obj, double value)
			{
				obj.Opacity = value;
			}
		}

		// Token: 0x02000396 RID: 918
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		[WinRTRuntimeClassName("Microsoft.UI.Xaml.IDataTemplateExtension")]
		[WinRTExposedType(typeof(WinUIGallery_Pages_Lighting_LightBar_SmartLightbarIDZ_Hinge_View_SmartLightbarIDZ_Hinge_View_obj3_BindingsWinRTTypeDetails))]
		private class RgbKeyboardView_obj3_Bindings : IDataTemplateExtension, IDataTemplateComponent, IComponentConnector, RgbKeyboardView.IRgbKeyboardView_Bindings
		{
			// Token: 0x0600303B RID: 12347 RVA: 0x000D9412 File Offset: 0x000D7612
			public RgbKeyboardView_obj3_Bindings()
			{
				this.bindingsTracking = new RgbKeyboardView.RgbKeyboardView_obj3_Bindings.RgbKeyboardView_obj3_BindingsTracking(this);
			}

			// Token: 0x0600303C RID: 12348 RVA: 0x000D9426 File Offset: 0x000D7626
			public void Connect(int connectionId, object target)
			{
				if (connectionId == 3)
				{
					this.obj3 = new WeakReference(target.As<ImageRadioButton>());
					this.bindingsTracking.RegisterTwoWayListener_3(this.obj3.Target as ImageRadioButton);
				}
			}

			// Token: 0x0600303D RID: 12349 RVA: 0x000D9458 File Offset: 0x000D7658
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			public IComponentConnector GetBindingConnector(int connectionId, object target)
			{
				return null;
			}

			// Token: 0x0600303E RID: 12350 RVA: 0x000D945B File Offset: 0x000D765B
			public void DataContextChangedHandler(FrameworkElement sender, DataContextChangedEventArgs args)
			{
				if (this.SetDataRoot(args.NewValue))
				{
					this.Update();
				}
			}

			// Token: 0x0600303F RID: 12351 RVA: 0x000D9471 File Offset: 0x000D7671
			public bool ProcessBinding(uint phase)
			{
				throw new NotImplementedException();
			}

			// Token: 0x06003040 RID: 12352 RVA: 0x000D9478 File Offset: 0x000D7678
			public int ProcessBindings(ContainerContentChangingEventArgs args)
			{
				int num = -1;
				this.ProcessBindings(args.Item, args.ItemIndex, (int)args.Phase, out num);
				return num;
			}

			// Token: 0x06003041 RID: 12353 RVA: 0x000D94A2 File Offset: 0x000D76A2
			public void ResetTemplate()
			{
				this.Recycle();
			}

			// Token: 0x06003042 RID: 12354 RVA: 0x000D94AC File Offset: 0x000D76AC
			public void ProcessBindings(object item, int itemIndex, int phase, out int nextPhase)
			{
				nextPhase = -1;
				if (phase == 0)
				{
					nextPhase = -1;
					this.SetDataRoot(item);
					if (!this.removedDataContextHandler)
					{
						this.removedDataContextHandler = true;
						ImageRadioButton imageRadioButton = this.obj3.Target as ImageRadioButton;
						if (imageRadioButton != null)
						{
							imageRadioButton.DataContextChanged -= this.DataContextChangedHandler;
						}
					}
					this.initialized = true;
				}
				this.Update_(item.As<CustomDirectionButtonInfo>(), 1 << phase);
			}

			// Token: 0x06003043 RID: 12355 RVA: 0x000D9520 File Offset: 0x000D7720
			public void Recycle()
			{
				this.bindingsTracking.ReleaseAllListeners();
			}

			// Token: 0x06003044 RID: 12356 RVA: 0x000D952D File Offset: 0x000D772D
			public void Initialize()
			{
				if (!this.initialized)
				{
					this.Update();
				}
			}

			// Token: 0x06003045 RID: 12357 RVA: 0x000D953D File Offset: 0x000D773D
			public void Update()
			{
				this.Update_(this.dataRoot, int.MinValue);
				this.initialized = true;
			}

			// Token: 0x06003046 RID: 12358 RVA: 0x000D9557 File Offset: 0x000D7757
			public void StopTracking()
			{
				this.bindingsTracking.ReleaseAllListeners();
				this.initialized = false;
			}

			// Token: 0x06003047 RID: 12359 RVA: 0x000D956B File Offset: 0x000D776B
			public void DisconnectUnloadedObject(int connectionId)
			{
				throw new ArgumentException("No unloadable elements to disconnect.");
			}

			// Token: 0x06003048 RID: 12360 RVA: 0x000D9577 File Offset: 0x000D7777
			public bool SetDataRoot(object newDataRoot)
			{
				this.bindingsTracking.ReleaseAllListeners();
				if (newDataRoot != null)
				{
					this.dataRoot = newDataRoot.As<CustomDirectionButtonInfo>();
					return true;
				}
				return false;
			}

			// Token: 0x06003049 RID: 12361 RVA: 0x000D9598 File Offset: 0x000D7798
			private void Update_(CustomDirectionButtonInfo obj, int phase)
			{
				this.bindingsTracking.UpdateChildListeners_(obj);
				if (obj != null && (phase & -0x3FFFFFFF) != 0)
				{
					this.Update_Title(obj.Title, phase);
					this.Update_IsSelected(obj.IsSelected, phase);
					this.Update_NormalImg(obj.NormalImg, phase);
					this.Update_HoverImg(obj.HoverImg, phase);
					this.Update_SelectedImg(obj.SelectedImg, phase);
				}
			}

			// Token: 0x0600304A RID: 12362 RVA: 0x000D95FE File Offset: 0x000D77FE
			private void Update_Title(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0 && this.obj3.Target as ImageRadioButton != null)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_FrameworkElement_Tag(this.obj3.Target as ImageRadioButton, obj, null);
				}
			}

			// Token: 0x0600304B RID: 12363 RVA: 0x000D9638 File Offset: 0x000D7838
			private void Update_IsSelected(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0 && this.obj3.Target as ImageRadioButton != null)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_Primitives_ToggleButton_IsChecked(this.obj3.Target as ImageRadioButton, new bool?(obj), null);
				}
			}

			// Token: 0x0600304C RID: 12364 RVA: 0x000D9677 File Offset: 0x000D7877
			private void Update_NormalImg(ImageSource obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0 && this.obj3.Target as ImageRadioButton != null)
				{
					RgbKeyboardView.XamlBindingSetters.Set_WinUIGallery_ViewControls_ImageRadioButton_NormalImage(this.obj3.Target as ImageRadioButton, obj, null);
				}
			}

			// Token: 0x0600304D RID: 12365 RVA: 0x000D96B1 File Offset: 0x000D78B1
			private void Update_HoverImg(ImageSource obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0 && this.obj3.Target as ImageRadioButton != null)
				{
					RgbKeyboardView.XamlBindingSetters.Set_WinUIGallery_ViewControls_ImageRadioButton_HoverImage(this.obj3.Target as ImageRadioButton, obj, null);
				}
			}

			// Token: 0x0600304E RID: 12366 RVA: 0x000D96EB File Offset: 0x000D78EB
			private void Update_SelectedImg(ImageSource obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0 && this.obj3.Target as ImageRadioButton != null)
				{
					RgbKeyboardView.XamlBindingSetters.Set_WinUIGallery_ViewControls_ImageRadioButton_CheckedImage(this.obj3.Target as ImageRadioButton, obj, null);
				}
			}

			// Token: 0x0600304F RID: 12367 RVA: 0x000D9728 File Offset: 0x000D7928
			private void UpdateTwoWay_3_IsChecked()
			{
				if (this.initialized && this.dataRoot != null)
				{
					this.dataRoot.IsSelected = (this.obj3.Target as ImageRadioButton).IsChecked.Value;
				}
			}

			// Token: 0x04001DE7 RID: 7655
			private CustomDirectionButtonInfo dataRoot;

			// Token: 0x04001DE8 RID: 7656
			private bool initialized;

			// Token: 0x04001DE9 RID: 7657
			private const int NOT_PHASED = -0x80000000;

			// Token: 0x04001DEA RID: 7658
			private const int DATA_CHANGED = 0x40000000;

			// Token: 0x04001DEB RID: 7659
			private bool removedDataContextHandler;

			// Token: 0x04001DEC RID: 7660
			private WeakReference obj3;

			// Token: 0x04001DED RID: 7661
			private RgbKeyboardView.RgbKeyboardView_obj3_Bindings.RgbKeyboardView_obj3_BindingsTracking bindingsTracking;

			// Token: 0x020004A1 RID: 1185
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			private class RgbKeyboardView_obj3_BindingsTracking
			{
				// Token: 0x060036E4 RID: 14052 RVA: 0x0010832C File Offset: 0x0010652C
				public RgbKeyboardView_obj3_BindingsTracking(RgbKeyboardView.RgbKeyboardView_obj3_Bindings obj)
				{
					this.weakRefToBindingObj = new WeakReference<RgbKeyboardView.RgbKeyboardView_obj3_Bindings>(obj);
				}

				// Token: 0x060036E5 RID: 14053 RVA: 0x00108340 File Offset: 0x00106540
				public RgbKeyboardView.RgbKeyboardView_obj3_Bindings TryGetBindingObject()
				{
					RgbKeyboardView.RgbKeyboardView_obj3_Bindings rgbKeyboardView_obj3_Bindings = null;
					if (this.weakRefToBindingObj != null)
					{
						this.weakRefToBindingObj.TryGetTarget(out rgbKeyboardView_obj3_Bindings);
						if (rgbKeyboardView_obj3_Bindings == null)
						{
							this.weakRefToBindingObj = null;
							this.ReleaseAllListeners();
						}
					}
					return rgbKeyboardView_obj3_Bindings;
				}

				// Token: 0x060036E6 RID: 14054 RVA: 0x00108376 File Offset: 0x00106576
				public void ReleaseAllListeners()
				{
					this.UpdateChildListeners_(null);
				}

				// Token: 0x060036E7 RID: 14055 RVA: 0x00108380 File Offset: 0x00106580
				public void PropertyChanged_(object sender, PropertyChangedEventArgs e)
				{
					RgbKeyboardView.RgbKeyboardView_obj3_Bindings rgbKeyboardView_obj3_Bindings = this.TryGetBindingObject();
					if (rgbKeyboardView_obj3_Bindings != null)
					{
						string propertyName = e.PropertyName;
						CustomDirectionButtonInfo customDirectionButtonInfo = sender as CustomDirectionButtonInfo;
						if (string.IsNullOrEmpty(propertyName))
						{
							if (customDirectionButtonInfo != null)
							{
								rgbKeyboardView_obj3_Bindings.Update_Title(customDirectionButtonInfo.Title, 0x40000000);
								rgbKeyboardView_obj3_Bindings.Update_IsSelected(customDirectionButtonInfo.IsSelected, 0x40000000);
								rgbKeyboardView_obj3_Bindings.Update_NormalImg(customDirectionButtonInfo.NormalImg, 0x40000000);
								rgbKeyboardView_obj3_Bindings.Update_HoverImg(customDirectionButtonInfo.HoverImg, 0x40000000);
								rgbKeyboardView_obj3_Bindings.Update_SelectedImg(customDirectionButtonInfo.SelectedImg, 0x40000000);
								return;
							}
						}
						else if (!(propertyName == "Title"))
						{
							if (!(propertyName == "IsSelected"))
							{
								if (!(propertyName == "NormalImg"))
								{
									if (!(propertyName == "HoverImg"))
									{
										if (!(propertyName == "SelectedImg"))
										{
											return;
										}
										if (customDirectionButtonInfo != null)
										{
											rgbKeyboardView_obj3_Bindings.Update_SelectedImg(customDirectionButtonInfo.SelectedImg, 0x40000000);
										}
									}
									else if (customDirectionButtonInfo != null)
									{
										rgbKeyboardView_obj3_Bindings.Update_HoverImg(customDirectionButtonInfo.HoverImg, 0x40000000);
										return;
									}
								}
								else if (customDirectionButtonInfo != null)
								{
									rgbKeyboardView_obj3_Bindings.Update_NormalImg(customDirectionButtonInfo.NormalImg, 0x40000000);
									return;
								}
							}
							else if (customDirectionButtonInfo != null)
							{
								rgbKeyboardView_obj3_Bindings.Update_IsSelected(customDirectionButtonInfo.IsSelected, 0x40000000);
								return;
							}
						}
						else if (customDirectionButtonInfo != null)
						{
							rgbKeyboardView_obj3_Bindings.Update_Title(customDirectionButtonInfo.Title, 0x40000000);
							return;
						}
					}
				}

				// Token: 0x060036E8 RID: 14056 RVA: 0x001084B8 File Offset: 0x001066B8
				public void UpdateChildListeners_(CustomDirectionButtonInfo obj)
				{
					RgbKeyboardView.RgbKeyboardView_obj3_Bindings rgbKeyboardView_obj3_Bindings = this.TryGetBindingObject();
					if (rgbKeyboardView_obj3_Bindings != null)
					{
						if (rgbKeyboardView_obj3_Bindings.dataRoot != null)
						{
							((INotifyPropertyChanged)rgbKeyboardView_obj3_Bindings.dataRoot).PropertyChanged -= this.PropertyChanged_;
						}
						if (obj != null)
						{
							rgbKeyboardView_obj3_Bindings.dataRoot = obj;
							((INotifyPropertyChanged)obj).PropertyChanged += this.PropertyChanged_;
						}
					}
				}

				// Token: 0x060036E9 RID: 14057 RVA: 0x0010850A File Offset: 0x0010670A
				public void RegisterTwoWayListener_3(ImageRadioButton sourceObject)
				{
					sourceObject.RegisterPropertyChangedCallback(ToggleButton.IsCheckedProperty, delegate(DependencyObject sender, DependencyProperty prop)
					{
						RgbKeyboardView.RgbKeyboardView_obj3_Bindings rgbKeyboardView_obj3_Bindings = this.TryGetBindingObject();
						if (rgbKeyboardView_obj3_Bindings != null)
						{
							rgbKeyboardView_obj3_Bindings.UpdateTwoWay_3_IsChecked();
						}
					});
				}

				// Token: 0x0400222A RID: 8746
				private WeakReference<RgbKeyboardView.RgbKeyboardView_obj3_Bindings> weakRefToBindingObj;
			}
		}

		// Token: 0x02000397 RID: 919
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		[WinRTRuntimeClassName("Microsoft.UI.Xaml.IDataTemplateExtension")]
		[WinRTExposedType(typeof(WinUIGallery_Pages_Lighting_LightBar_SmartLightbarIDZ_Hinge_View_SmartLightbarIDZ_Hinge_View_obj3_BindingsWinRTTypeDetails))]
		private class RgbKeyboardView_obj5_Bindings : IDataTemplateExtension, IDataTemplateComponent, IComponentConnector, RgbKeyboardView.IRgbKeyboardView_Bindings
		{
			// Token: 0x06003050 RID: 12368 RVA: 0x000D976D File Offset: 0x000D796D
			public RgbKeyboardView_obj5_Bindings()
			{
				this.bindingsTracking = new RgbKeyboardView.RgbKeyboardView_obj5_Bindings.RgbKeyboardView_obj5_BindingsTracking(this);
			}

			// Token: 0x06003051 RID: 12369 RVA: 0x000D9781 File Offset: 0x000D7981
			public void Connect(int connectionId, object target)
			{
				if (connectionId == 5)
				{
					this.obj5 = new WeakReference(target.As<BitmapIcon>());
				}
			}

			// Token: 0x06003052 RID: 12370 RVA: 0x000D9798 File Offset: 0x000D7998
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			public IComponentConnector GetBindingConnector(int connectionId, object target)
			{
				return null;
			}

			// Token: 0x06003053 RID: 12371 RVA: 0x000D979B File Offset: 0x000D799B
			public void DataContextChangedHandler(FrameworkElement sender, DataContextChangedEventArgs args)
			{
				if (this.SetDataRoot(args.NewValue))
				{
					this.Update();
				}
			}

			// Token: 0x06003054 RID: 12372 RVA: 0x000D97B1 File Offset: 0x000D79B1
			public bool ProcessBinding(uint phase)
			{
				throw new NotImplementedException();
			}

			// Token: 0x06003055 RID: 12373 RVA: 0x000D97B8 File Offset: 0x000D79B8
			public int ProcessBindings(ContainerContentChangingEventArgs args)
			{
				int num = -1;
				this.ProcessBindings(args.Item, args.ItemIndex, (int)args.Phase, out num);
				return num;
			}

			// Token: 0x06003056 RID: 12374 RVA: 0x000D97E2 File Offset: 0x000D79E2
			public void ResetTemplate()
			{
				this.Recycle();
			}

			// Token: 0x06003057 RID: 12375 RVA: 0x000D97EC File Offset: 0x000D79EC
			public void ProcessBindings(object item, int itemIndex, int phase, out int nextPhase)
			{
				nextPhase = -1;
				if (phase == 0)
				{
					nextPhase = -1;
					this.SetDataRoot(item);
					if (!this.removedDataContextHandler)
					{
						this.removedDataContextHandler = true;
						BitmapIcon bitmapIcon = this.obj5.Target as BitmapIcon;
						if (bitmapIcon != null)
						{
							bitmapIcon.DataContextChanged -= this.DataContextChangedHandler;
						}
					}
					this.initialized = true;
				}
				this.Update_(item.As<CustomDirectionButtonInfo>(), 1 << phase);
			}

			// Token: 0x06003058 RID: 12376 RVA: 0x000D9860 File Offset: 0x000D7A60
			public void Recycle()
			{
				this.bindingsTracking.ReleaseAllListeners();
			}

			// Token: 0x06003059 RID: 12377 RVA: 0x000D986D File Offset: 0x000D7A6D
			public void Initialize()
			{
				if (!this.initialized)
				{
					this.Update();
				}
			}

			// Token: 0x0600305A RID: 12378 RVA: 0x000D987D File Offset: 0x000D7A7D
			public void Update()
			{
				this.Update_(this.dataRoot, int.MinValue);
				this.initialized = true;
			}

			// Token: 0x0600305B RID: 12379 RVA: 0x000D9897 File Offset: 0x000D7A97
			public void StopTracking()
			{
				this.bindingsTracking.ReleaseAllListeners();
				this.initialized = false;
			}

			// Token: 0x0600305C RID: 12380 RVA: 0x000D98AB File Offset: 0x000D7AAB
			public void DisconnectUnloadedObject(int connectionId)
			{
				throw new ArgumentException("No unloadable elements to disconnect.");
			}

			// Token: 0x0600305D RID: 12381 RVA: 0x000D98B7 File Offset: 0x000D7AB7
			public bool SetDataRoot(object newDataRoot)
			{
				this.bindingsTracking.ReleaseAllListeners();
				if (newDataRoot != null)
				{
					this.dataRoot = newDataRoot.As<CustomDirectionButtonInfo>();
					return true;
				}
				return false;
			}

			// Token: 0x0600305E RID: 12382 RVA: 0x000D98D6 File Offset: 0x000D7AD6
			private void Update_(CustomDirectionButtonInfo obj, int phase)
			{
				this.bindingsTracking.UpdateChildListeners_(obj);
				if (obj != null && (phase & -0x3FFFFFFF) != 0)
				{
					this.Update_Uri(obj.Uri, phase);
					this.Update_Opacity(obj.Opacity, phase);
				}
			}

			// Token: 0x0600305F RID: 12383 RVA: 0x000D990A File Offset: 0x000D7B0A
			private void Update_Uri(Uri obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0 && this.obj5.Target as BitmapIcon != null)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_BitmapIcon_UriSource(this.obj5.Target as BitmapIcon, obj, null);
				}
			}

			// Token: 0x06003060 RID: 12384 RVA: 0x000D9944 File Offset: 0x000D7B44
			private void Update_Opacity(double obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0 && this.obj5.Target as BitmapIcon != null)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Opacity(this.obj5.Target as BitmapIcon, obj);
				}
			}

			// Token: 0x04001DEE RID: 7662
			private CustomDirectionButtonInfo dataRoot;

			// Token: 0x04001DEF RID: 7663
			private bool initialized;

			// Token: 0x04001DF0 RID: 7664
			private const int NOT_PHASED = -0x80000000;

			// Token: 0x04001DF1 RID: 7665
			private const int DATA_CHANGED = 0x40000000;

			// Token: 0x04001DF2 RID: 7666
			private bool removedDataContextHandler;

			// Token: 0x04001DF3 RID: 7667
			private WeakReference obj5;

			// Token: 0x04001DF4 RID: 7668
			private RgbKeyboardView.RgbKeyboardView_obj5_Bindings.RgbKeyboardView_obj5_BindingsTracking bindingsTracking;

			// Token: 0x020004A2 RID: 1186
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			private class RgbKeyboardView_obj5_BindingsTracking
			{
				// Token: 0x060036EB RID: 14059 RVA: 0x00108541 File Offset: 0x00106741
				public RgbKeyboardView_obj5_BindingsTracking(RgbKeyboardView.RgbKeyboardView_obj5_Bindings obj)
				{
					this.weakRefToBindingObj = new WeakReference<RgbKeyboardView.RgbKeyboardView_obj5_Bindings>(obj);
				}

				// Token: 0x060036EC RID: 14060 RVA: 0x00108558 File Offset: 0x00106758
				public RgbKeyboardView.RgbKeyboardView_obj5_Bindings TryGetBindingObject()
				{
					RgbKeyboardView.RgbKeyboardView_obj5_Bindings rgbKeyboardView_obj5_Bindings = null;
					if (this.weakRefToBindingObj != null)
					{
						this.weakRefToBindingObj.TryGetTarget(out rgbKeyboardView_obj5_Bindings);
						if (rgbKeyboardView_obj5_Bindings == null)
						{
							this.weakRefToBindingObj = null;
							this.ReleaseAllListeners();
						}
					}
					return rgbKeyboardView_obj5_Bindings;
				}

				// Token: 0x060036ED RID: 14061 RVA: 0x0010858E File Offset: 0x0010678E
				public void ReleaseAllListeners()
				{
					this.UpdateChildListeners_(null);
				}

				// Token: 0x060036EE RID: 14062 RVA: 0x00108598 File Offset: 0x00106798
				public void PropertyChanged_(object sender, PropertyChangedEventArgs e)
				{
					RgbKeyboardView.RgbKeyboardView_obj5_Bindings rgbKeyboardView_obj5_Bindings = this.TryGetBindingObject();
					if (rgbKeyboardView_obj5_Bindings != null)
					{
						string propertyName = e.PropertyName;
						CustomDirectionButtonInfo customDirectionButtonInfo = sender as CustomDirectionButtonInfo;
						if (string.IsNullOrEmpty(propertyName))
						{
							if (customDirectionButtonInfo != null)
							{
								rgbKeyboardView_obj5_Bindings.Update_Uri(customDirectionButtonInfo.Uri, 0x40000000);
								rgbKeyboardView_obj5_Bindings.Update_Opacity(customDirectionButtonInfo.Opacity, 0x40000000);
								return;
							}
						}
						else if (!(propertyName == "Uri"))
						{
							if (!(propertyName == "Opacity"))
							{
								return;
							}
							if (customDirectionButtonInfo != null)
							{
								rgbKeyboardView_obj5_Bindings.Update_Opacity(customDirectionButtonInfo.Opacity, 0x40000000);
							}
						}
						else if (customDirectionButtonInfo != null)
						{
							rgbKeyboardView_obj5_Bindings.Update_Uri(customDirectionButtonInfo.Uri, 0x40000000);
							return;
						}
					}
				}

				// Token: 0x060036EF RID: 14063 RVA: 0x00108634 File Offset: 0x00106834
				public void UpdateChildListeners_(CustomDirectionButtonInfo obj)
				{
					RgbKeyboardView.RgbKeyboardView_obj5_Bindings rgbKeyboardView_obj5_Bindings = this.TryGetBindingObject();
					if (rgbKeyboardView_obj5_Bindings != null)
					{
						if (rgbKeyboardView_obj5_Bindings.dataRoot != null)
						{
							((INotifyPropertyChanged)rgbKeyboardView_obj5_Bindings.dataRoot).PropertyChanged -= this.PropertyChanged_;
						}
						if (obj != null)
						{
							rgbKeyboardView_obj5_Bindings.dataRoot = obj;
							((INotifyPropertyChanged)obj).PropertyChanged += this.PropertyChanged_;
						}
					}
				}

				// Token: 0x0400222B RID: 8747
				private WeakReference<RgbKeyboardView.RgbKeyboardView_obj5_Bindings> weakRefToBindingObj;
			}
		}

		// Token: 0x02000398 RID: 920
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		[WinRTRuntimeClassName("Microsoft.UI.Xaml.Markup.IComponentConnector")]
		[WinRTExposedType(typeof(CCUWinUI_Controls_TurboSubModePicker_TurboSubModePicker_obj1_BindingsWinRTTypeDetails))]
		private class RgbKeyboardView_obj1_Bindings : IComponentConnector, RgbKeyboardView.IRgbKeyboardView_Bindings
		{
			// Token: 0x06003061 RID: 12385 RVA: 0x000D997D File Offset: 0x000D7B7D
			public RgbKeyboardView_obj1_Bindings()
			{
				this.bindingsTracking = new RgbKeyboardView.RgbKeyboardView_obj1_Bindings.RgbKeyboardView_obj1_BindingsTracking(this);
			}

			// Token: 0x06003062 RID: 12386 RVA: 0x000D9994 File Offset: 0x000D7B94
			public void Connect(int connectionId, object target)
			{
				if (connectionId <= 0x15)
				{
					switch (connectionId)
					{
					case 0xA:
						this.obj10 = target.As<TextBlock>();
						return;
					case 0xB:
						this.obj11 = target.As<TextBlock>();
						return;
					case 0xC:
					case 0xE:
					case 0xF:
						break;
					case 0xD:
						this.obj13 = target.As<RowDefinition>();
						return;
					case 0x10:
						this.obj16 = target.As<Grid>();
						return;
					default:
						if (connectionId != 0x15)
						{
							return;
						}
						this.obj21 = target.As<Rectangle>();
						return;
					}
				}
				else
				{
					if (connectionId == 0x17)
					{
						this.obj23 = target.As<Rectangle>();
						return;
					}
					switch (connectionId)
					{
					case 0x1C:
						this.obj28 = target.As<Rectangle>();
						return;
					case 0x1D:
						this.obj29 = target.As<TextBlock>();
						return;
					case 0x1E:
						this.obj30 = target.As<FourZoneRainbowColorPicker>();
						return;
					case 0x1F:
					case 0x21:
					case 0x22:
					case 0x23:
					case 0x24:
						break;
					case 0x20:
						this.obj32 = target.As<StackPanel>();
						return;
					case 0x25:
						this.obj37 = target.As<TextBlock>();
						return;
					case 0x26:
						this.obj38 = target.As<TextBlock>();
						return;
					default:
						switch (connectionId)
						{
						case 0x30:
							this.obj48 = target.As<Button>();
							return;
						case 0x31:
							this.obj49 = target.As<Button>();
							return;
						case 0x32:
							this.obj50 = target.As<Button>();
							return;
						case 0x33:
							this.obj51 = target.As<StackPanel>();
							return;
						case 0x34:
						case 0x35:
						case 0x36:
						case 0x38:
						case 0x3A:
						case 0x3C:
						case 0x3E:
						case 0x42:
						case 0x43:
						case 0x47:
						case 0x48:
						case 0x49:
						case 0x4A:
						case 0x4B:
							break;
						case 0x37:
							this.obj55 = target.As<TextBlock>();
							return;
						case 0x39:
							this.obj57 = target.As<TextBlock>();
							return;
						case 0x3B:
							this.obj59 = target.As<CheckBox>();
							return;
						case 0x3D:
							this.obj61 = target.As<TextBlock>();
							return;
						case 0x3F:
							this.obj63 = target.As<TextBlock>();
							return;
						case 0x40:
							this.obj64 = target.As<TextBlock>();
							return;
						case 0x41:
							this.obj65 = target.As<ToggleSwitch>();
							this.bindingsTracking.RegisterTwoWayListener_65(this.obj65);
							return;
						case 0x44:
							this.obj68 = target.As<StackPanel>();
							return;
						case 0x45:
							this.obj69 = target.As<Rectangle>();
							return;
						case 0x46:
							this.obj70 = target.As<WrapPanel>();
							return;
						case 0x4C:
							this.obj76 = target.As<TextBlock>();
							break;
						default:
							return;
						}
						break;
					}
				}
			}

			// Token: 0x06003063 RID: 12387 RVA: 0x000D9BFE File Offset: 0x000D7DFE
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			public IComponentConnector GetBindingConnector(int connectionId, object target)
			{
				return null;
			}

			// Token: 0x06003064 RID: 12388 RVA: 0x000D9C01 File Offset: 0x000D7E01
			public void Initialize()
			{
				if (!this.initialized)
				{
					this.Update();
				}
			}

			// Token: 0x06003065 RID: 12389 RVA: 0x000D9C11 File Offset: 0x000D7E11
			public void Update()
			{
				this.Update_(this.dataRoot, int.MinValue);
				this.initialized = true;
			}

			// Token: 0x06003066 RID: 12390 RVA: 0x000D9C2B File Offset: 0x000D7E2B
			public void StopTracking()
			{
				this.bindingsTracking.ReleaseAllListeners();
				this.initialized = false;
			}

			// Token: 0x06003067 RID: 12391 RVA: 0x000D9C3F File Offset: 0x000D7E3F
			public void DisconnectUnloadedObject(int connectionId)
			{
				throw new ArgumentException("No unloadable elements to disconnect.");
			}

			// Token: 0x06003068 RID: 12392 RVA: 0x000D9C4B File Offset: 0x000D7E4B
			public bool SetDataRoot(object newDataRoot)
			{
				this.bindingsTracking.ReleaseAllListeners();
				if (newDataRoot != null)
				{
					this.dataRoot = newDataRoot.As<RgbKeyboardView>();
					return true;
				}
				return false;
			}

			// Token: 0x06003069 RID: 12393 RVA: 0x000D9C6A File Offset: 0x000D7E6A
			public void Activated(object obj, WindowActivatedEventArgs data)
			{
				this.Initialize();
			}

			// Token: 0x0600306A RID: 12394 RVA: 0x000D9C72 File Offset: 0x000D7E72
			public void Loading(FrameworkElement src, object data)
			{
				this.Initialize();
			}

			// Token: 0x0600306B RID: 12395 RVA: 0x000D9C7A File Offset: 0x000D7E7A
			public void SetConverterLookupRoot(FrameworkElement rootElement)
			{
				this.converterLookupRoot = new WeakReference<FrameworkElement>(rootElement);
			}

			// Token: 0x0600306C RID: 12396 RVA: 0x000D9C88 File Offset: 0x000D7E88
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

			// Token: 0x0600306D RID: 12397 RVA: 0x000D9CF5 File Offset: 0x000D7EF5
			private void Update_(RgbKeyboardView obj, int phase)
			{
				if (obj != null && (phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm(obj.vm, phase);
				}
			}

			// Token: 0x0600306E RID: 12398 RVA: 0x000D9D18 File Offset: 0x000D7F18
			private void Update_vm(LightViewModel obj, int phase)
			{
				this.bindingsTracking.UpdateChildListeners_vm(obj);
				if (obj != null && (phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_strUserMode(obj.strUserMode, phase);
					this.Update_vm_strUserModeTipInfo(obj.strUserModeTipInfo, phase);
					this.Update_vm_KEYBOARDSwitch(obj.KEYBOARDSwitch, phase);
					this.Update_vm_Keyboard_FourZone_TypeSupport(obj.Keyboard_FourZone_TypeSupport, phase);
					this.Update_vm_Keyboard_MEZone_2nd_TypeSupport(obj.Keyboard_MEZone_2nd_TypeSupport, phase);
					this.Update_vm_RectangleBlackColorSupport(obj.RectangleBlackColorSupport, phase);
					this.Update_vm_strColorReference(obj.strColorReference, phase);
					this.Update_vm_ColorPickerSupport(obj.ColorPickerSupport, phase);
					this.Update_vm_strColorChange(obj.strColorChange, phase);
					this.Update_vm_strBacklightColor(obj.strBacklightColor, phase);
					this.Update_vm_strWelcomeMode(obj.strWelcomeMode, phase);
					this.Update_vm_strDefault(obj.strDefault, phase);
					this.Update_vm_strSyncFirst(obj.strSyncFirst, phase);
					this.Update_vm_strkeyboardSpeed(obj.strkeyboardSpeed, phase);
					this.Update_vm_strkeyboardBrightness(obj.strkeyboardBrightness, phase);
					this.Update_vm_strColorfulWave(obj.strColorfulWave, phase);
					this.Update_vm_ColorfulWaveSwitch(obj.ColorfulWaveSwitch, phase);
					this.Update_vm_strDirection(obj.strDirection, phase);
					this.Update_vm_strKBLightInfo(obj.strKBLightInfo, phase);
					this.Update_vm_strKBLight(obj.strKBLight, phase);
					this.Update_vm_AuroraSwitch(obj.AuroraSwitch, phase);
				}
			}

			// Token: 0x0600306F RID: 12399 RVA: 0x000D9E54 File Offset: 0x000D8054
			private void Update_vm_strUserMode(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj10, obj, null);
				}
			}

			// Token: 0x06003070 RID: 12400 RVA: 0x000D9E6C File Offset: 0x000D806C
			private void Update_vm_strUserModeTipInfo(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj11, obj, null);
				}
			}

			// Token: 0x06003071 RID: 12401 RVA: 0x000D9E84 File Offset: 0x000D8084
			private void Update_vm_KEYBOARDSwitch(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_KEYBOARDSwitch_Cast_KEYBOARDSwitch_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_RowDefinition_Height(this.obj13, (GridLength)this.LookupConverter("BooleanToHeightConverter").Convert(obj, typeof(GridLength), null, null));
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ToggleSwitch_IsOn(this.obj65, obj);
				}
			}

			// Token: 0x06003072 RID: 12402 RVA: 0x000D9EF0 File Offset: 0x000D80F0
			private void Update_vm_KEYBOARDSwitch_Cast_KEYBOARDSwitch_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj16, obj);
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj51, obj);
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj68, obj);
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj69, obj);
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj70, obj);
				}
			}

			// Token: 0x06003073 RID: 12403 RVA: 0x000D9F42 File Offset: 0x000D8142
			private void Update_vm_Keyboard_FourZone_TypeSupport(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_Keyboard_FourZone_TypeSupport_Cast_Keyboard_FourZone_TypeSupport_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06003074 RID: 12404 RVA: 0x000D9F5B File Offset: 0x000D815B
			private void Update_vm_Keyboard_FourZone_TypeSupport_Cast_Keyboard_FourZone_TypeSupport_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj21, obj);
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj30, obj);
				}
			}

			// Token: 0x06003075 RID: 12405 RVA: 0x000D9F7E File Offset: 0x000D817E
			private void Update_vm_Keyboard_MEZone_2nd_TypeSupport(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_Keyboard_MEZone_2nd_TypeSupport_Cast_Keyboard_MEZone_2nd_TypeSupport_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06003076 RID: 12406 RVA: 0x000D9F97 File Offset: 0x000D8197
			private void Update_vm_Keyboard_MEZone_2nd_TypeSupport_Cast_Keyboard_MEZone_2nd_TypeSupport_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj23, obj);
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj59, obj);
				}
			}

			// Token: 0x06003077 RID: 12407 RVA: 0x000D9FBA File Offset: 0x000D81BA
			private void Update_vm_RectangleBlackColorSupport(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_RectangleBlackColorSupport_Cast_RectangleBlackColorSupport_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06003078 RID: 12408 RVA: 0x000D9FD3 File Offset: 0x000D81D3
			private void Update_vm_RectangleBlackColorSupport_Cast_RectangleBlackColorSupport_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj28, obj);
				}
			}

			// Token: 0x06003079 RID: 12409 RVA: 0x000D9FEA File Offset: 0x000D81EA
			private void Update_vm_strColorReference(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj29, obj, null);
				}
			}

			// Token: 0x0600307A RID: 12410 RVA: 0x000DA002 File Offset: 0x000D8202
			private void Update_vm_ColorPickerSupport(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_ColorPickerSupport_Cast_ColorPickerSupport_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x0600307B RID: 12411 RVA: 0x000DA01B File Offset: 0x000D821B
			private void Update_vm_ColorPickerSupport_Cast_ColorPickerSupport_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj32, obj);
				}
			}

			// Token: 0x0600307C RID: 12412 RVA: 0x000DA032 File Offset: 0x000D8232
			private void Update_vm_strColorChange(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj37, obj, null);
				}
			}

			// Token: 0x0600307D RID: 12413 RVA: 0x000DA04A File Offset: 0x000D824A
			private void Update_vm_strBacklightColor(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj38, obj, null);
				}
			}

			// Token: 0x0600307E RID: 12414 RVA: 0x000DA062 File Offset: 0x000D8262
			private void Update_vm_strWelcomeMode(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj48, obj, null);
				}
			}

			// Token: 0x0600307F RID: 12415 RVA: 0x000DA07A File Offset: 0x000D827A
			private void Update_vm_strDefault(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj49, obj, null);
				}
			}

			// Token: 0x06003080 RID: 12416 RVA: 0x000DA092 File Offset: 0x000D8292
			private void Update_vm_strSyncFirst(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj50, obj, null);
				}
			}

			// Token: 0x06003081 RID: 12417 RVA: 0x000DA0AA File Offset: 0x000D82AA
			private void Update_vm_strkeyboardSpeed(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj55, obj, null);
				}
			}

			// Token: 0x06003082 RID: 12418 RVA: 0x000DA0C2 File Offset: 0x000D82C2
			private void Update_vm_strkeyboardBrightness(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj57, obj, null);
				}
			}

			// Token: 0x06003083 RID: 12419 RVA: 0x000DA0DA File Offset: 0x000D82DA
			private void Update_vm_strColorfulWave(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj59, obj, null);
				}
			}

			// Token: 0x06003084 RID: 12420 RVA: 0x000DA0F2 File Offset: 0x000D82F2
			private void Update_vm_ColorfulWaveSwitch(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_Primitives_ToggleButton_IsChecked(this.obj59, new bool?(obj), null);
				}
			}

			// Token: 0x06003085 RID: 12421 RVA: 0x000DA10F File Offset: 0x000D830F
			private void Update_vm_strDirection(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj61, obj, null);
				}
			}

			// Token: 0x06003086 RID: 12422 RVA: 0x000DA127 File Offset: 0x000D8327
			private void Update_vm_strKBLightInfo(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj63, obj, null);
				}
			}

			// Token: 0x06003087 RID: 12423 RVA: 0x000DA13F File Offset: 0x000D833F
			private void Update_vm_strKBLight(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj64, obj, null);
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(this.obj76, obj, null);
				}
			}

			// Token: 0x06003088 RID: 12424 RVA: 0x000DA164 File Offset: 0x000D8364
			private void Update_vm_AuroraSwitch(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					RgbKeyboardView.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_Control_IsEnabled(this.obj65, (bool)this.LookupConverter("BoolConvertsReverse").Convert(obj, typeof(bool), null, null));
				}
			}

			// Token: 0x06003089 RID: 12425 RVA: 0x000DA1A1 File Offset: 0x000D83A1
			private void UpdateTwoWay_65_IsOn()
			{
				if (this.initialized && this.dataRoot != null && this.dataRoot.vm != null)
				{
					this.dataRoot.vm.KEYBOARDSwitch = this.obj65.IsOn;
				}
			}

			// Token: 0x04001DF5 RID: 7669
			private RgbKeyboardView dataRoot;

			// Token: 0x04001DF6 RID: 7670
			private bool initialized;

			// Token: 0x04001DF7 RID: 7671
			private const int NOT_PHASED = -0x80000000;

			// Token: 0x04001DF8 RID: 7672
			private const int DATA_CHANGED = 0x40000000;

			// Token: 0x04001DF9 RID: 7673
			private ResourceDictionary localResources;

			// Token: 0x04001DFA RID: 7674
			private WeakReference<FrameworkElement> converterLookupRoot;

			// Token: 0x04001DFB RID: 7675
			private TextBlock obj10;

			// Token: 0x04001DFC RID: 7676
			private TextBlock obj11;

			// Token: 0x04001DFD RID: 7677
			private RowDefinition obj13;

			// Token: 0x04001DFE RID: 7678
			private Grid obj16;

			// Token: 0x04001DFF RID: 7679
			private Rectangle obj21;

			// Token: 0x04001E00 RID: 7680
			private Rectangle obj23;

			// Token: 0x04001E01 RID: 7681
			private Rectangle obj28;

			// Token: 0x04001E02 RID: 7682
			private TextBlock obj29;

			// Token: 0x04001E03 RID: 7683
			private FourZoneRainbowColorPicker obj30;

			// Token: 0x04001E04 RID: 7684
			private StackPanel obj32;

			// Token: 0x04001E05 RID: 7685
			private TextBlock obj37;

			// Token: 0x04001E06 RID: 7686
			private TextBlock obj38;

			// Token: 0x04001E07 RID: 7687
			private Button obj48;

			// Token: 0x04001E08 RID: 7688
			private Button obj49;

			// Token: 0x04001E09 RID: 7689
			private Button obj50;

			// Token: 0x04001E0A RID: 7690
			private StackPanel obj51;

			// Token: 0x04001E0B RID: 7691
			private TextBlock obj55;

			// Token: 0x04001E0C RID: 7692
			private TextBlock obj57;

			// Token: 0x04001E0D RID: 7693
			private CheckBox obj59;

			// Token: 0x04001E0E RID: 7694
			private TextBlock obj61;

			// Token: 0x04001E0F RID: 7695
			private TextBlock obj63;

			// Token: 0x04001E10 RID: 7696
			private TextBlock obj64;

			// Token: 0x04001E11 RID: 7697
			private ToggleSwitch obj65;

			// Token: 0x04001E12 RID: 7698
			private StackPanel obj68;

			// Token: 0x04001E13 RID: 7699
			private Rectangle obj69;

			// Token: 0x04001E14 RID: 7700
			private WrapPanel obj70;

			// Token: 0x04001E15 RID: 7701
			private TextBlock obj76;

			// Token: 0x04001E16 RID: 7702
			private RgbKeyboardView.RgbKeyboardView_obj1_Bindings.RgbKeyboardView_obj1_BindingsTracking bindingsTracking;

			// Token: 0x020004A3 RID: 1187
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			private class RgbKeyboardView_obj1_BindingsTracking
			{
				// Token: 0x060036F0 RID: 14064 RVA: 0x00108686 File Offset: 0x00106886
				public RgbKeyboardView_obj1_BindingsTracking(RgbKeyboardView.RgbKeyboardView_obj1_Bindings obj)
				{
					this.weakRefToBindingObj = new WeakReference<RgbKeyboardView.RgbKeyboardView_obj1_Bindings>(obj);
				}

				// Token: 0x060036F1 RID: 14065 RVA: 0x0010869C File Offset: 0x0010689C
				public RgbKeyboardView.RgbKeyboardView_obj1_Bindings TryGetBindingObject()
				{
					RgbKeyboardView.RgbKeyboardView_obj1_Bindings rgbKeyboardView_obj1_Bindings = null;
					if (this.weakRefToBindingObj != null)
					{
						this.weakRefToBindingObj.TryGetTarget(out rgbKeyboardView_obj1_Bindings);
						if (rgbKeyboardView_obj1_Bindings == null)
						{
							this.weakRefToBindingObj = null;
							this.ReleaseAllListeners();
						}
					}
					return rgbKeyboardView_obj1_Bindings;
				}

				// Token: 0x060036F2 RID: 14066 RVA: 0x001086D2 File Offset: 0x001068D2
				public void ReleaseAllListeners()
				{
					this.UpdateChildListeners_vm(null);
				}

				// Token: 0x060036F3 RID: 14067 RVA: 0x001086DC File Offset: 0x001068DC
				public void PropertyChanged_vm(object sender, PropertyChangedEventArgs e)
				{
					RgbKeyboardView.RgbKeyboardView_obj1_Bindings rgbKeyboardView_obj1_Bindings = this.TryGetBindingObject();
					if (rgbKeyboardView_obj1_Bindings != null)
					{
						string propertyName = e.PropertyName;
						LightViewModel lightViewModel = sender as LightViewModel;
						if (string.IsNullOrEmpty(propertyName))
						{
							if (lightViewModel != null)
							{
								rgbKeyboardView_obj1_Bindings.Update_vm_strUserMode(lightViewModel.strUserMode, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strUserModeTipInfo(lightViewModel.strUserModeTipInfo, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_KEYBOARDSwitch(lightViewModel.KEYBOARDSwitch, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_Keyboard_FourZone_TypeSupport(lightViewModel.Keyboard_FourZone_TypeSupport, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_Keyboard_MEZone_2nd_TypeSupport(lightViewModel.Keyboard_MEZone_2nd_TypeSupport, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_RectangleBlackColorSupport(lightViewModel.RectangleBlackColorSupport, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strColorReference(lightViewModel.strColorReference, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_ColorPickerSupport(lightViewModel.ColorPickerSupport, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strColorChange(lightViewModel.strColorChange, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strBacklightColor(lightViewModel.strBacklightColor, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strWelcomeMode(lightViewModel.strWelcomeMode, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strDefault(lightViewModel.strDefault, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strSyncFirst(lightViewModel.strSyncFirst, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strkeyboardSpeed(lightViewModel.strkeyboardSpeed, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strkeyboardBrightness(lightViewModel.strkeyboardBrightness, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strColorfulWave(lightViewModel.strColorfulWave, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_ColorfulWaveSwitch(lightViewModel.ColorfulWaveSwitch, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strDirection(lightViewModel.strDirection, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strKBLightInfo(lightViewModel.strKBLightInfo, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_strKBLight(lightViewModel.strKBLight, 0x40000000);
								rgbKeyboardView_obj1_Bindings.Update_vm_AuroraSwitch(lightViewModel.AuroraSwitch, 0x40000000);
								return;
							}
						}
						else if (propertyName != null)
						{
							switch (propertyName.Length)
							{
							case 0xA:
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
										rgbKeyboardView_obj1_Bindings.Update_vm_strKBLight(lightViewModel.strKBLight, 0x40000000);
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
										rgbKeyboardView_obj1_Bindings.Update_vm_strDefault(lightViewModel.strDefault, 0x40000000);
										return;
									}
								}
								break;
							}
							case 0xB:
								if (!(propertyName == "strUserMode"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									rgbKeyboardView_obj1_Bindings.Update_vm_strUserMode(lightViewModel.strUserMode, 0x40000000);
									return;
								}
								break;
							case 0xC:
							{
								char c = propertyName[3];
								if (c != 'D')
								{
									if (c != 'S')
									{
										if (c != 'o')
										{
											return;
										}
										if (!(propertyName == "AuroraSwitch"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											rgbKeyboardView_obj1_Bindings.Update_vm_AuroraSwitch(lightViewModel.AuroraSwitch, 0x40000000);
										}
									}
									else
									{
										if (!(propertyName == "strSyncFirst"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											rgbKeyboardView_obj1_Bindings.Update_vm_strSyncFirst(lightViewModel.strSyncFirst, 0x40000000);
											return;
										}
									}
								}
								else
								{
									if (!(propertyName == "strDirection"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										rgbKeyboardView_obj1_Bindings.Update_vm_strDirection(lightViewModel.strDirection, 0x40000000);
										return;
									}
								}
								break;
							}
							case 0xD:
							case 0x13:
							case 0x14:
							case 0x16:
							case 0x17:
							case 0x18:
							case 0x19:
							case 0x1B:
							case 0x1C:
							case 0x1E:
								break;
							case 0xE:
							{
								char c = propertyName[3];
								if (c <= 'C')
								{
									if (c != 'B')
									{
										if (c != 'C')
										{
											return;
										}
										if (!(propertyName == "strColorChange"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											rgbKeyboardView_obj1_Bindings.Update_vm_strColorChange(lightViewModel.strColorChange, 0x40000000);
											return;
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
											rgbKeyboardView_obj1_Bindings.Update_vm_KEYBOARDSwitch(lightViewModel.KEYBOARDSwitch, 0x40000000);
											return;
										}
									}
								}
								else if (c != 'K')
								{
									if (c != 'W')
									{
										return;
									}
									if (!(propertyName == "strWelcomeMode"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										rgbKeyboardView_obj1_Bindings.Update_vm_strWelcomeMode(lightViewModel.strWelcomeMode, 0x40000000);
										return;
									}
								}
								else
								{
									if (!(propertyName == "strKBLightInfo"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										rgbKeyboardView_obj1_Bindings.Update_vm_strKBLightInfo(lightViewModel.strKBLightInfo, 0x40000000);
										return;
									}
								}
								break;
							}
							case 0xF:
								if (!(propertyName == "strColorfulWave"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									rgbKeyboardView_obj1_Bindings.Update_vm_strColorfulWave(lightViewModel.strColorfulWave, 0x40000000);
									return;
								}
								break;
							case 0x10:
								if (!(propertyName == "strkeyboardSpeed"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									rgbKeyboardView_obj1_Bindings.Update_vm_strkeyboardSpeed(lightViewModel.strkeyboardSpeed, 0x40000000);
									return;
								}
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
										rgbKeyboardView_obj1_Bindings.Update_vm_strColorReference(lightViewModel.strColorReference, 0x40000000);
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
										rgbKeyboardView_obj1_Bindings.Update_vm_strBacklightColor(lightViewModel.strBacklightColor, 0x40000000);
										return;
									}
								}
								break;
							}
							case 0x12:
							{
								char c = propertyName[5];
								if (c != 'P')
								{
									if (c != 'e')
									{
										if (c != 'f')
										{
											return;
										}
										if (!(propertyName == "ColorfulWaveSwitch"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											rgbKeyboardView_obj1_Bindings.Update_vm_ColorfulWaveSwitch(lightViewModel.ColorfulWaveSwitch, 0x40000000);
											return;
										}
									}
									else
									{
										if (!(propertyName == "strUserModeTipInfo"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											rgbKeyboardView_obj1_Bindings.Update_vm_strUserModeTipInfo(lightViewModel.strUserModeTipInfo, 0x40000000);
											return;
										}
									}
								}
								else
								{
									if (!(propertyName == "ColorPickerSupport"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										rgbKeyboardView_obj1_Bindings.Update_vm_ColorPickerSupport(lightViewModel.ColorPickerSupport, 0x40000000);
										return;
									}
								}
								break;
							}
							case 0x15:
								if (!(propertyName == "strkeyboardBrightness"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									rgbKeyboardView_obj1_Bindings.Update_vm_strkeyboardBrightness(lightViewModel.strkeyboardBrightness, 0x40000000);
									return;
								}
								break;
							case 0x1A:
								if (!(propertyName == "RectangleBlackColorSupport"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									rgbKeyboardView_obj1_Bindings.Update_vm_RectangleBlackColorSupport(lightViewModel.RectangleBlackColorSupport, 0x40000000);
									return;
								}
								break;
							case 0x1D:
								if (!(propertyName == "Keyboard_FourZone_TypeSupport"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									rgbKeyboardView_obj1_Bindings.Update_vm_Keyboard_FourZone_TypeSupport(lightViewModel.Keyboard_FourZone_TypeSupport, 0x40000000);
									return;
								}
								break;
							case 0x1F:
								if (!(propertyName == "Keyboard_MEZone_2nd_TypeSupport"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									rgbKeyboardView_obj1_Bindings.Update_vm_Keyboard_MEZone_2nd_TypeSupport(lightViewModel.Keyboard_MEZone_2nd_TypeSupport, 0x40000000);
									return;
								}
								break;
							default:
								return;
							}
						}
					}
				}

				// Token: 0x060036F4 RID: 14068 RVA: 0x00108CEC File Offset: 0x00106EEC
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

				// Token: 0x060036F5 RID: 14069 RVA: 0x00108D44 File Offset: 0x00106F44
				public void RegisterTwoWayListener_65(ToggleSwitch sourceObject)
				{
					sourceObject.RegisterPropertyChangedCallback(ToggleSwitch.IsOnProperty, delegate(DependencyObject sender, DependencyProperty prop)
					{
						RgbKeyboardView.RgbKeyboardView_obj1_Bindings rgbKeyboardView_obj1_Bindings = this.TryGetBindingObject();
						if (rgbKeyboardView_obj1_Bindings != null)
						{
							rgbKeyboardView_obj1_Bindings.UpdateTwoWay_65_IsOn();
						}
					});
				}

				// Token: 0x0400222C RID: 8748
				private WeakReference<RgbKeyboardView.RgbKeyboardView_obj1_Bindings> weakRefToBindingObj;

				// Token: 0x0400222D RID: 8749
				private LightViewModel cache_vm;
			}
		}
	}
}
