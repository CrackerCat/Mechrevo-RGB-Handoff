using System;
using System.Runtime.CompilerServices;
using \u0004\u0004\u0003\u0004\u0002\u0002\u0001\u0004\u0001\u0004\u0003\u0004\u0002\u0002;
using MyECIO;

namespace LightingModel
{
	// Token: 0x020000DD RID: 221
	internal class LM_EC_RGB : EC_SPEC, ILM_RGBKB
	{
		// Token: 0x060004DF RID: 1247 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_Init(string IsDefaultTool)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E0 RID: 1248 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_Init()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E1 RID: 1249 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_SetPower(RGBKB_PowerStatus PowerStatus, byte logo_hinge_status = 0, string powerSwitchName = "")
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E2 RID: 1250 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_GetPower()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E3 RID: 1251 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public RGBKB_Type ILM_RGBKB_GetRGBKeyboardType()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E4 RID: 1252 RVA: 0x0080B358 File Offset: 0x0080B358
		public string ILM_RGBKB_GetFirmwareVersion()
		{
			return \u0008\u0007\u0003\u0002\u0001\u0006\u0004\u0005\u0001\u0003.\u0003\u0018\u0013\u0016\u0019\u0014("");
		}

		// Token: 0x060004E5 RID: 1253 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_SetEffectALL(RGBKB_Mode layout_mode, RGBKB_Effect layout_effect, uint layout_light, uint layout_speed, RGBKB_Direction layout_direction, RGBKB_Color layout_color, RGBKB_NV_SAVE layout_save, int layout_backgroundcolor = 0, string layout_alphabet = null)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E6 RID: 1254 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_GetEffectALL(RGBKB_Mode layout_mode, ref RGBKB_Effect layout_effect, ref uint layout_light, ref uint layout_speed, ref RGBKB_Direction layout_direction, ref RGBKB_Color layout_color)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E7 RID: 1255 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_SetEffect(RGBKB_Mode layout_mode, RGBKB_Effect layout_effect)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E8 RID: 1256 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_GetEffect(RGBKB_Mode layout_mode, ref RGBKB_Effect layout_effect)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004E9 RID: 1257 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_SetBrighntess(uint layout_brightness)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004EA RID: 1258 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_GetBrighntess(ref uint layout_brightness)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004EB RID: 1259 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_SetSpeed(uint layout_speed)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004EC RID: 1260 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_SetDirection(uint layout_direction)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004ED RID: 1261 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_SetColor(RGBKB_Mode layout_mode, RGBKB_Effect layout_effect, RGBKB_Color layout_color)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004EE RID: 1262 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool ILM_RGBKB_SaveLightingLevel(uint layout_light)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004EF RID: 1263 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte GetProjectID()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060004F0 RID: 1264 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public LM_EC_RGB()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0400089B RID: 2203
		private MyEcCtrl EcCtrl;

		// Token: 0x0400089C RID: 2204
		private RGBKB_Type m_EC_KB_Type;

		// Token: 0x0400089D RID: 2205
		private byte m_Project_ID;
	}
}
