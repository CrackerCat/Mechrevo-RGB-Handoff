using System;
using System.Management;
using System.Runtime.CompilerServices;
using System.Threading;
using MyECIO;

namespace MyControlCenter
{
	// Token: 0x02000398 RID: 920
	internal class WMIEC
	{
		// Token: 0x1700037B RID: 891
		// (get) Token: 0x06001478 RID: 5240 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		public static WMIEC Instance
		{
			[MethodImpl(MethodImplOptions.NoInlining)]
			get
			{
				throw new Exception("Runtime exception");
			}
		}

		// Token: 0x06001479 RID: 5241 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		private WMIEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x1700037C RID: 892
		// (get) Token: 0x0600147A RID: 5242 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		public static ManagementObject CreateInstance
		{
			[MethodImpl(MethodImplOptions.NoInlining)]
			get
			{
				throw new Exception("Runtime exception");
			}
		}

		// Token: 0x1700037D RID: 893
		// (get) Token: 0x0600147B RID: 5243 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		public static object InstanceObj
		{
			[MethodImpl(MethodImplOptions.NoInlining)]
			get
			{
				throw new Exception("Runtime exception");
			}
		}

		// Token: 0x0600147C RID: 5244 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void WMIHandleEvent(int scancode)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600147D RID: 5245 RVA: 0x00015EAA File Offset: 0x000140AA
		protected void OnStart(string[] args)
		{
		}

		// Token: 0x0600147E RID: 5246 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void LaunchAppByPs()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600147F RID: 5247 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void LaunchAppByProtocol()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001480 RID: 5248 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void StartWMIReceiveEvent(EventArrivedEventHandler WMIHandleEvent)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001481 RID: 5249 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void EndWMIRecieveEvent()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001482 RID: 5250 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool WMIReadECRAM(ulong Addr, ref object data)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001483 RID: 5251 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void WMIWriteECRAM(ulong Addr, ulong Value)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001484 RID: 5252 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool WMICheckNVHADstatus()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001485 RID: 5253 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIWriteECIGPUonlyON()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001486 RID: 5254 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIWriteECIGPUonlyOFF()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001487 RID: 5255 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIGetECDGPUStatusForIGPUonly()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001488 RID: 5256 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIGetECIGPUonlySupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001489 RID: 5257 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIGetECTjMax()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600148A RID: 5258 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIIsTurboSubModeSupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600148B RID: 5259 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIIsSupport_WA_Hiberboot()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600148C RID: 5260 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIIsSupport_WA_DeviceKey()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600148D RID: 5261 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIIsSupport_LCD_OD()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600148E RID: 5262 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIIsSupport_Mic_NoiseReduction()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600148F RID: 5263 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIIsSupport_IGPU_Mode()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001490 RID: 5264 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMILCD_OD_OFF()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001491 RID: 5265 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMILCD_OD_ON()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001492 RID: 5266 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIWriteSilentSubModeForBiosRAM()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001493 RID: 5267 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIWriteExtremeSubModeForBiosRAM()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001494 RID: 5268 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMICPUGPUCombineRunOFF()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001495 RID: 5269 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMICPUGPUCombineRunON()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001496 RID: 5270 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIAntiOneOFF()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001497 RID: 5271 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIAntiOneON()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001498 RID: 5272 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMICPUGPUCombineRunSupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06001499 RID: 5273 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMISSDTemperatureSupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600149A RID: 5274 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMITurboOCAdjustSupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600149B RID: 5275 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMITurboOCAdjustDefault()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600149C RID: 5276 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMITurboOCAdjust43DBValue()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600149D RID: 5277 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMITurboOCAdjust46DBValue()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600149E RID: 5278 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIGPUCombineRunOFF()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600149F RID: 5279 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIGPUCombineRunON()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A0 RID: 5280 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIGPUCombineRunSupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A1 RID: 5281 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIWriteLocalDimmingON()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A2 RID: 5282 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIWriteLocalDimmingOFF()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A3 RID: 5283 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMICPUGPUCombineRunSupportGame()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A4 RID: 5284 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMIBatteryLogoSupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A5 RID: 5285 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMICPUGPUCombineRunONGame()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A6 RID: 5286 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public byte WMICPUGPUCombineRunOFFGame()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A7 RID: 5287 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void WMIWriteBiosRAM(ulong Value)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A8 RID: 5288 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public ulong Combine(byte b7, byte b6, byte b5, byte b4, byte b3, byte b2, byte b1, byte b0)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014A9 RID: 5289 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void Smrw(ulong Cmd, ulong Value, ref object RetData)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014AA RID: 5290 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void GetSetULong2(ulong Cmd, ref object RetData)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014AB RID: 5291 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void GetSetULong2(ulong Cmd, ulong Addr, ulong Offset, ulong Value, ref object RetData)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x060014AC RID: 5292 RVA: 0x00970FF8 File Offset: 0x0096F1F8
		// Note: this type is marked as 'beforefieldinit'.
		[MethodImpl(MethodImplOptions.NoInlining)]
		static WMIEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x04001C60 RID: 7264
		private static readonly WMIEC wmiec;

