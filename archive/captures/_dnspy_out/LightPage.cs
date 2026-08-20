using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using CCUWinUI.GallyIoc;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Navigation;
using WinRT;
using WinRT.CCUWinUIVtableClasses;
using WinUIGallery.Helpers;
using WinUIGallery.Models;
using WinUIGallery.Pages.Lighting.KeyBoard;
using WinUIGallery.Pages.Lighting.LightBar;
using WinUIGallery.Pages.Lighting.Logo;
using WinUIGallery.ViewModels;

namespace WinUIGallery.Pages
{
	// Token: 0x02000115 RID: 277
	[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
	[WinRTExposedType(typeof(WinUIGallery_Pages_Lighting_LightBar_SmartLightbarViewWinRTTypeDetails))]
	public sealed class LightPage : Page, IComponentConnector
	{
		// Token: 0x06001A1D RID: 6685 RVA: 0x0005B888 File Offset: 0x00059A88
		public LightPage()
		{
			this.InitializeComponent();
			this.vm = Ioc.Default.GetRequiredService<LightViewModel>();
			this.vm.IsActive = true;
			this.vm.dispatcherQueue = base.DispatcherQueue;
			base.DataContext = this.vm;
			this._backgroundService = Ioc.Default.GetRequiredService<IBackgroundService>();
		}

		// Token: 0x06001A1E RID: 6686 RVA: 0x0005B8EC File Offset: 0x00059AEC
		private void LightNav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
		{
			string name = (args.SelectedItem as NavigationViewItem).Name;
			this.Navigate(name);
		}

		// Token: 0x06001A1F RID: 6687 RVA: 0x0005B911 File Offset: 0x00059B11
		private void LightNav_Loaded(object sender, RoutedEventArgs e)
		{
		}

		// Token: 0x06001A20 RID: 6688 RVA: 0x0005B914 File Offset: 0x00059B14
		private void InitializeNavigation()
		{
			if (this.vm.Keyboard_IsSingleColorKeyboard)
			{
				this.LightNav.SelectedItem = this.SingleColorKBBL;
				return;
			}
			if (this.vm.Keyboard_SingleZone_TypeSupport)
			{
				this.LightNav.SelectedItem = this.SingleZoneKBBL;
				return;
			}
			if (this.vm.Keyboard_IsRgbKeyboard)
			{
				this.LightNav.SelectedItem = this.RgbKBBL;
				return;
			}
			if (this.vm.RGBLightbarTitle_Normal)
			{
				this.LightNav.SelectedItem = this.ECLightbar;
			}
		}

		// Token: 0x06001A21 RID: 6689 RVA: 0x0005B99C File Offset: 0x00059B9C
		private void Navigate(string name)
		{
			if (name == "SingleColorKBBL")
			{
				if (!(this.LightNavFrame.Content is SingleColorKeyboardView))
				{
					this.LightNavFrame.Navigate(typeof(SingleColorKeyboardView));
					return;
				}
			}
			else if (name == "SingleZoneKBBL")
			{
				if (!(this.LightNavFrame.Content is SingleZoneKeyboardView))
				{
					this.LightNavFrame.Navigate(typeof(SingleZoneKeyboardView));
					return;
				}
			}
			else if (name == "RgbKBBL")
			{
				if (!(this.LightNavFrame.Content is RgbKeyboardView))
				{
					this.LightNavFrame.Navigate(typeof(RgbKeyboardView));
					return;
				}
			}
			else if (name == "ECLightbar" || name == "ECLightbar_IDM")
			{
				if (!(this.LightNavFrame.Content is ECLightbarView))
				{
					this.LightNavFrame.Navigate(typeof(ECLightbarView));
					return;
				}
			}
			else if (name == "SmartLightbar" || name == "SmartLightbar_IDM")
			{
				if (!(this.LightNavFrame.Content is SmartLightbarView))
				{
					this.LightNavFrame.Navigate(typeof(SmartLightbarView));
					return;
				}
			}
			else if (name == "SmartLightbar_IDZ_Sync")
			{
				if (!(this.LightNavFrame.Content is SmartLightbar_IDZ_SyncView))
				{
					this.LightNavFrame.Navigate(typeof(SmartLightbar_IDZ_SyncView));
					return;
				}
			}
			else if (name == "SmartLightbar_IDB" || name == "SmartLightbar_IDZ" || name == "SmartLightbar_IDX")
			{
				if (!(this.LightNavFrame.Content is SmartLightbarIDZTabItem))
				{
					this.LightNavFrame.Navigate(typeof(SmartLightbarIDZTabItem));
					return;
				}
			}
			else if (name == "SmartLightbar_LOGO")
			{
				if (!(this.LightNavFrame.Content is SmartLightbarIDZ_Logo_View))
				{
					this.LightNavFrame.Navigate(typeof(SmartLightbarIDZ_Logo_View));
					return;
				}
			}
			else if (name == "SmartLightbar_OneWiredLOGO")
			{
				if (!(this.LightNavFrame.Content is SmartLightbarIDB_Logo_View))
				{
					this.LightNavFrame.Navigate(typeof(SmartLightbarIDB_Logo_View));
					return;
				}
			}
			else if (name == "CustomLightbar" && !(this.LightNavFrame.Content is SmartLightbar_UserModeView))
			{
				this.LightNavFrame.Navigate(typeof(SmartLightbar_UserModeView));
			}
		}

		// Token: 0x06001A22 RID: 6690 RVA: 0x0005BC10 File Offset: 0x00059E10
		protected override void OnNavigatedTo(NavigationEventArgs e)
		{
			TopicSendToServerQueue.Queue(new List<TopicSendInfo>
			{
				new TopicSendInfo("Setting/Control", new
				{
					Action = SettingAciton.GETSTATUS.ToString()
				}, false, null),
				new TopicSendInfo("Keyboard/Ctrl", new
				{
					Action = "GETSTATUS"
				}, false, null),
				new TopicSendInfo("Customize/Control", new
				{
					Action = SupportAction.GETSUPPORT.ToString()
				}, false, null),
				new TopicSendInfo("HidLightbar/Ctrl", new
				{
					Action = "GETSTATUS"
				}, false, null)
			});
		}

		// Token: 0x06001A23 RID: 6691 RVA: 0x0005BCAC File Offset: 0x00059EAC
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public void InitializeComponent()
		{
			if (this._contentLoaded)
			{
				return;
			}
			this._contentLoaded = true;
			Uri uri = new Uri("ms-appx:///Pages/LightPage.xaml");
			Application.LoadComponent(this, uri, ComponentResourceLocation.Application);
		}

		// Token: 0x06001A24 RID: 6692 RVA: 0x0005BCDC File Offset: 0x00059EDC
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public void Connect(int connectionId, object target)
		{
			switch (connectionId)
			{
			case 2:
				this.LightNav = target.As<NavigationView>();
				this.LightNav.Loaded += this.LightNav_Loaded;
				this.LightNav.SelectionChanged += this.LightNav_SelectionChanged;
				break;
			case 3:
				this.SingleColorKBBL = target.As<NavigationViewItem>();
				break;
			case 4:
				this.SingleZoneKBBL = target.As<NavigationViewItem>();
				break;
			case 5:
				this.RgbKBBL = target.As<NavigationViewItem>();
				break;
			case 6:
				this.ECLightbar = target.As<NavigationViewItem>();
				break;
			case 7:
				this.ECLightbar_IDM = target.As<NavigationViewItem>();
				break;
			case 8:
				this.SmartLightbar = target.As<NavigationViewItem>();
				break;
			case 9:
				this.SmartLightbar_IDM = target.As<NavigationViewItem>();
				break;
			case 0xA:
				this.SmartLightbar_IDZ_Sync = target.As<NavigationViewItem>();
				break;
			case 0xB:
				this.SmartLightbar_IDB = target.As<NavigationViewItem>();
				break;
			case 0xC:
				this.SmartLightbar_IDZ = target.As<NavigationViewItem>();
				break;
			case 0xD:
				this.SmartLightbar_IDX = target.As<NavigationViewItem>();
				break;
			case 0xE:
				this.SmartLightbar_LOGO = target.As<NavigationViewItem>();
				break;
			case 0xF:
				this.SmartLightbar_OneWiredLOGO = target.As<NavigationViewItem>();
				break;
			case 0x10:
				this.CustomLightbar = target.As<NavigationViewItem>();
				break;
			case 0x11:
				this.LightNavFrame = target.As<Frame>();
				break;
			}
			this._contentLoaded = true;
		}

		// Token: 0x06001A25 RID: 6693 RVA: 0x0005BE5C File Offset: 0x0005A05C
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		public IComponentConnector GetBindingConnector(int connectionId, object target)
		{
			IComponentConnector componentConnector = null;
			if (connectionId == 1)
			{
				FrameworkElement frameworkElement = (Page)target;
				LightPage.LightPage_obj1_Bindings lightPage_obj1_Bindings = new LightPage.LightPage_obj1_Bindings();
				componentConnector = lightPage_obj1_Bindings;
				lightPage_obj1_Bindings.SetDataRoot(this);
				this.Bindings = lightPage_obj1_Bindings;
				frameworkElement.Loading += lightPage_obj1_Bindings.Loading;
			}
			return componentConnector;
		}

		// Token: 0x040009ED RID: 2541
		private LightViewModel vm;

		// Token: 0x040009EE RID: 2542
		private IBackgroundService _backgroundService;

		// Token: 0x040009EF RID: 2543
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationView LightNav;

		// Token: 0x040009F0 RID: 2544
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SingleColorKBBL;

		// Token: 0x040009F1 RID: 2545
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SingleZoneKBBL;

		// Token: 0x040009F2 RID: 2546
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem RgbKBBL;

		// Token: 0x040009F3 RID: 2547
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem ECLightbar;

		// Token: 0x040009F4 RID: 2548
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem ECLightbar_IDM;

		// Token: 0x040009F5 RID: 2549
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SmartLightbar;

		// Token: 0x040009F6 RID: 2550
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SmartLightbar_IDM;

		// Token: 0x040009F7 RID: 2551
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SmartLightbar_IDZ_Sync;

		// Token: 0x040009F8 RID: 2552
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SmartLightbar_IDB;

		// Token: 0x040009F9 RID: 2553
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SmartLightbar_IDZ;

		// Token: 0x040009FA RID: 2554
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SmartLightbar_IDX;

		// Token: 0x040009FB RID: 2555
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SmartLightbar_LOGO;

		// Token: 0x040009FC RID: 2556
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem SmartLightbar_OneWiredLOGO;

		// Token: 0x040009FD RID: 2557
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private NavigationViewItem CustomLightbar;

		// Token: 0x040009FE RID: 2558
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private Frame LightNavFrame;

		// Token: 0x040009FF RID: 2559
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private bool _contentLoaded;

		// Token: 0x04000A00 RID: 2560
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private LightPage.ILightPage_Bindings Bindings;

		// Token: 0x020002F3 RID: 755
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		private interface ILightPage_Bindings
		{
			// Token: 0x060029F8 RID: 10744
			void Initialize();

			// Token: 0x060029F9 RID: 10745
			void Update();

			// Token: 0x060029FA RID: 10746
			void StopTracking();

			// Token: 0x060029FB RID: 10747
			void DisconnectUnloadedObject(int connectionId);
		}

		// Token: 0x020002F4 RID: 756
		private interface ILightPage_BindingsScopeConnector
		{
			// Token: 0x17000868 RID: 2152
			// (get) Token: 0x060029FC RID: 10748
			// (set) Token: 0x060029FD RID: 10749
			WeakReference Parent { get; set; }

			// Token: 0x060029FE RID: 10750
			bool ContainsElement(int connectionId);

			// Token: 0x060029FF RID: 10751
			void RegisterForElementConnection(int connectionId, IComponentConnector connector);
		}

		// Token: 0x020002F5 RID: 757
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		private static class XamlBindingSetters
		{
			// Token: 0x06002A00 RID: 10752 RVA: 0x000C949E File Offset: 0x000C769E
			public static void Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(ContentControl obj, object value, string targetNullValue)
			{
				if (value == null && targetNullValue != null)
				{
					value = XamlBindingHelper.ConvertValue(typeof(object), targetNullValue);
				}
				obj.Content = value;
			}

			// Token: 0x06002A01 RID: 10753 RVA: 0x000C94BF File Offset: 0x000C76BF
			public static void Set_Microsoft_UI_Xaml_Controls_NavigationViewItemBase_IsSelected(NavigationViewItemBase obj, bool value)
			{
				obj.IsSelected = value;
			}

			// Token: 0x06002A02 RID: 10754 RVA: 0x000C94C8 File Offset: 0x000C76C8
			public static void Set_Microsoft_UI_Xaml_UIElement_Visibility(UIElement obj, Visibility value)
			{
				obj.Visibility = value;
			}
		}

		// Token: 0x020002F6 RID: 758
		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
		[DebuggerNonUserCode]
		[WinRTRuntimeClassName("Microsoft.UI.Xaml.Markup.IComponentConnector")]
		[WinRTExposedType(typeof(CCUWinUI_Controls_TurboSubModePicker_TurboSubModePicker_obj1_BindingsWinRTTypeDetails))]
		private class LightPage_obj1_Bindings : IComponentConnector, LightPage.ILightPage_Bindings
		{
			// Token: 0x06002A03 RID: 10755 RVA: 0x000C94D1 File Offset: 0x000C76D1
			public LightPage_obj1_Bindings()
			{
				this.bindingsTracking = new LightPage.LightPage_obj1_Bindings.LightPage_obj1_BindingsTracking(this);
			}

			// Token: 0x06002A04 RID: 10756 RVA: 0x000C94E8 File Offset: 0x000C76E8
			public void Connect(int connectionId, object target)
			{
				switch (connectionId)
				{
				case 3:
					this.obj3 = target.As<NavigationViewItem>();
					return;
				case 4:
					this.obj4 = target.As<NavigationViewItem>();
					return;
				case 5:
					this.obj5 = target.As<NavigationViewItem>();
					return;
				case 6:
					this.obj6 = target.As<NavigationViewItem>();
					return;
				case 7:
					this.obj7 = target.As<NavigationViewItem>();
					return;
				case 8:
					this.obj8 = target.As<NavigationViewItem>();
					return;
				case 9:
					this.obj9 = target.As<NavigationViewItem>();
					return;
				case 0xA:
					this.obj10 = target.As<NavigationViewItem>();
					return;
				case 0xB:
					this.obj11 = target.As<NavigationViewItem>();
					return;
				case 0xC:
					this.obj12 = target.As<NavigationViewItem>();
					return;
				case 0xD:
					this.obj13 = target.As<NavigationViewItem>();
					return;
				case 0xE:
					this.obj14 = target.As<NavigationViewItem>();
					return;
				case 0xF:
					this.obj15 = target.As<NavigationViewItem>();
					return;
				case 0x10:
					this.obj16 = target.As<NavigationViewItem>();
					return;
				default:
					return;
				}
			}

			// Token: 0x06002A05 RID: 10757 RVA: 0x000C95EB File Offset: 0x000C77EB
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			public IComponentConnector GetBindingConnector(int connectionId, object target)
			{
				return null;
			}

			// Token: 0x06002A06 RID: 10758 RVA: 0x000C95EE File Offset: 0x000C77EE
			public void Initialize()
			{
				if (!this.initialized)
				{
					this.Update();
				}
			}

			// Token: 0x06002A07 RID: 10759 RVA: 0x000C95FE File Offset: 0x000C77FE
			public void Update()
			{
				this.Update_(this.dataRoot, int.MinValue);
				this.initialized = true;
			}

			// Token: 0x06002A08 RID: 10760 RVA: 0x000C9618 File Offset: 0x000C7818
			public void StopTracking()
			{
				this.bindingsTracking.ReleaseAllListeners();
				this.initialized = false;
			}

			// Token: 0x06002A09 RID: 10761 RVA: 0x000C962C File Offset: 0x000C782C
			public void DisconnectUnloadedObject(int connectionId)
			{
				throw new ArgumentException("No unloadable elements to disconnect.");
			}

			// Token: 0x06002A0A RID: 10762 RVA: 0x000C9638 File Offset: 0x000C7838
			public bool SetDataRoot(object newDataRoot)
			{
				this.bindingsTracking.ReleaseAllListeners();
				if (newDataRoot != null)
				{
					this.dataRoot = newDataRoot.As<LightPage>();
					return true;
				}
				return false;
			}

			// Token: 0x06002A0B RID: 10763 RVA: 0x000C9657 File Offset: 0x000C7857
			public void Activated(object obj, WindowActivatedEventArgs data)
			{
				this.Initialize();
			}

			// Token: 0x06002A0C RID: 10764 RVA: 0x000C965F File Offset: 0x000C785F
			public void Loading(FrameworkElement src, object data)
			{
				this.Initialize();
			}

			// Token: 0x06002A0D RID: 10765 RVA: 0x000C9667 File Offset: 0x000C7867
			private void Update_(LightPage obj, int phase)
			{
				if (obj != null && (phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm(obj.vm, phase);
				}
			}

			// Token: 0x06002A0E RID: 10766 RVA: 0x000C9688 File Offset: 0x000C7888
			private void Update_vm(LightViewModel obj, int phase)
			{
				this.bindingsTracking.UpdateChildListeners_vm(obj);
				if (obj != null && (phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_strKBLight(obj.strKBLight, phase);
					this.Update_vm_Keyboard_IsSingleColorKeyboard(obj.Keyboard_IsSingleColorKeyboard, phase);
					this.Update_vm_Keyboard_SingleZone_TypeSupport(obj.Keyboard_SingleZone_TypeSupport, phase);
					this.Update_vm_Keyboard_IsRgbKeyboard(obj.Keyboard_IsRgbKeyboard, phase);
					this.Update_vm_strLightBar(obj.strLightBar, phase);
					this.Update_vm_RGBLightbarTitle_Normal(obj.RGBLightbarTitle_Normal, phase);
					this.Update_vm_RGBLightbarTitle_IDM(obj.RGBLightbarTitle_IDM, phase);
					this.Update_vm_HidLightbarTitle_Normal(obj.HidLightbarTitle_Normal, phase);
					this.Update_vm_strLightBarAtmospheric(obj.strLightBarAtmospheric, phase);
					this.Update_vm_HidLightbarTitle_IDM(obj.HidLightbarTitle_IDM, phase);
					this.Update_vm_strLBSync(obj.strLBSync, phase);
					this.Update_vm_HidLightbarTitle_IDZ(obj.HidLightbarTitle_IDZ, phase);
					this.Update_vm_strLBEach(obj.strLBEach, phase);
					this.Update_vm_HidLightbarTitle_IDB(obj.HidLightbarTitle_IDB, phase);
					this.Update_vm_HidLightbarTitle_IDX(obj.HidLightbarTitle_IDX, phase);
					this.Update_vm_strLBLogo(obj.strLBLogo, phase);
					this.Update_vm_HidLightbarTitle_Logo(obj.HidLightbarTitle_Logo, phase);
					this.Update_vm_HidLightbarTitle_OneWire(obj.HidLightbarTitle_OneWire, phase);
					this.Update_vm_strUserMode(obj.strUserMode, phase);
					this.Update_vm_HidLightbarCustomMode(obj.HidLightbarCustomMode, phase);
				}
			}

			// Token: 0x06002A0F RID: 10767 RVA: 0x000C97B7 File Offset: 0x000C79B7
			private void Update_vm_strKBLight(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj3, obj, null);
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj4, obj, null);
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj5, obj, null);
				}
			}

			// Token: 0x06002A10 RID: 10768 RVA: 0x000C97E9 File Offset: 0x000C79E9
			private void Update_vm_Keyboard_IsSingleColorKeyboard(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_Keyboard_IsSingleColorKeyboard_Cast_Keyboard_IsSingleColorKeyboard_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_NavigationViewItemBase_IsSelected(this.obj3, obj);
				}
			}

