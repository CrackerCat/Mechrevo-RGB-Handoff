using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Timers;
using LightingModel;
using MyECIO;

namespace MyControlCenter.MyRgbKeyboard
{
	// Token: 0x02000404 RID: 1028
	internal class SingleZone : HIDKeyboard
	{
		// Token: 0x06001726 RID: 5926 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public SingleZone(LM_Manager lm_Manger, string fwVersion)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001727 RID: 5927 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void CreateInstance_ControlBrigtnessEvent(object sender, EventArgs e)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001728 RID: 5928 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal byte Translate_EC_EffectIndex(RGBKB_Effect layoutEffect)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001729 RID: 5929 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int RGBValueToLevel(int value, string colorName = "", int BaseRGB_Value = 5, int MinBsse = 1)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600172A RID: 5930 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal void TranalteColorCellsRgbToLevel()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600172B RID: 5931 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal string GetEffectString(byte effect)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600172C RID: 5932 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override void InitalizeKeyboardEffect(bool unplug = false, bool runeffect = true)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600172D RID: 5933 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal override void SetACDCLight(bool unplug, uint aclevel, uint dclevel)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600172E RID: 5934 RVA: 0x00015EAA File Offset: 0x000140AA
		public override void AsyncWelcome()
		{
		}

		// Token: 0x0600172F RID: 5935 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override Task InitalizeWelcomeKeyboardEffect(RGBKB_PowerStatus power, bool IsAppExists, bool unplug = false)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001730 RID: 5936 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal override void SaveEffectData()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001731 RID: 5937 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override bool SetEffect(dynamic data)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001732 RID: 5938 RVA: 0x00012A56 File Offset: 0x00010C56
		public override bool SetWelcomeEffect(dynamic data)
		{
			return false;
		}

		// Token: 0x06001733 RID: 5939 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override void SetPowerStatus(RGBKB_PowerStatus powerstatus, byte logo_hinge_status = 0, string powerSwitchName = "PowerSwitch")
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001734 RID: 5940 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void SetPowerDisable_EC(bool enable)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001735 RID: 5941 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void SetBrightness_EC(uint level, bool syncEC)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001736 RID: 5942 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override void SetBrinessByScanCode(int scancode)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001737 RID: 5943 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private uint ConvertToLevel(BitArray bit)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001738 RID: 5944 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void UpdatedBrightness()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001739 RID: 5945 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override void UnPlugged()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600173A RID: 5946 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override void Plugged()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600173B RID: 5947 RVA: 0x00015EAA File Offset: 0x000140AA
		internal override void PluggedSetBrightness(uint brightness)
		{
		}

		// Token: 0x0600173C RID: 5948 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override void SetBrightness(uint level)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600173D RID: 5949 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void SetBrightness_Scancode(uint level)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600173E RID: 5950 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override uint GetBrightness()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600173F RID: 5951 RVA: 0x00015EAA File Offset: 0x000140AA
		public override void SetBrightness_ACDC(uint ACBrightness, uint DCBrighteness, bool saveACDC = true)
		{
		}

		// Token: 0x06001740 RID: 5952 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal override void SetBrightnessStrategy(byte brightness, bool saveACDC = true)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001741 RID: 5953 RVA: 0x00015EAA File Offset: 0x000140AA
		public override void RunWelcomeEffect()
		{
		}

		// Token: 0x06001742 RID: 5954 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override void RunEffct(byte saved = 0, byte control = 2)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001743 RID: 5955 RVA: 0x00015EAA File Offset: 0x000140AA
		public override void CloseAnimation()
		{
		}

