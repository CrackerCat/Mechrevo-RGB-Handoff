// SPDX-License-Identifier: GPL-2.0-only
/*
 * inou_ec_core — low-level ECRR/ECRW serialisation for INOU0000.
 *
 * All access is 6–7 ms delayed and protected by ec->lock.
 * No raw interface is exposed.
 */
#include <linux/acpi.h>
#include <linux/delay.h>
#include <linux/errno.h>
#include "inou_ec.h"

int inou_ecrr(acpi_handle handle, u16 addr, u8 *out)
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
	usleep_range(6000, 7000);
	if (ACPI_FAILURE(status))
		return -EIO;
	*out = (u8)val;
	return 0;
}

int inou_ecrw(acpi_handle handle, u16 addr, u8 value)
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

int inou_read_locked(struct inou_ec *ec, u16 addr, u8 *value)
{
	return inou_ecrr(ec->handle, addr, value);
}

int inou_write_locked(struct inou_ec *ec, u16 addr, u8 value)
{
	return inou_ecrw(ec->handle, addr, value);
}

int inou_update_bits_locked(struct inou_ec *ec, u16 addr, u8 mask, u8 value)
{
	u8 data;
	int ret;

	ret = inou_read_locked(ec, addr, &data);
	if (ret)
		return ret;
	data = (data & ~mask) | (value & mask);
	return inou_write_locked(ec, addr, data);
}

int inou_rewrite_locked(struct inou_ec *ec, u16 addr)
{
	u8 data;
	int ret;

	ret = inou_read_locked(ec, addr, &data);
	if (ret)
		return ret;
	return inou_write_locked(ec, addr, data);
}

int inou_read_fan_table_locked(struct inou_ec *ec, u8 out[EC_FAN_TABLE_SIZE])
{
	int i, ret;

	for (i = 0; i < EC_FAN_TABLE_SIZE; i++) {
		ret = inou_read_locked(ec, EC_FAN_TABLE_BASE + i, &out[i]);
		if (ret)
			return ret;
	}
	return 0;
}

int inou_write_fan_table_locked(struct inou_ec *ec, const u8 in[EC_FAN_TABLE_SIZE])
{
	int i, ret;

	for (i = 0; i < EC_FAN_TABLE_SIZE; i++) {
		ret = inou_write_locked(ec, EC_FAN_TABLE_BASE + i, in[i]);
		if (ret)
			return ret;
	}
	return 0;
}
