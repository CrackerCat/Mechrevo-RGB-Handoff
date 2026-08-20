// SPDX-License-Identifier: GPL-2.0-only
/*
 * inou_ec.h — shared definitions for the Uniwill INOU EC driver.
 *
 * No raw EC interface is exposed.  All EC access is via structured
 * helpers in inou_ec_core.c.
 */
#ifndef _INOU_EC_H
#define _INOU_EC_H

#include <linux/acpi.h>
#include <linux/device.h>
#include <linux/mutex.h>
#include <linux/sysfs.h>

#define INOU_HID "INOU0000"

#define EC_MAX_ADDR 0x0fff
#define EC_PROJECT_ID 0x0740
#define EC_KEYBOARD_ID 0x073c

/* Keyboard / RGB */
#define EC_KB_R 0x0769
#define EC_KB_G 0x076a
#define EC_KB_B 0x076b
#define EC_KB_TRIGGER 0x0767
#define EC_KB_ENABLE 0x078c
#define EC_KB_TRIGGER_RGB 0x20
#define EC_KB_POWER_PREP 0x07c5
#define EC_KB_POWER_DISABLED 0x02

/* Fan / power */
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

/* v0.7 extensions */
#define EC_STATUS_BYTE 0x07A5
#define EC_STATUS_QUIET_ENABLE 0x04
#define EC_SMART_BALANCE 0x07AC
#define EC_SMART_BALANCE_ENABLE 0x02

#define EC_AP_EXIST 0x0741
#define EC_FAN_TABLE_CTRL 0x0F5F
#define EC_FAN_TABLE_STATUS1 0x0F5D
#define EC_FAN_TABLE_STATUS2 0x0F5E
#define EC_FAN_TABLE_BASE 0x0F00
#define EC_FAN_TABLE_SIZE 96

struct inou_ec {
	struct acpi_device *adev;
	acpi_handle handle;
	struct mutex lock;
};

static inline struct inou_ec *inou_get(struct device *dev)
{
	return acpi_driver_data(to_acpi_device(dev));
}

/* core helpers — serialised, 6–7 ms delay after each ACPI call */
int inou_ecrr(acpi_handle handle, u16 addr, u8 *out);
int inou_ecrw(acpi_handle handle, u16 addr, u8 value);
int inou_read_locked(struct inou_ec *ec, u16 addr, u8 *value);
int inou_write_locked(struct inou_ec *ec, u16 addr, u8 value);
int inou_update_bits_locked(struct inou_ec *ec, u16 addr, u8 mask, u8 value);
int inou_rewrite_locked(struct inou_ec *ec, u16 addr);
int inou_read_fan_table_locked(struct inou_ec *ec, u8 out[EC_FAN_TABLE_SIZE]);
int inou_write_fan_table_locked(struct inou_ec *ec, const u8 in[EC_FAN_TABLE_SIZE]);

/* attribute declarations — defined in kb/power/fan .c files */
extern struct device_attribute dev_attr_project_id;
extern struct device_attribute dev_attr_keyboard_id;
extern struct device_attribute dev_attr_rgb;
extern struct device_attribute dev_attr_brightness;
extern struct device_attribute dev_attr_effect;
extern struct device_attribute dev_attr_keyboard_power;
extern struct device_attribute dev_attr_battery_health;
extern struct device_attribute dev_attr_shutdown_usb_power;
extern struct device_attribute dev_attr_ac_recovery;
extern struct device_attribute dev_attr_quiet_mode;
extern struct device_attribute dev_attr_smart_balance;
extern struct device_attribute dev_attr_default_mode;
extern struct device_attribute dev_attr_fan_mode;
extern struct device_attribute dev_attr_fan_duty;
extern struct device_attribute dev_attr_fan_curve;
extern struct device_attribute dev_attr_fan_table_slot;
extern struct device_attribute dev_attr_fan_rpm;
extern struct device_attribute dev_attr_cpu_power_limits;
extern struct device_attribute dev_attr_gpu_power;
extern struct device_attribute dev_attr_operating_mode;

#endif /* _INOU_EC_H */
