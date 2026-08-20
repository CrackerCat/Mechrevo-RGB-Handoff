# SPDX-License-Identifier: GPL-2.0-only
obj-m += inou_ec.o

KDIR ?= /lib/modules/$(shell uname -r)/build
LLVM ?= 1
PWD := $(CURDIR)

.PHONY: all clean
all:
	$(MAKE) LLVM=$(LLVM) -C $(KDIR) M=$(PWD) modules

clean:
	$(MAKE) LLVM=$(LLVM) -C $(KDIR) M=$(PWD) clean
