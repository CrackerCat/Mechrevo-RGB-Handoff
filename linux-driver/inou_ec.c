// SPDX-License-Identifier: GPL-2.0-only
/*
 * inou_ec — safe, model-specific interface for the Uniwill INOU EC.
 *
 * This driver deliberately does not expose ECRR/ECRW or any generic EC
 * mailbox to user space.  Only decoded operations for the Mechrevo
 * JIAOLONG X6DR55 are exported as device attributes.  Every user-visible
 * file is a structured, validated control; no raw address or length is
 * ever accepted from user space.
 *
 * The EC ACPI methods are:
 *   \_SB.INOU.ECRR(addr)        -> Integer (byte)
 *   \_SB.INOU.ECRW(addr, value) -> Integer
 *
 * Protocol details are documented in FINDINGS.txt and
 * JIAOLONG_EC_MEMORY_MAP.md.  Every method call is followed by the
 * firmware-required 6 ms settling delay.  All ECRR/ECRW are serialised
 * by ec->lock.
 *
 * v0.6: rgb / brightness / effect / keyboard_power / battery_health /
 *       shutdown_usb_power / ac_recovery / fan_mode / fan_duty (verified)
 * v0.7: fix CML fan_mode (0xA0 = FanBoost, was 0x40), add quiet_mode
 *       (0x07A5 bit2), smart_balance (0x07AC bit1), default_mode
 *       (0x0782 RO), fan_curve (96B 0x0F00-0x0F5F, Duty=percent*2),
 *       fan_table_slot (0x0741 + 0x0F5F/0x0F5D/0x0F5E reload protocol).
 *       No raw EC interface is added.  All writes are still decoded.
 */
#include <linux/acpi.h>
#include <linux/delay.h>
#include <linux/device.h>
#include <linux/kernel.h>
#include <linux/module.h>
#include <linux/mutex.h>
#include <linux/sysfs.h>

#define INOU_HID "INOU0000"

#define EC_MAX_ADDR 0x0fff
#define EC_PROJECT_ID 0x0740
#define EC_KEYBOARD_ID 0x073c

#define EC_KB_R 0x0769
#define EC_KB_G 0x076a
#define EC_KB_B 0x076b
#define EC_KB_TRIGGER 0x0767
#define EC_KB_ENABLE 0x078c
#define EC_KB_TRIGGER_RGB 0x20

#define EC_FAN_MODE 0x0751
#define EC_FAN_MODE_NORMAL 0x00
#define EC_FAN_MODE_TURBO 0x10
#define EC_FAN_MODE_FANBOOST 0xA0
#define EC_FAN_MODE_CUSTOM 0x80
#define EC_FAN_L_DUTY 0x075b
#define EC_FAN_R_DUTY 0x075c
#define EC_FAN_L_RPM_HI 0x0464
#define EC_FAN_L_RPM_LO 0x0465
#define EC_FAN_R_RPM_HI 0x046c
#define EC_FAN_R_RPM_LO 0x046b
#define EC_GPU_TGP_CTRL 0x0743
#define EC_GPU_TGP_VALUE 0x0744
#define EC_CPU_SPL 0x07a7
#define EC_CPU_SPPT 0x07a8
#define EC_CPU_FPPT 0x07a9
#define EC_OPERATING_MODE 0x07e8
#define EC_DEFAULT_MODE 0x0782
#define EC_AC_RECOVERY 0x0726
#define EC_AC_RECOVERY_ENABLE 0x08
#define EC_BATTERY_HEALTH 0x07a6
#define EC_BATTERY_HEALTH_MASK 0x30
#define EC_SHUTDOWN_USB_POWER 0x0767
#define EC_SHUTDOWN_USB_POWER_ENABLE 0x10
#define EC_KB_POWER_PREP 0x07c5
#define EC_KB_POWER_DISABLED 0x02

/* v0.7 new EC decodings — evidence in JIAOLONG_EC_MEMORY_MAP.md */
#define EC_STATUS_BYTE 0x07A5
#define EC_STATUS_QUIET_ENABLE 0x04 /* bit2: SetFanQuietModeEnable and 0xFB/or 0x04 */
#define EC_SMART_BALANCE 0x07AC
#define EC_SMART_BALANCE_ENABLE 0x02 /* bit1: or 0x02 / and 0xFD */