			// Token: 0x06002A11 RID: 10769 RVA: 0x000C9817 File Offset: 0x000C7A17
			private void Update_vm_Keyboard_IsSingleColorKeyboard_Cast_Keyboard_IsSingleColorKeyboard_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj3, obj);
				}
			}

			// Token: 0x06002A12 RID: 10770 RVA: 0x000C982E File Offset: 0x000C7A2E
			private void Update_vm_Keyboard_SingleZone_TypeSupport(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_Keyboard_SingleZone_TypeSupport_Cast_Keyboard_SingleZone_TypeSupport_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_NavigationViewItemBase_IsSelected(this.obj4, obj);
				}
			}

			// Token: 0x06002A13 RID: 10771 RVA: 0x000C985C File Offset: 0x000C7A5C
			private void Update_vm_Keyboard_SingleZone_TypeSupport_Cast_Keyboard_SingleZone_TypeSupport_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj4, obj);
				}
			}

			// Token: 0x06002A14 RID: 10772 RVA: 0x000C9873 File Offset: 0x000C7A73
			private void Update_vm_Keyboard_IsRgbKeyboard(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_Keyboard_IsRgbKeyboard_Cast_Keyboard_IsRgbKeyboard_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_NavigationViewItemBase_IsSelected(this.obj5, obj);
				}
			}

			// Token: 0x06002A15 RID: 10773 RVA: 0x000C98A1 File Offset: 0x000C7AA1
			private void Update_vm_Keyboard_IsRgbKeyboard_Cast_Keyboard_IsRgbKeyboard_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj5, obj);
				}
			}

			// Token: 0x06002A16 RID: 10774 RVA: 0x000C98B8 File Offset: 0x000C7AB8
			private void Update_vm_strLightBar(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj6, obj, null);
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj7, obj, null);
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj8, obj, null);
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj13, obj, null);
				}
			}

			// Token: 0x06002A17 RID: 10775 RVA: 0x000C98F7 File Offset: 0x000C7AF7
			private void Update_vm_RGBLightbarTitle_Normal(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_RGBLightbarTitle_Normal_Cast_RGBLightbarTitle_Normal_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A18 RID: 10776 RVA: 0x000C9910 File Offset: 0x000C7B10
			private void Update_vm_RGBLightbarTitle_Normal_Cast_RGBLightbarTitle_Normal_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj6, obj);
				}
			}

			// Token: 0x06002A19 RID: 10777 RVA: 0x000C9927 File Offset: 0x000C7B27
			private void Update_vm_RGBLightbarTitle_IDM(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_RGBLightbarTitle_IDM_Cast_RGBLightbarTitle_IDM_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A1A RID: 10778 RVA: 0x000C9940 File Offset: 0x000C7B40
			private void Update_vm_RGBLightbarTitle_IDM_Cast_RGBLightbarTitle_IDM_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj7, obj);
				}
			}

			// Token: 0x06002A1B RID: 10779 RVA: 0x000C9957 File Offset: 0x000C7B57
			private void Update_vm_HidLightbarTitle_Normal(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_HidLightbarTitle_Normal_Cast_HidLightbarTitle_Normal_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A1C RID: 10780 RVA: 0x000C9970 File Offset: 0x000C7B70
			private void Update_vm_HidLightbarTitle_Normal_Cast_HidLightbarTitle_Normal_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj8, obj);
				}
			}

			// Token: 0x06002A1D RID: 10781 RVA: 0x000C9987 File Offset: 0x000C7B87
			private void Update_vm_strLightBarAtmospheric(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj9, obj, null);
				}
			}

			// Token: 0x06002A1E RID: 10782 RVA: 0x000C999F File Offset: 0x000C7B9F
			private void Update_vm_HidLightbarTitle_IDM(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_HidLightbarTitle_IDM_Cast_HidLightbarTitle_IDM_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A1F RID: 10783 RVA: 0x000C99B8 File Offset: 0x000C7BB8
			private void Update_vm_HidLightbarTitle_IDM_Cast_HidLightbarTitle_IDM_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj9, obj);
				}
			}

			// Token: 0x06002A20 RID: 10784 RVA: 0x000C99CF File Offset: 0x000C7BCF
			private void Update_vm_strLBSync(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj10, obj, null);
				}
			}

			// Token: 0x06002A21 RID: 10785 RVA: 0x000C99E7 File Offset: 0x000C7BE7
			private void Update_vm_HidLightbarTitle_IDZ(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_HidLightbarTitle_IDZ_Cast_HidLightbarTitle_IDZ_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A22 RID: 10786 RVA: 0x000C9A00 File Offset: 0x000C7C00
			private void Update_vm_HidLightbarTitle_IDZ_Cast_HidLightbarTitle_IDZ_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj10, obj);
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj12, obj);
				}
			}

			// Token: 0x06002A23 RID: 10787 RVA: 0x000C9A23 File Offset: 0x000C7C23
			private void Update_vm_strLBEach(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj11, obj, null);
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj12, obj, null);
				}
			}

			// Token: 0x06002A24 RID: 10788 RVA: 0x000C9A48 File Offset: 0x000C7C48
			private void Update_vm_HidLightbarTitle_IDB(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_HidLightbarTitle_IDB_Cast_HidLightbarTitle_IDB_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A25 RID: 10789 RVA: 0x000C9A61 File Offset: 0x000C7C61
			private void Update_vm_HidLightbarTitle_IDB_Cast_HidLightbarTitle_IDB_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj11, obj);
				}
			}

			// Token: 0x06002A26 RID: 10790 RVA: 0x000C9A78 File Offset: 0x000C7C78
			private void Update_vm_HidLightbarTitle_IDX(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_HidLightbarTitle_IDX_Cast_HidLightbarTitle_IDX_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A27 RID: 10791 RVA: 0x000C9A91 File Offset: 0x000C7C91
			private void Update_vm_HidLightbarTitle_IDX_Cast_HidLightbarTitle_IDX_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj13, obj);
				}
			}

			// Token: 0x06002A28 RID: 10792 RVA: 0x000C9AA8 File Offset: 0x000C7CA8
			private void Update_vm_strLBLogo(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj14, obj, null);
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj15, obj, null);
				}
			}

			// Token: 0x06002A29 RID: 10793 RVA: 0x000C9ACD File Offset: 0x000C7CCD
			private void Update_vm_HidLightbarTitle_Logo(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_HidLightbarTitle_Logo_Cast_HidLightbarTitle_Logo_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A2A RID: 10794 RVA: 0x000C9AE6 File Offset: 0x000C7CE6
			private void Update_vm_HidLightbarTitle_Logo_Cast_HidLightbarTitle_Logo_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj14, obj);
				}
			}

			// Token: 0x06002A2B RID: 10795 RVA: 0x000C9AFD File Offset: 0x000C7CFD
			private void Update_vm_HidLightbarTitle_OneWire(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_HidLightbarTitle_OneWire_Cast_HidLightbarTitle_OneWire_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A2C RID: 10796 RVA: 0x000C9B16 File Offset: 0x000C7D16
			private void Update_vm_HidLightbarTitle_OneWire_Cast_HidLightbarTitle_OneWire_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj15, obj);
				}
			}

			// Token: 0x06002A2D RID: 10797 RVA: 0x000C9B2D File Offset: 0x000C7D2D
			private void Update_vm_strUserMode(string obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_ContentControl_Content(this.obj16, obj, null);
				}
			}

			// Token: 0x06002A2E RID: 10798 RVA: 0x000C9B45 File Offset: 0x000C7D45
			private void Update_vm_HidLightbarCustomMode(bool obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					this.Update_vm_HidLightbarCustomMode_Cast_HidLightbarCustomMode_To_Visibility(obj ? Visibility.Visible : Visibility.Collapsed, phase);
				}
			}

			// Token: 0x06002A2F RID: 10799 RVA: 0x000C9B5E File Offset: 0x000C7D5E
			private void Update_vm_HidLightbarCustomMode_Cast_HidLightbarCustomMode_To_Visibility(Visibility obj, int phase)
			{
				if ((phase & -0x3FFFFFFF) != 0)
				{
					LightPage.XamlBindingSetters.Set_Microsoft_UI_Xaml_UIElement_Visibility(this.obj16, obj);
				}
			}

			// Token: 0x04001AC0 RID: 6848
			private LightPage dataRoot;

			// Token: 0x04001AC1 RID: 6849
			private bool initialized;

			// Token: 0x04001AC2 RID: 6850
			private const int NOT_PHASED = -0x80000000;

			// Token: 0x04001AC3 RID: 6851
			private const int DATA_CHANGED = 0x40000000;

			// Token: 0x04001AC4 RID: 6852
			private NavigationViewItem obj3;

			// Token: 0x04001AC5 RID: 6853
			private NavigationViewItem obj4;

			// Token: 0x04001AC6 RID: 6854
			private NavigationViewItem obj5;

			// Token: 0x04001AC7 RID: 6855
			private NavigationViewItem obj6;

			// Token: 0x04001AC8 RID: 6856
			private NavigationViewItem obj7;

			// Token: 0x04001AC9 RID: 6857
			private NavigationViewItem obj8;

			// Token: 0x04001ACA RID: 6858
			private NavigationViewItem obj9;

			// Token: 0x04001ACB RID: 6859
			private NavigationViewItem obj10;

			// Token: 0x04001ACC RID: 6860
			private NavigationViewItem obj11;

			// Token: 0x04001ACD RID: 6861
			private NavigationViewItem obj12;

			// Token: 0x04001ACE RID: 6862
			private NavigationViewItem obj13;

			// Token: 0x04001ACF RID: 6863
			private NavigationViewItem obj14;

			// Token: 0x04001AD0 RID: 6864
			private NavigationViewItem obj15;

			// Token: 0x04001AD1 RID: 6865
			private NavigationViewItem obj16;

			// Token: 0x04001AD2 RID: 6866
			private LightPage.LightPage_obj1_Bindings.LightPage_obj1_BindingsTracking bindingsTracking;

			// Token: 0x02000474 RID: 1140
			[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2506")]
			[DebuggerNonUserCode]
			private class LightPage_obj1_BindingsTracking
			{
				// Token: 0x06003586 RID: 13702 RVA: 0x000FDBC1 File Offset: 0x000FBDC1
				public LightPage_obj1_BindingsTracking(LightPage.LightPage_obj1_Bindings obj)
				{
					this.weakRefToBindingObj = new WeakReference<LightPage.LightPage_obj1_Bindings>(obj);
				}

				// Token: 0x06003587 RID: 13703 RVA: 0x000FDBD8 File Offset: 0x000FBDD8
				public LightPage.LightPage_obj1_Bindings TryGetBindingObject()
				{
					LightPage.LightPage_obj1_Bindings lightPage_obj1_Bindings = null;
					if (this.weakRefToBindingObj != null)
					{
						this.weakRefToBindingObj.TryGetTarget(out lightPage_obj1_Bindings);
						if (lightPage_obj1_Bindings == null)
						{
							this.weakRefToBindingObj = null;
							this.ReleaseAllListeners();
						}
					}
					return lightPage_obj1_Bindings;
				}

				// Token: 0x06003588 RID: 13704 RVA: 0x000FDC0E File Offset: 0x000FBE0E
				public void ReleaseAllListeners()
				{
					this.UpdateChildListeners_vm(null);
				}

				// Token: 0x06003589 RID: 13705 RVA: 0x000FDC18 File Offset: 0x000FBE18
				public void PropertyChanged_vm(object sender, PropertyChangedEventArgs e)
				{
					LightPage.LightPage_obj1_Bindings lightPage_obj1_Bindings = this.TryGetBindingObject();
					if (lightPage_obj1_Bindings != null)
					{
						string propertyName = e.PropertyName;
						LightViewModel lightViewModel = sender as LightViewModel;
						if (string.IsNullOrEmpty(propertyName))
						{
							if (lightViewModel != null)
							{
								lightPage_obj1_Bindings.Update_vm_strKBLight(lightViewModel.strKBLight, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_Keyboard_IsSingleColorKeyboard(lightViewModel.Keyboard_IsSingleColorKeyboard, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_Keyboard_SingleZone_TypeSupport(lightViewModel.Keyboard_SingleZone_TypeSupport, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_Keyboard_IsRgbKeyboard(lightViewModel.Keyboard_IsRgbKeyboard, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_strLightBar(lightViewModel.strLightBar, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_RGBLightbarTitle_Normal(lightViewModel.RGBLightbarTitle_Normal, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_RGBLightbarTitle_IDM(lightViewModel.RGBLightbarTitle_IDM, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_Normal(lightViewModel.HidLightbarTitle_Normal, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_strLightBarAtmospheric(lightViewModel.strLightBarAtmospheric, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_IDM(lightViewModel.HidLightbarTitle_IDM, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_strLBSync(lightViewModel.strLBSync, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_IDZ(lightViewModel.HidLightbarTitle_IDZ, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_strLBEach(lightViewModel.strLBEach, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_IDB(lightViewModel.HidLightbarTitle_IDB, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_IDX(lightViewModel.HidLightbarTitle_IDX, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_strLBLogo(lightViewModel.strLBLogo, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_Logo(lightViewModel.HidLightbarTitle_Logo, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_OneWire(lightViewModel.HidLightbarTitle_OneWire, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_strUserMode(lightViewModel.strUserMode, 0x40000000);
								lightPage_obj1_Bindings.Update_vm_HidLightbarCustomMode(lightViewModel.HidLightbarCustomMode, 0x40000000);
								return;
							}
						}
						else if (propertyName != null)
						{
							int length = propertyName.Length;
							switch (length)
							{
							case 9:
							{
								char c = propertyName[5];
								if (c != 'E')
								{
									if (c != 'L')
									{
										if (c != 'S')
										{
											return;
										}
										if (!(propertyName == "strLBSync"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_strLBSync(lightViewModel.strLBSync, 0x40000000);
											return;
										}
									}
									else
									{
										if (!(propertyName == "strLBLogo"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_strLBLogo(lightViewModel.strLBLogo, 0x40000000);
											return;
										}
									}
								}
								else
								{
									if (!(propertyName == "strLBEach"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										lightPage_obj1_Bindings.Update_vm_strLBEach(lightViewModel.strLBEach, 0x40000000);
										return;
									}
								}
								break;
							}
							case 0xA:
								if (!(propertyName == "strKBLight"))
								{
									return;
								}
								if (lightViewModel != null)
								{
									lightPage_obj1_Bindings.Update_vm_strKBLight(lightViewModel.strKBLight, 0x40000000);
									return;
								}
								break;
							case 0xB:
							{
								char c = propertyName[3];
								if (c != 'L')
								{
									if (c != 'U')
									{
										return;
									}
									if (!(propertyName == "strUserMode"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										lightPage_obj1_Bindings.Update_vm_strUserMode(lightViewModel.strUserMode, 0x40000000);
										return;
									}
								}
								else
								{
									if (!(propertyName == "strLightBar"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										lightPage_obj1_Bindings.Update_vm_strLightBar(lightViewModel.strLightBar, 0x40000000);
										return;
									}
								}
								break;
							}
							default:
								switch (length)
								{
								case 0x14:
								{
									char c = propertyName[0x13];
									if (c <= 'M')
									{
										if (c != 'B')
										{
											if (c != 'M')
											{
												return;
											}
											if (!(propertyName == "RGBLightbarTitle_IDM"))
											{
												if (!(propertyName == "HidLightbarTitle_IDM"))
												{
													return;
												}
												if (lightViewModel != null)
												{
													lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_IDM(lightViewModel.HidLightbarTitle_IDM, 0x40000000);
													return;
												}
											}
											else if (lightViewModel != null)
											{
												lightPage_obj1_Bindings.Update_vm_RGBLightbarTitle_IDM(lightViewModel.RGBLightbarTitle_IDM, 0x40000000);
												return;
											}
										}
										else
										{
											if (!(propertyName == "HidLightbarTitle_IDB"))
											{
												return;
											}
											if (lightViewModel != null)
											{
												lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_IDB(lightViewModel.HidLightbarTitle_IDB, 0x40000000);
												return;
											}
										}
									}
									else if (c != 'X')
									{
										if (c != 'Z')
										{
											return;
										}
										if (!(propertyName == "HidLightbarTitle_IDZ"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_IDZ(lightViewModel.HidLightbarTitle_IDZ, 0x40000000);
											return;
										}
									}
									else
									{
										if (!(propertyName == "HidLightbarTitle_IDX"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_IDX(lightViewModel.HidLightbarTitle_IDX, 0x40000000);
											return;
										}
									}
									break;
								}
								case 0x15:
								{
									char c = propertyName[0xB];
									if (c != 'C')
									{
										if (c != 'T')
										{
											return;
										}
										if (!(propertyName == "HidLightbarTitle_Logo"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_Logo(lightViewModel.HidLightbarTitle_Logo, 0x40000000);
											return;
										}
									}
									else
									{
										if (!(propertyName == "HidLightbarCustomMode"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_HidLightbarCustomMode(lightViewModel.HidLightbarCustomMode, 0x40000000);
										}
									}
									break;
								}
								case 0x16:
								{
									char c = propertyName[0];
									if (c != 'K')
									{
										if (c != 's')
										{
											return;
										}
										if (!(propertyName == "strLightBarAtmospheric"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_strLightBarAtmospheric(lightViewModel.strLightBarAtmospheric, 0x40000000);
											return;
										}
									}
									else
									{
										if (!(propertyName == "Keyboard_IsRgbKeyboard"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_Keyboard_IsRgbKeyboard(lightViewModel.Keyboard_IsRgbKeyboard, 0x40000000);
											return;
										}
									}
									break;
								}
								case 0x17:
								{
									char c = propertyName[0];
									if (c != 'H')
									{
										if (c != 'R')
										{
											return;
										}
										if (!(propertyName == "RGBLightbarTitle_Normal"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_RGBLightbarTitle_Normal(lightViewModel.RGBLightbarTitle_Normal, 0x40000000);
											return;
										}
									}
									else
									{
										if (!(propertyName == "HidLightbarTitle_Normal"))
										{
											return;
										}
										if (lightViewModel != null)
										{
											lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_Normal(lightViewModel.HidLightbarTitle_Normal, 0x40000000);
											return;
										}
									}
									break;
								}
								case 0x18:
									if (!(propertyName == "HidLightbarTitle_OneWire"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										lightPage_obj1_Bindings.Update_vm_HidLightbarTitle_OneWire(lightViewModel.HidLightbarTitle_OneWire, 0x40000000);
										return;
									}
									break;
								case 0x19:
								case 0x1A:
								case 0x1B:
								case 0x1C:
								case 0x1D:
									break;
								case 0x1E:
									if (!(propertyName == "Keyboard_IsSingleColorKeyboard"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										lightPage_obj1_Bindings.Update_vm_Keyboard_IsSingleColorKeyboard(lightViewModel.Keyboard_IsSingleColorKeyboard, 0x40000000);
										return;
									}
									break;
								case 0x1F:
									if (!(propertyName == "Keyboard_SingleZone_TypeSupport"))
									{
										return;
									}
									if (lightViewModel != null)
									{
										lightPage_obj1_Bindings.Update_vm_Keyboard_SingleZone_TypeSupport(lightViewModel.Keyboard_SingleZone_TypeSupport, 0x40000000);
										return;
									}
									break;
								default:
									return;
								}
								break;
							}
						}
					}
				}

				// Token: 0x0600358A RID: 13706 RVA: 0x000FE1F0 File Offset: 0x000FC3F0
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

				// Token: 0x040021C4 RID: 8644
				private WeakReference<LightPage.LightPage_obj1_Bindings> weakRefToBindingObj;

				// Token: 0x040021C5 RID: 8645
				private LightViewModel cache_vm;
			}
		}
	}
}
