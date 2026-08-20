using System;

// Token: 0x02000060 RID: 96
[Flags]
public enum TriggerByteFlag
{
	// Token: 0x040003F9 RID: 1017
	WinLock_Trigger = 1,
	// Token: 0x040003FA RID: 1018
	LightBar_Trigger = 2,
	// Token: 0x040003FB RID: 1019
	FanBoost_Trigger = 4,
	// Token: 0x040003FC RID: 1020
	SilentMode_Trigger = 8,
	// Token: 0x040003FD RID: 1021
	USBCharger_Trigger = 0x10,
	// Token: 0x040003FE RID: 1022
	RGBKeybaord_Trigger = 0x20,
	// Token: 0x040003FF RID: 1023
	RGBLogo_Trigger = 0x40,
	// Token: 0x04000400 RID: 1024
	RGBKeybaordWelcome_Trigger = 0x80,
	// Token: 0x04000401 RID: 1025
	E_Shutter_Trigger_Camera_Off = 0,
	// Token: 0x04000402 RID: 1026
	E_Shutter_Trigger_Camera_On = 0x10
}