		// Token: 0x06001744 RID: 5956 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override void Uninstall()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001745 RID: 5957 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetMonochromeIndex()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001746 RID: 5958 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetManualIndex1()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001747 RID: 5959 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetManualIndex2()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001748 RID: 5960 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetManualIndex3()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001749 RID: 5961 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetManualIndex4()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600174A RID: 5962 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetManualIndex5()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600174B RID: 5963 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetManualIndex6()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600174C RID: 5964 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetManualInterval()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600174D RID: 5965 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override int GetBreathingIndex()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600174E RID: 5966 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public override string GetDefaultData()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600174F RID: 5967 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private Task<SAVE_EC_LIGHTING_EFFECT_DATA> GetDefaultEffectData(int _monoIndex)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001750 RID: 5968 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private COLOR_CELL GetDefaultRGB()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001751 RID: 5969 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private COLOR_CELL GetEcDefaultRGB()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001752 RID: 5970 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private Task<COLOR_CELL> GetSavedDefaultRGB()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001753 RID: 5971 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void SetSavedDefaultRGB(COLOR_CELL _cell)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001754 RID: 5972 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void SetRGBColor(int R, int G, int B)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001755 RID: 5973 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void SetRGBLevel(int level_r, int level_g, int level_b)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001756 RID: 5974 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void StopRainbowMode()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001757 RID: 5975 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void StartRainbowMode()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001758 RID: 5976 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void InitManualMode()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001759 RID: 5977 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void StartManualMode()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600175A RID: 5978 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void StopManualMode()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600175B RID: 5979 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void _TimersTimer_Elapsed(object sender, ElapsedEventArgs e)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600175C RID: 5980 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void ManualMix(SAVE_EC_LIGHTING_EFFECT_DATA EcEffectData)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600175D RID: 5981 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private int GetManualColorIndex(int idx, SAVE_EC_LIGHTING_EFFECT_DATA EcEffectData)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600175E RID: 5982 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void StopBreathingMode()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600175F RID: 5983 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void StartBreathingMode(int BreathingColorIndex)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001760 RID: 5984 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void SetColorMode(SAVE_EC_LIGHTING_EFFECT_DATA _effect_data)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001761 RID: 5985 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void ReadECRAM(ushort Addr, ref ulong Value)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001762 RID: 5986 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void WriteECRAM(ushort Addr, ulong Value, [CallerMemberName] string memberName = "")
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001763 RID: 5987 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		// Note: this type is marked as 'beforefieldinit'.
		[MethodImpl(MethodImplOptions.NoInlining)]
		static SingleZone()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x04001F49 RID: 8009
		private string className;

		// Token: 0x04001F4A RID: 8010
		private MyEcCtrl EcCtrl;

		// Token: 0x04001F4B RID: 8011
		internal const string _SaveDefaultEffect = "DefaultEffect";

		// Token: 0x04001F4C RID: 8012
		internal const string _SaveDefaultRgbLevel = "DefaultRgbLevel";

		// Token: 0x04001F4D RID: 8013
		internal SAVE_EC_LIGHTING_EFFECT_DATA _DefaultEcEffectData;

		// Token: 0x04001F4E RID: 8014
		internal static SAVE_EC_LIGHTING_EFFECT_DATA _EcEffectData;

		// Token: 0x04001F4F RID: 8015
		internal const int RGB_LEVEL_SCALES = 0x32;

		// Token: 0x04001F50 RID: 8016
		internal const int RGB_LEVEL_MIN = 1;

		// Token: 0x04001F51 RID: 8017
		internal const int RGB_LEVEL_MAX = 0x32;

		// Token: 0x04001F52 RID: 8018
		internal const int RGB_VALUE_TO_LEVEL_RATIO = 5;

		// Token: 0x04001F53 RID: 8019
		internal const int MONOCHROME_COLOR_INDEX_MIN = 1;

		// Token: 0x04001F54 RID: 8020
		internal const int MONOCHROME_COLOR_INDEX_MAX = 0x1E;

		// Token: 0x04001F55 RID: 8021
		internal const int MANUAL_COLORS_COUNT = 6;

		// Token: 0x04001F56 RID: 8022
		internal static List<COLOR_CELL> m_color_cell;

		// Token: 0x04001F57 RID: 8023
		private COLOR_CELL EcDefaultRgb;

		// Token: 0x04001F58 RID: 8024
		private COLOR_CELL DefaultRgb;

		// Token: 0x04001F59 RID: 8025
		private COLOR_CELL SavedDefaultRgb;

		// Token: 0x04001F5A RID: 8026
		private static Timer _TimersTimer;

		// Token: 0x04001F5B RID: 8027
		private object timer_init_lock;

		// Token: 0x04001F5C RID: 8028
		private static bool timer_initialized;

		// Token: 0x04001F5D RID: 8029
		private static int m_Manual_colors_index;

		// Token: 0x04001F5E RID: 8030
		private static int projectid;

		// Token: 0x04001F5F RID: 8031
		private static string project;

		// Token: 0x04001F60 RID: 8032
		private object _colorLock;
	}
}
