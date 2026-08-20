// SPDX-License-Identifier: GPL-2.0-only
/*
 * inou_ec_power — battery / shutdown / AC / quiet / smart_balance.
 */
#include <linux/kernel.h>
#include <linux/sysfs.h>
#include "inou_ec.h"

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
DEVICE_ATTR_RW(battery_health);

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
	return sysfs_emit(buf, "%u\n", !!(value & EC_SHUTDOWN_USB_POWER_ENABLE));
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
					      enable ? EC_SHUTDOWN_USB_POWER_ENABLE : 0);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}
DEVICE_ATTR_RW(shutdown_usb_power);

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
DEVICE_ATTR_RW(ac_recovery);

/* 0x07A5 bit2 — SetFanQuietModeEnable */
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
DEVICE_ATTR_RW(quiet_mode);

/* 0x07AC bit1 — EnableOrDisableSmartBalance */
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
DEVICE_ATTR_RW(smart_balance);
