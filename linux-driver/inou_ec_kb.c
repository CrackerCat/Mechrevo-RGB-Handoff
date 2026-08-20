// SPDX-License-Identifier: GPL-2.0-only
/*
 * inou_ec_kb — keyboard / RGB decoded controls.
 *
 * Addresses 0x0769-0x076B (RGB), 0x078C (brightness/power), 0x0767 trigger.
 */
#include <linux/kernel.h>
#include <linux/sysfs.h>
#include "inou_ec.h"

static int inou_trigger_rgb_locked(struct inou_ec *ec)
{
	u8 trigger;
	int ret;

	ret = inou_read_locked(ec, EC_KB_TRIGGER, &trigger);
	if (ret)
		return ret;
	return inou_write_locked(ec, EC_KB_TRIGGER, trigger | EC_KB_TRIGGER_RGB);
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

/* identity — read-only gate, never writes */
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
DEVICE_ATTR_RO(project_id);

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
DEVICE_ATTR_RO(keyboard_id);

/* RGB 0..50 levels */
static ssize_t rgb_show(struct device *dev, struct device_attribute *attr, char *buf)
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

	if (sscanf(buf, "%u %u %u", &r, &g, &b) != 3 || r > 50 || g > 50 || b > 50)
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
DEVICE_ATTR_RW(rgb);

static int inou_set_brightness_locked(struct inou_ec *ec, unsigned int level)
{
	u8 data;
	int ret;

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
DEVICE_ATTR_RW(brightness);

static ssize_t effect_show(struct device *dev, struct device_attribute *attr, char *buf)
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
DEVICE_ATTR_RW(effect);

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
DEVICE_ATTR_RW(keyboard_power);
