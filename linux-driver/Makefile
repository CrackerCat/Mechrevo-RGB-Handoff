# SPDX-License-Identifier: GPL-2.0-only
obj-m += inou_ec.o
inou_ec-objs := inou_ec_main.o inou_ec_core.o inou_ec_kb.o inou_ec_power.o inou_ec_fan.o

KDIR ?= /lib/modules/$(shell uname -r)/build
LLVM ?= 1
PWD := $(CURDIR)

.PHONY: all clean
all:
	$(MAKE) LLVM=$(LLVM) -C $(KDIR) M=$(PWD) modules

clean:
	$(MAKE) LLVM=$(LLVM) -C $(KDIR) M=$(PWD) clean
