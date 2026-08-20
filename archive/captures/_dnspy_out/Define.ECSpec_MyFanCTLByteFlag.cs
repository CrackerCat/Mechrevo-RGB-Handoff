using System;

// Token: 0x0200005F RID: 95
[Flags]
public enum MyFanCTLByteFlag
{
	// Token: 0x040003EE RID: 1006
	Normal_Mode = 0,
	// Token: 0x040003EF RID: 1007
	Turbo_Mode = 0x10,
	// Token: 0x040003F0 RID: 1008
	FanBoost_Mode = 0x40,
	// Token: 0x040003F1 RID: 1009
	User_Fan_Mode = 0x80,
	// Token: 0x040003F2 RID: 1010
	User_Fan_Level1 = 0x81,
	// Token: 0x040003F3 RID: 1011
	User_Fan_Level2 = 0x82,
	// Token: 0x040003F4 RID: 1012
	User_Fan_Level3 = 0x83,
	// Token: 0x040003F5 RID: 1013
	User_Fan_Level4 = 0x84,
	// Token: 0x040003F6 RID: 1014
	User_Fan_Level5 = 0x85,
	// Token: 0x040003F7 RID: 1015
	User_Fan_HiMode = 0xA0
}