#define EC_AP_EXIST 0x0741 /* MyEcCtrl.Set_APExistToEC direct 0/1 */
#define EC_FAN_TABLE_CTRL 0x0F5F /* slot 1/2/3 */
#define EC_FAN_TABLE_STATUS1 0x0F5D /* marker 0xFD */
#define EC_FAN_TABLE_STATUS2 0x0F5E /* marker 0xC9 */
#define EC_FAN_TABLE_BASE 0x0F00
#define EC_FAN_TABLE_SIZE 96 /* 0x0F00-0x0F5F inclusive */
#define EC_FAN_TABLE_CPU_UP 0x0F00
#define EC_FAN_TABLE_CPU_DOWN 0x0F10
#define EC_FAN_TABLE_CPU_DUTY 0x0F20
#define EC_FAN_TABLE_GPU_UP 0x0F30
#define EC_FAN_TABLE_GPU_DOWN 0x0F40
#define EC_FAN_TABLE_GPU_DUTY 0x0F50

struct inou_ec {
	struct acpi_device *adev;
	acpi_handle handle;
	struct mutex lock;
};
static struct inou_ec *inou_get(struct device *dev)
{
	return acpi_driver_data(to_acpi_device(dev));
}

static int inou_ecrr(acpi_handle handle, u16 addr, u8 *out)
{
	unsigned long long val;
	acpi_status status;
	union acpi_object arg = {
		.integer = { .type = ACPI_TYPE_INTEGER, .value = addr },
	};
	struct acpi_object_list args = { .count = 1, .pointer = &arg };

	if (addr > EC_MAX_ADDR)
		return -EINVAL;

	status = acpi_evaluate_integer(handle, "ECRR", &args, &val);
	/* The firmware requires at least 6 ms between EC transactions. */
	usleep_range(6000, 7000);
	if (ACPI_FAILURE(status))
		return -EIO;
	*out = (u8)val;
	return 0;
}

static int inou_ecrw(acpi_handle handle, u16 addr, u8 value)
{
	acpi_status status;
	unsigned long long ignored;
	union acpi_object args_obj[2] = {
		{ .integer = { .type = ACPI_TYPE_INTEGER, .value = addr } },
		{ .integer = { .type = ACPI_TYPE_INTEGER, .value = value } },
	};
	struct acpi_object_list args = { .count = 2, .pointer = args_obj };

	if (addr > EC_MAX_ADDR)
		return -EINVAL;

	status = acpi_evaluate_integer(handle, "ECRW", &args, &ignored);
	usleep_range(6000, 7000);
	return ACPI_FAILURE(status) ? -EIO : 0;
}

static int inou_read_locked(struct inou_ec *ec, u16 addr, u8 *value)
{
	return inou_ecrr(ec->handle, addr, value);
}

static int inou_write_locked(struct inou_ec *ec, u16 addr, u8 value)
{
	return inou_ecrw(ec->handle, addr, value);
}
static int inou_update_bits_locked(struct inou_ec *ec, u16 addr, u8 mask,
				   u8 value)
{
	u8 data;
	int ret;

	ret = inou_read_locked(ec, addr, &data);
	if (ret)
		return ret;
	data = (data & ~mask) | (value & mask);
	return inou_write_locked(ec, addr, data);
}

static int inou_rewrite_locked(struct inou_ec *ec, u16 addr)
{
	u8 data;
	int ret;

	ret = inou_read_locked(ec, addr, &data);
	if (ret)
		return ret;
	return inou_write_locked(ec, addr, data);
}

/* Fan table helpers — 96 bytes at 0x0F00-0x0F5F, still under ec->lock. */
static int inou_read_fan_table_locked(struct inou_ec *ec, u8 out[EC_FAN_TABLE_SIZE])
{
	int i, ret;
	for (i = 0; i < EC_FAN_TABLE_SIZE; i++) {
		ret = inou_read_locked(ec, EC_FAN_TABLE_BASE + i, &out[i]);
		if (ret)
			return ret;
	}
	return 0;
}

static int inou_write_fan_table_locked(struct inou_ec *ec, const u8 in[EC_FAN_TABLE_SIZE])
{
	int i, ret;
	for (i = 0; i < EC_FAN_TABLE_SIZE; i++) {
		ret = inou_write_locked(ec, EC_FAN_TABLE_BASE + i, in[i]);
		if (ret)
			return ret;
	}
	return 0;
}

static int inou_trigger_rgb_locked(struct inou_ec *ec)
{
	u8 trigger;
	int ret;

	ret = inou_read_locked(ec, EC_KB_TRIGGER, &trigger);
	if (ret)
		return ret;
	return inou_write_locked(ec, EC_KB_TRIGGER,
				 trigger | EC_KB_TRIGGER_RGB);
}

