// SPDX-License-Identifier: GPL-2.0-only
/*
 * inou_ec_fan — fan / thermal / power-table controls.
 *
 * 0x0751 modes, 0x075B/C duty, 0x0464 fan RPM, 0x0F00 fan curve,
 * 0x0741/0x0F5F table slots, 0x0782 default mode.
 */
#include <linux/kernel.h>
#include <linux/sysfs.h>
#include "inou_ec.h"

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
DEVICE_ATTR_RO(default_mode);

static const char *inou_fan_mode_name(u8 mode)
{
	switch (mode) {
	case EC_FAN_MODE_NORMAL: return "normal";
	case EC_FAN_MODE_TURBO: return "turbo";
	case EC_FAN_MODE_FANBOOST: return "fanboost";
	case 0x40: return "fanboost";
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

static ssize_t fan_mode_show(struct device *dev, struct device_attribute *attr, char *buf)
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

	ret = inou_fan_mode_value(buf, &mode);
	if (ret)
		return ret;

	mutex_lock(&ec->lock);
	ret = inou_write_locked(ec, EC_FAN_MODE, mode);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}
DEVICE_ATTR_RW(fan_mode);

static ssize_t fan_duty_show(struct device *dev, struct device_attribute *attr, char *buf)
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

	if (sscanf(buf, "%u %u", &left, &right) != 2 || left > 100 || right > 100)
		return -EINVAL;
	mutex_lock(&ec->lock);
	ret = inou_write_locked(ec, EC_FAN_MODE, EC_FAN_MODE_CUSTOM);
	if (!ret)
		ret = inou_write_locked(ec, EC_FAN_L_DUTY, left * 2);
	if (!ret)
		ret = inou_write_locked(ec, EC_FAN_R_DUTY, right * 2);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}
DEVICE_ATTR_RW(fan_duty);

/* 96B fan curve — structured 6×16 */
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

	while (*p) {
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
DEVICE_ATTR_RW(fan_curve);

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
		ret = inou_read_locked(ec, EC_FAN_TABLE_STATUS1, &s1);
		if (!ret)
			ret = inou_read_locked(ec, EC_FAN_TABLE_STATUS2, &s2);
	}
	if (!ret)
		ret = inou_write_locked(ec, EC_AP_EXIST, 1);
	else
		inou_write_locked(ec, EC_AP_EXIST, 1);
	mutex_unlock(&ec->lock);
	return ret ? ret : count;
}
DEVICE_ATTR_RW(fan_table_slot);

static ssize_t fan_rpm_show(struct device *dev, struct device_attribute *attr, char *buf)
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
DEVICE_ATTR_RO(fan_rpm);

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
DEVICE_ATTR_RO(cpu_power_limits);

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
DEVICE_ATTR_RO(gpu_power);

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
DEVICE_ATTR_RO(operating_mode);
