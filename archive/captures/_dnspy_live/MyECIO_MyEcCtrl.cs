using System;
using System.Runtime.CompilerServices;
using Define;

namespace MyECIO
{
	// Token: 0x020000FD RID: 253
	public class MyEcCtrl
	{
		// Token: 0x17000297 RID: 663
		// (get) Token: 0x06000625 RID: 1573 RVA: 0x00970FF8 File Offset: 0x00970FF8
		public static MyEcCtrl Instance
		{
			[MethodImpl(MethodImplOptions.NoInlining)]
			get
			{
				throw new Exception("Runtime exception");
			}
		}

		// Token: 0x06000626 RID: 1574 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public MyEcCtrl()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000627 RID: 1575 RVA: 0x00015EAA File Offset: 0x00015EAA
		public void LoadDrv()
		{
		}

		// Token: 0x06000628 RID: 1576 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal void SetHWOC(string AcpiName, int SetValue, ref byte outputdata)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000629 RID: 1577 RVA: 0x00015EAA File Offset: 0x00015EAA
		public void UnloadDrv()
		{
		}

		// Token: 0x0600062A RID: 1578 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void Read(string ReadName, ushort Addr, ref byte Data)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600062B RID: 1579 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void Write(string ReadName, ushort Addr, byte Data)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600062C RID: 1580 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsChinaMode()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600062D RID: 1581 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsChinaModeOn()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600062E RID: 1582 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void ReadPciDword(byte Bus, byte Dev, byte Func, uint Offset, ref uint pData)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600062F RID: 1583 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetProjectIdFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000630 RID: 1584 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetSystemIdFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000631 RID: 1585 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetnModuleId_GPUFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000632 RID: 1586 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetnModuleIdFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000633 RID: 1587 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetnModule2IdFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000634 RID: 1588 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetROMIdFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000635 RID: 1589 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetROMId2FromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000636 RID: 1590 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetAdapterWattFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000637 RID: 1591 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetTypeCsatusFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000638 RID: 1592 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetRoundSocketStatusFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000639 RID: 1593 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetMicStructType()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600063A RID: 1594 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetPowerFromTypeC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600063B RID: 1595 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int isSupportRGBLBFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600063C RID: 1596 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetDBType()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600063D RID: 1597 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetNvGpu()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600063E RID: 1598 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetSmartBalanceSupportFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600063F RID: 1599 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool GetTouchPadLedStatusFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000640 RID: 1600 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsSupportLiquidCooling()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000641 RID: 1601 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsSupportLC_HWOC_ADL()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000642 RID: 1602 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsSupportLiquidCoolingHWOC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000643 RID: 1603 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsSupportAntiOC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000644 RID: 1604 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsSupportRamFan1p5()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000645 RID: 1605 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsSupportLCFanTable()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000646 RID: 1606 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetTurboModeSupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000647 RID: 1607 RVA: 0x00012A56 File Offset: 0x00012A56
		public bool GetTypeCAdaptorPrioritySupport()
		{
			return false;
		}

		// Token: 0x06000648 RID: 1608 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool GetOTASupport()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000649 RID: 1609 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool GetThermalProtectStatusFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600064A RID: 1610 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetGPUCoreFreqFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600064B RID: 1611 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetGPUMemFreqFromEC()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600064C RID: 1612 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void SetCustomModetoEC(bool CMode)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600064D RID: 1613 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public void Set_APExistToEC(bool bExist)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600064E RID: 1614 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsSupport6BitID()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x0600064F RID: 1615 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public BIOS_PROJECT_ID GetBiosProjctID()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000650 RID: 1616 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public GN20_GPU_SKU GetSku()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000651 RID: 1617 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsHeroProject()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000652 RID: 1618 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public bool IsAMDPlatform()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000653 RID: 1619 RVA: 0x00970FF8 File Offset: 0x00970FF8
		[MethodImpl(MethodImplOptions.NoInlining)]
		public int GetProject2ExID(int m_ProjectID)
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x06000654 RID: 1620 RVA: 0x00970FF8 File Offset: 0x00970FF8
		// Note: this type is marked as 'beforefieldinit'.
		[MethodImpl(MethodImplOptions.NoInlining)]
		static MyEcCtrl()
		{
			throw new Exception("Runtime exception");
		}

		// Token: 0x040009F2 RID: 2546
		private static readonly MyEcCtrl EcCtrl;

		// Token: 0x040009F3 RID: 2547
		private AcpiCtrl AcpiModel;
	}
}