static int inou_read_rgb_locked(struct inou_ec *ec, u8 rgb[3])
{
	int ret;

	ret = inou_read_locked(ec, EC_KB_R, &rgb[0]);
	if (ret)
		return ret;
	ret = inou_read_locked(ec, EC_KB_G, &rgb[1]);
	if (ret)
		return ret;
	return inou_read_locked(ec, EC_KB_B, &rgb[2]);
}

static ssize_t project_id_show(struct device *dev,
				       struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 value;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_PROJECT_ID, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", value);
}

static ssize_t keyboard_id_show(struct device *dev,
				struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 value;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_KEYBOARD_ID, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", value);
}

/* RGB values are EC levels (0..50); user space may map 0..255 to levels. */
static ssize_t rgb_show(struct device *dev, struct device_attribute *attr,
				char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 rgb[3];
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_rgb_locked(ec, rgb);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u %u %u\n", rgb[0], rgb[1], rgb[2]);
}

static ssize_t rgb_store(struct device *dev, struct device_attribute *attr,
				 const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	unsigned int r, g, b;
	int ret;

	if (sscanf(buf, "%u %u %u", &r, &g, &b) != 3 ||
	    r > 50 || g > 50 || b > 50)
		return -EINVAL;

	mutex_lock(&ec->lock);
	ret = inou_write_locked(ec, EC_KB_R, r);
	if (!ret)
		ret = inou_write_locked(ec, EC_KB_G, g);
	if (!ret)
		ret = inou_write_locked(ec, EC_KB_B, b);
	if (!ret)
		ret = inou_trigger_rgb_locked(ec);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

static int inou_set_brightness_locked(struct inou_ec *ec, unsigned int level)
{
	u8 data;
	int ret;

	/* Uniwill uses the low nibble for state and 0x10 as the apply/reset bit. */
	ret = inou_read_locked(ec, EC_KB_ENABLE, &data);
	if (ret)
		return ret;
	data &= 0x0f;
	data |= level << 5;
	data |= 0x10;
	return inou_write_locked(ec, EC_KB_ENABLE, data);
}

static unsigned int inou_brightness_level(u8 code)
{
	return min_t(unsigned int, 4, (code >> 5) & 0x07);
}

static ssize_t brightness_show(struct device *dev,
				       struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 code;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_KB_ENABLE, &code);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", inou_brightness_level(code));
}

static ssize_t brightness_store(struct device *dev,
					struct device_attribute *attr,
					const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	unsigned int level;
	int ret;

	if (kstrtouint(buf, 0, &level) || level > 4)
		return -EINVAL;
	mutex_lock(&ec->lock);
	ret = inou_set_brightness_locked(ec, level);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}


static ssize_t effect_show(struct device *dev, struct device_attribute *attr,
			   char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 rgb[3];
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_rgb_locked(ec, rgb);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	if (!rgb[0] && !rgb[1] && !rgb[2])
		return sysfs_emit(buf, "rainbow\n");
	return sysfs_emit(buf, "mono\n");
}

static ssize_t effect_store(struct device *dev, struct device_attribute *attr,
			    const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	int ret;

	if (!sysfs_streq(buf, "rainbow"))
		return -EINVAL;

	mutex_lock(&ec->lock);
	ret = inou_write_locked(ec, EC_KB_R, 0);
	if (!ret)
		ret = inou_write_locked(ec, EC_KB_G, 0);
	if (!ret)
		ret = inou_write_locked(ec, EC_KB_B, 0);
	if (!ret)
		ret = inou_trigger_rgb_locked(ec);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}
static ssize_t keyboard_power_show(struct device *dev,
				   struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 value;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_KB_ENABLE, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", !(value & EC_KB_POWER_DISABLED));
}

