// SPDX-License-Identifier: GPL-2.0-only
/*
 * inou_ec_main — probe, device groups, module glue.
 *
 * All EC writes are decoded; no raw address is exposed.
 */
#include <linux/acpi.h>
#include <linux/kernel.h>
#include <linux/module.h>
#include "inou_ec.h"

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

	mutex_lock(&ec->lock);
	ret = inou_read_locked(ec, EC_PROJECT_ID, &project);
	if (!ret)
		ret = inou_read_locked(ec, EC_KEYBOARD_ID, &keyboard);
	mutex_unlock(&ec->lock);
	if (ret)
		return ret;
	if (project != 0x1a || keyboard != 0x01) {
		dev_info(&adev->dev,
			 "unsupported INOU project 0x%02x keyboard 0x%02x\n",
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