		// Token: 0x04001C61 RID: 7265
		private MyEcCtrl EcCtrl;

		// Token: 0x04001C62 RID: 7266
		private static MyFanCtrl m_MyFan;

		// Token: 0x04001C63 RID: 7267
		private static WMIEC.ScanCode_EventHander[] listener;

		// Token: 0x04001C64 RID: 7268
		private static ManagementEventWatcher watcher;

		// Token: 0x04001C65 RID: 7269
		private static readonly object _lock;

		// Token: 0x04001C66 RID: 7270
		private object freqLock;

		// Token: 0x04001C67 RID: 7271
		public const int WMI_TimeOut = 0x1388;

		// Token: 0x04001C68 RID: 7272
		private static object m_lock_wmi;

		// Token: 0x04001C69 RID: 7273
		private static bool ScreenFlipStatus;

		// Token: 0x04001C6A RID: 7274
		private static ManagementObject _classInstance;

		// Token: 0x04001C6B RID: 7275
		private ThreadLocal<bool> isLockAcquired;

		// Token: 0x04001C6C RID: 7276
		private static int count;

		// Token: 0x04001C6D RID: 7277
		public const int SMRW_CMD_OFFSET = 0;

		// Token: 0x04001C6E RID: 7278
		public const int SMRW_VALUE_OFFSET = 8;

		// Token: 0x04001C6F RID: 7279
		public const byte SMRW_CMD_MIN = 0;

		// Token: 0x04001C70 RID: 7280
		public const byte SMRW_CMD_READ = 0xBB;

		// Token: 0x04001C71 RID: 7281
		public const byte SMRW_CMD_WRITE = 0xAA;

		// Token: 0x04001C72 RID: 7282
		public const byte SMRW_CMD_MAX = 0xFF;

		// Token: 0x04001C73 RID: 7283
		public const int GETSETULONG2_ADDR_OFFSET = 0;

		// Token: 0x04001C74 RID: 7284
		public const int GETSETULONG2_VALUE_OFFSET = 0x20;

		// Token: 0x04001C75 RID: 7285
		public const int GETSETULONG2_OFFSET_OFFSET = 0x28;

		// Token: 0x04001C76 RID: 7286
		public const int GETSETULONG2_CMD_OFFSET = 0x38;

		// Token: 0x04001C77 RID: 7287
		public const ulong GETSETULONG2_CMD_READ_SMART_APC_TABLE = 0xCUL;

		// Token: 0x04001C78 RID: 7288
		public const ulong GETSETULONG2_CMD_WRITE_SMART_APC_TABLE = 0xDUL;

		// Token: 0x02000399 RID: 921
		// (Invoke) Token: 0x060014AE RID: 5294
		public delegate void ScanCode_EventHander(int scancode);
	}
}