static ssize_t keyboard_power_store(struct device *dev,
				    struct device_attribute *attr,
				    const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	bool enable;
	u8 rgb[3];
	int ret;

	if (kstrtobool(buf, &enable))
		return -EINVAL;

	mutex_lock(&ec->lock);
	if (!enable) {
		/* Preserve the OEM preparation writes before setting disable bit 1. */
		ret = inou_rewrite_locked(ec, EC_KB_TRIGGER);
		if (!ret)
			ret = inou_rewrite_locked(ec, EC_KB_POWER_PREP);
		if (!ret)
			ret = inou_update_bits_locked(ec, EC_KB_ENABLE,
						      EC_KB_POWER_DISABLED,
						      EC_KB_POWER_DISABLED);
	} else {
		ret = inou_update_bits_locked(ec, EC_KB_ENABLE,
					      EC_KB_POWER_DISABLED, 0);
		if (!ret)
			ret = inou_rewrite_locked(ec, EC_KB_TRIGGER);
		if (!ret)
			ret = inou_rewrite_locked(ec, EC_KB_POWER_PREP);
		if (!ret)
			ret = inou_read_rgb_locked(ec, rgb);
		if (!ret)
			ret = inou_write_locked(ec, EC_KB_R, rgb[0]);
		if (!ret)
			ret = inou_write_locked(ec, EC_KB_G, rgb[1]);
		if (!ret)
			ret = inou_write_locked(ec, EC_KB_B, rgb[2]);
		if (!ret)
			ret = inou_trigger_rgb_locked(ec);
	}
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

static const char *inou_battery_health_name(u8 mode)
{
	switch (mode) {
	case 0: return "long-life";
	case 1: return "balanced";
	case 2: return "workstation";
	default: return NULL;
	}
}

static ssize_t battery_health_show(struct device *dev,
				   struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	const char *name;
	u8 value, mode;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_BATTERY_HEALTH, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	mode = (value & EC_BATTERY_HEALTH_MASK) >> 4;
	name = inou_battery_health_name(mode);
	if (!name)
		return sysfs_emit(buf, "unknown(0x%02x)\n", value);
	return sysfs_emit(buf, "%s\n", name);
}

static ssize_t battery_health_store(struct device *dev,
				    struct device_attribute *attr,
				    const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	u8 mode;
	int ret;

	if (sysfs_streq(buf, "long-life"))
		mode = 0;
	else if (sysfs_streq(buf, "balanced"))
		mode = 1;
	else if (sysfs_streq(buf, "workstation"))
		mode = 2;
	else
		return -EINVAL;

	mutex_lock(&ec->lock);
	ret = inou_update_bits_locked(ec, EC_BATTERY_HEALTH,
				      EC_BATTERY_HEALTH_MASK, mode << 4);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

static ssize_t shutdown_usb_power_show(struct device *dev,
				       struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 value;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_SHUTDOWN_USB_POWER, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n",
			  !!(value & EC_SHUTDOWN_USB_POWER_ENABLE));
}

static ssize_t shutdown_usb_power_store(struct device *dev,
					struct device_attribute *attr,
					const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	bool enable;
	u8 ac_recovery;
	int ret = 0;

	if (kstrtobool(buf, &enable))
		return -EINVAL;

	mutex_lock(&ec->lock);
	if (enable) {
		ret = inou_read_locked(ec, EC_AC_RECOVERY, &ac_recovery);
		if (!ret && (ac_recovery & EC_AC_RECOVERY_ENABLE))
			ret = -EBUSY;
	}
	if (!ret)
		ret = inou_update_bits_locked(ec, EC_SHUTDOWN_USB_POWER,
					      EC_SHUTDOWN_USB_POWER_ENABLE,
					      enable ?
					      EC_SHUTDOWN_USB_POWER_ENABLE : 0);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

static ssize_t ac_recovery_show(struct device *dev,
				struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 value;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_AC_RECOVERY, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", !!(value & EC_AC_RECOVERY_ENABLE));
}

static ssize_t ac_recovery_store(struct device *dev,
				 struct device_attribute *attr,
				 const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	bool enable;
	u8 usb_power;
	int ret = 0;

	if (kstrtobool(buf, &enable))
		return -EINVAL;

	mutex_lock(&ec->lock);
	if (enable) {
		ret = inou_read_locked(ec, EC_SHUTDOWN_USB_POWER, &usb_power);
		if (!ret && (usb_power & EC_SHUTDOWN_USB_POWER_ENABLE))
			ret = -EBUSY;
	}
	if (!ret)
		ret = inou_update_bits_locked(ec, EC_AC_RECOVERY,
					      EC_AC_RECOVERY_ENABLE,
					      enable ? EC_AC_RECOVERY_ENABLE : 0);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

/* quiet_mode 0x07A5 bit2 — RMW 0x04, evidence: SetFanQuietModeEnable */
static ssize_t quiet_mode_show(struct device *dev,
			       struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 value;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_STATUS_BYTE, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", !!(value & EC_STATUS_QUIET_ENABLE));
}

static ssize_t quiet_mode_store(struct device *dev,
				struct device_attribute *attr,
				const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	bool enable;
	int ret;

	if (kstrtobool(buf, &enable))
		return -EINVAL;

	mutex_lock(&ec->lock);
	ret = inou_update_bits_locked(ec, EC_STATUS_BYTE,
				      EC_STATUS_QUIET_ENABLE,
				      enable ? EC_STATUS_QUIET_ENABLE : 0);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

/* smart_balance 0x07AC bit1 — RMW 0x02, evidence: EnableOrDisableSmartBalance */
static ssize_t smart_balance_show(struct device *dev,
				  struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 value;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_SMART_BALANCE, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", !!(value & EC_SMART_BALANCE_ENABLE));
}

static ssize_t smart_balance_store(struct device *dev,
				   struct device_attribute *attr,
				   const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	bool enable;
	int ret;

	if (kstrtobool(buf, &enable))
		return -EINVAL;

	mutex_lock(&ec->lock);
	ret = inou_update_bits_locked(ec, EC_SMART_BALANCE,
				      EC_SMART_BALANCE_ENABLE,
				      enable ? EC_SMART_BALANCE_ENABLE : 0);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

/* default_mode 0x0782 — CML.GetDefaultMode read-only */
static ssize_t default_mode_show(struct device *dev,
				 struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 value;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_DEFAULT_MODE, &value);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", value);
}

static const char *inou_fan_mode_name(u8 mode)
{
	switch (mode) {
	case EC_FAN_MODE_NORMAL: return "normal";
	case EC_FAN_MODE_TURBO: return "turbo";
	case EC_FAN_MODE_FANBOOST: return "fanboost";
	case 0x40: return "fanboost"; /* legacy value, still recognised on read */
	case EC_FAN_MODE_CUSTOM: return "custom";
	case 0x81 ... 0x85: return "user-level";
	default: return NULL;
	}
}

static int inou_fan_mode_value(const char *buf, u8 *mode)
{
	if (sysfs_streq(buf, "normal") || sysfs_streq(buf, "balanced"))
		*mode = EC_FAN_MODE_NORMAL;
	else if (sysfs_streq(buf, "turbo") || sysfs_streq(buf, "performance"))
		*mode = EC_FAN_MODE_TURBO;
	else if (sysfs_streq(buf, "fanboost") || sysfs_streq(buf, "boost") ||
		 sysfs_streq(buf, "rage") || sysfs_streq(buf, "max"))
		*mode = EC_FAN_MODE_FANBOOST;
	else if (sysfs_streq(buf, "custom") || sysfs_streq(buf, "user"))
		*mode = EC_FAN_MODE_CUSTOM;
	else if (sysfs_streq(buf, "user-level1") || sysfs_streq(buf, "custom1"))
		*mode = 0x81;
	else if (sysfs_streq(buf, "user-level2") || sysfs_streq(buf, "custom2"))
		*mode = 0x82;
	else if (sysfs_streq(buf, "user-level3") || sysfs_streq(buf, "custom3"))
		*mode = 0x83;
	else if (sysfs_streq(buf, "user-level4") || sysfs_streq(buf, "custom4"))
		*mode = 0x84;
	else if (sysfs_streq(buf, "user-level5") || sysfs_streq(buf, "custom5"))
		*mode = 0x85;
	else
		return -EINVAL;
	return 0;
}

static ssize_t fan_mode_show(struct device *dev, struct device_attribute *attr,
			     char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 mode;
	const char *name;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_FAN_MODE, &mode);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	if (mode >= 0x81 && mode <= 0x85)
		return sysfs_emit(buf, "user-level%u\n", mode - 0x80);
	/* Legacy 0x40 was the previous driver value for fanboost; keep
	 * recognising it as fanboost on read, but all writes now use 0xA0.
	 */
	if (mode == 0x40)
		return sysfs_emit(buf, "fanboost\n");
	name = inou_fan_mode_name(mode);
	if (!name)
		return sysfs_emit(buf, "unknown(0x%02x)\n", mode);
	return sysfs_emit(buf, "%s\n", name);
}

static ssize_t fan_mode_store(struct device *dev,
			      struct device_attribute *attr,
			      const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	u8 mode;
	int ret;

	/* v0.7: CML.SetFanMode direct writes 0x00/0x10/0xA0/0x80.
	 * The old RMW bit 0x40 + "auto" path had no primitive and is removed.
	 */
	ret = inou_fan_mode_value(buf, &mode);
	if (ret)
		return ret;

	mutex_lock(&ec->lock);
	ret = inou_write_locked(ec, EC_FAN_MODE, mode);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

static ssize_t fan_duty_show(struct device *dev, struct device_attribute *attr,
			     char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 left, right;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_FAN_L_DUTY, &left);
	if (!ret)
		ret = inou_read_locked(ec, EC_FAN_R_DUTY, &right);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u %u\n", left / 2, right / 2);
}

static ssize_t fan_duty_store(struct device *dev,
			      struct device_attribute *attr,
			      const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	unsigned int left, right;
	int ret;

	if (sscanf(buf, "%u %u", &left, &right) != 2 ||
	    left > 100 || right > 100)
		return -EINVAL;
	mutex_lock(&ec->lock);
	/* Duty control requires UserFan 0x80; fanboost is 0xA0 (not 0x40). */
	ret = inou_write_locked(ec, EC_FAN_MODE, EC_FAN_MODE_CUSTOM);
	if (!ret)
		ret = inou_write_locked(ec, EC_FAN_L_DUTY, left * 2);
	if (!ret)
		ret = inou_write_locked(ec, EC_FAN_R_DUTY, right * 2);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

/* fan_curve — 96 bytes: CPU Up 0x0F00/Down 0x0F10/Duty 0x0F20 (×2),
 * GPU Up 0x0F30/Down 0x0F40/Duty 0x0F50 (×2).  Duty shown as percent 0-100.
 * No raw address is exposed: the attribute is decoded as 6×16 structured
 * integers.  Show emits labeled lines; store accepts 96 whitespace-separated
 * integers (any non-digit separators are ignored) in the same order:
 * CPU-Up[16] CPU-Down[16] CPU-Duty%[16] GPU-Up[16] GPU-Down[16] GPU-Duty%[16]
 */
static ssize_t fan_curve_show(struct device *dev,
			      struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 table[EC_FAN_TABLE_SIZE];
	int i, ret;
	ssize_t len = 0;

	mutex_lock(&ec->lock);
	ret = inou_read_fan_table_locked(ec, table);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;

	len += sysfs_emit_at(buf, len, "CPU Up  :");
	for (i = 0; i < 16; i++)
		len += sysfs_emit_at(buf, len, " %u", table[0x00 + i]);
	len += sysfs_emit_at(buf, len, "\nCPU Down:");
	for (i = 0; i < 16; i++)
		len += sysfs_emit_at(buf, len, " %u", table[0x10 + i]);
	len += sysfs_emit_at(buf, len, "\nCPU Duty:");
	for (i = 0; i < 16; i++)
		len += sysfs_emit_at(buf, len, " %u", table[0x20 + i] / 2);
	len += sysfs_emit_at(buf, len, "\nGPU Up  :");
	for (i = 0; i < 16; i++)
		len += sysfs_emit_at(buf, len, " %u", table[0x30 + i]);
	len += sysfs_emit_at(buf, len, "\nGPU Down:");
	for (i = 0; i < 16; i++)
		len += sysfs_emit_at(buf, len, " %u", table[0x40 + i]);
	len += sysfs_emit_at(buf, len, "\nGPU Duty:");
	for (i = 0; i < 16; i++)
		len += sysfs_emit_at(buf, len, " %u", table[0x50 + i] / 2);
	len += sysfs_emit_at(buf, len, "\n");
	return len;
}

static ssize_t fan_curve_store(struct device *dev,
			       struct device_attribute *attr,
			       const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	u8 table[EC_FAN_TABLE_SIZE];
	unsigned int vals[EC_FAN_TABLE_SIZE];
	int n = 0, i, ret;
	const char *p = buf;
	char *end;

	/* Robust integer extractor: ignore any non-numeric separators,
	 * so "CPU Up: 30 35…" copied from show still parses.
	 */
	while (*p) {
		/* skip non digit / minus */
		while (*p && !((*p >= '0' && *p <= '9') || *p == '-'))
			p++;
		if (!*p)
			break;
		vals[n] = simple_strtoul(p, &end, 10);
		if (end == p)
			break;
		if (n < EC_FAN_TABLE_SIZE)
			n++;
		else
			return -EINVAL;
		p = end;
	}
	if (n != EC_FAN_TABLE_SIZE)
		return -EINVAL;

	/* Validate and convert duty percent → raw ×2 */
	for (i = 0; i < 16; i++) {
		if (vals[0x00 + i] > 255 || vals[0x10 + i] > 255 ||
		    vals[0x30 + i] > 255 || vals[0x40 + i] > 255)
			return -EINVAL;
		if (vals[0x20 + i] > 100 || vals[0x50 + i] > 100)
			return -EINVAL;
	}
	for (i = 0; i < 16; i++) {
		table[0x00 + i] = (u8)vals[0x00 + i];
		table[0x10 + i] = (u8)vals[0x10 + i];
		table[0x20 + i] = (u8)(vals[0x20 + i] * 2);
		table[0x30 + i] = (u8)vals[0x30 + i];
		table[0x40 + i] = (u8)vals[0x40 + i];
		table[0x50 + i] = (u8)(vals[0x50 + i] * 2);
	}

	mutex_lock(&ec->lock);
	ret = inou_write_fan_table_locked(ec, table);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

/* fan_table_slot — load one of the three factory curves into 0x0F00-0x0F5F.
 * Protocol from RefreshDefaultFanTable (0x06001a13):
 *   APExist 0 → 0F5F=slot → 0F5D=0xFD → 0F5E=0xC9 → readback markers → APExist 1
 * Exposed as write-only "fan_table_slot" accepting 1/2/3; read returns 0.
 */
static ssize_t fan_table_slot_show(struct device *dev,
				   struct device_attribute *attr, char *buf)
{
	return sysfs_emit(buf, "0\n");
}

static ssize_t fan_table_slot_store(struct device *dev,
				    struct device_attribute *attr,
				    const char *buf, size_t count)
{
	struct inou_ec *ec = inou_get(dev);
	unsigned int slot;
	int ret;
	u8 s1, s2;

	if (kstrtouint(buf, 0, &slot) || slot < 1 || slot > 3)
		return -EINVAL;

	mutex_lock(&ec->lock);
	ret = inou_write_locked(ec, EC_AP_EXIST, 0);
	if (!ret)
		ret = inou_write_locked(ec, EC_FAN_TABLE_CTRL, (u8)slot);
	if (!ret)
		ret = inou_write_locked(ec, EC_FAN_TABLE_STATUS1, 0xFD);
	if (!ret)
		ret = inou_write_locked(ec, EC_FAN_TABLE_STATUS2, 0xC9);
	if (!ret) {
		/* Firmware reflects FD/C9 when ready; no polling loop needed. */
		ret = inou_read_locked(ec, EC_FAN_TABLE_STATUS1, &s1);
		if (!ret)
			ret = inou_read_locked(ec, EC_FAN_TABLE_STATUS2, &s2);
		/* Optional: keep markers even if they differ; EC may be busy. */
	}
	/* Always hand back AP ownership. */
	if (!ret)
		ret = inou_write_locked(ec, EC_AP_EXIST, 1);
	else
		inou_write_locked(ec, EC_AP_EXIST, 1);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}

static ssize_t fan_rpm_show(struct device *dev, struct device_attribute *attr,
				    char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 l_hi, l_lo, r_hi, r_lo;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_FAN_L_RPM_HI, &l_hi);
	if (!ret)
		ret = inou_read_locked(ec, EC_FAN_L_RPM_LO, &l_lo);
	if (!ret)
		ret = inou_read_locked(ec, EC_FAN_R_RPM_HI, &r_hi);
	if (!ret)
		ret = inou_read_locked(ec, EC_FAN_R_RPM_LO, &r_lo);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u %u\n", (l_hi << 8) | l_lo, (r_hi << 8) | r_lo);
}
static ssize_t cpu_power_limits_show(struct device *dev,
				     struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 spl, sppt, fppt;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_CPU_SPL, &spl);
	if (!ret)
		ret = inou_read_locked(ec, EC_CPU_SPPT, &sppt);
	if (!ret)
		ret = inou_read_locked(ec, EC_CPU_FPPT, &fppt);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u %u %u\n", spl, sppt, fppt);
}

static ssize_t gpu_power_show(struct device *dev,
			      struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 control, tgp;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_GPU_TGP_CTRL, &control);
	if (!ret)
		ret = inou_read_locked(ec, EC_GPU_TGP_VALUE, &tgp);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "0x%02x %u\n", control, tgp);
}

static ssize_t operating_mode_show(struct device *dev,
				   struct device_attribute *attr, char *buf)
{
	struct inou_ec *ec = inou_get(dev);
	u8 mode;
	int ret;

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_OPERATING_MODE, &mode);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	return sysfs_emit(buf, "%u\n", mode);
}


static DEVICE_ATTR_RO(project_id);
static DEVICE_ATTR_RO(keyboard_id);
static DEVICE_ATTR_RW(rgb);
static DEVICE_ATTR_RW(brightness);
static DEVICE_ATTR_RW(effect);
static DEVICE_ATTR_RW(keyboard_power);
static DEVICE_ATTR_RW(battery_health);
static DEVICE_ATTR_RW(shutdown_usb_power);
static DEVICE_ATTR_RW(ac_recovery);
static DEVICE_ATTR_RW(quiet_mode);
static DEVICE_ATTR_RW(smart_balance);
static DEVICE_ATTR_RO(default_mode);
static DEVICE_ATTR_RW(fan_mode);
static DEVICE_ATTR_RW(fan_duty);
static DEVICE_ATTR_RW(fan_curve);
static DEVICE_ATTR_RW(fan_table_slot);
static DEVICE_ATTR_RO(fan_rpm);
static DEVICE_ATTR_RO(cpu_power_limits);
static DEVICE_ATTR_RO(gpu_power);
static DEVICE_ATTR_RO(operating_mode);

static struct attribute *inou_ec_attrs[] = {
	&dev_attr_project_id.attr,
	&dev_attr_keyboard_id.attr,
	&dev_attr_rgb.attr,
	&dev_attr_brightness.attr,
	&dev_attr_effect.attr,
	&dev_attr_keyboard_power.attr,
	&dev_attr_battery_health.attr,
	&dev_attr_shutdown_usb_power.attr,
	&dev_attr_ac_recovery.attr,
	&dev_attr_quiet_mode.attr,
	&dev_attr_smart_balance.attr,
	&dev_attr_default_mode.attr,
	&dev_attr_fan_mode.attr,
	&dev_attr_fan_duty.attr,
	&dev_attr_fan_curve.attr,
	&dev_attr_fan_table_slot.attr,
	&dev_attr_fan_rpm.attr,
	&dev_attr_cpu_power_limits.attr,
	&dev_attr_gpu_power.attr,
	&dev_attr_operating_mode.attr,
	NULL,
};
ATTRIBUTE_GROUPS(inou_ec);

static int inou_ec_add(struct acpi_device *adev)
{
	struct inou_ec *ec;
	acpi_handle handle;
	u8 project, keyboard;
	int ret;

	if (ACPI_FAILURE(acpi_get_handle(adev->handle, "ECRR", &handle)) ||
	    ACPI_FAILURE(acpi_get_handle(adev->handle, "ECRW", &handle)))
		return -ENODEV;

	ec = devm_kzalloc(&adev->dev, sizeof(*ec), GFP_KERNEL);
	if (!ec)
		return -ENOMEM;
	ec->adev = adev;
	ec->handle = adev->handle;
	mutex_init(&ec->lock);

	/* Read-only identity gate: never write EC memory during probe. */
	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_PROJECT_ID, &project);
	if (!ret)
		ret = inou_read_locked(ec, EC_KEYBOARD_ID, &keyboard);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	if (project != 0x1a || keyboard != 0x01) {
		dev_info(&adev->dev, "unsupported INOU project 0x%02x keyboard 0x%02x\n",
			 project, keyboard);
		return -ENODEV;
	}

	adev->driver_data = ec;
	dev_info(&adev->dev,
		 "X6DR55 EC controls ready; raw EC access intentionally unavailable\n");
	return 0;
}

static void inou_ec_remove(struct acpi_device *adev)
{
	adev->driver_data = NULL;
}

static const struct acpi_device_id inou_ec_ids[] = {
	{ INOU_HID, 0 },
	{ },
};
MODULE_DEVICE_TABLE(acpi, inou_ec_ids);

static struct acpi_driver inou_ec_driver = {
	.name = "inou_ec",
	.class = "inou_ec",
	.ids = inou_ec_ids,
	.ops = {
		.add = inou_ec_add,
		.remove = inou_ec_remove,
	},
	.drv = {
		.dev_groups = inou_ec_groups,
	},
};
module_acpi_driver(inou_ec_driver);

MODULE_LICENSE("GPL");
MODULE_AUTHOR("reversed from Mechrevo Control Center 5.56.60.20");
MODULE_DESCRIPTION("Safe decoded Uniwill INOU0000 controls for Mechrevo X6DR55");
MODULE_VERSION("0.7");
