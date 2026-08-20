'use strict';

/*
 * Passive trace for the Mechrevo Control Center hardware path.
 * It never replaces functions, changes arguments, or invokes a hardware API.
 *
 * EC reads are de-duplicated for ten seconds to keep sensor polling manageable.
 * Every write is emitted. Repeated-read events include the number suppressed.
 */

const attached = new Set();
const deviceHandles = new Map();
const installedAcpiModules = new Set();
const readCache = new Map();
const installedUefiModules = new Set();
const seenManagedEcFrames = new Set();
const managedEcFrameLimit = 4096;
const READ_REPEAT_MS = 10000;
let sequence = 0;

const IOCTL_NAMES = {
  '0032c004': 'IOCTL_ACPI_EVAL_METHOD',
  '9c40a480': 'CMREAD',
  '9c40a484': 'CMWRITE',
  '9c40a488': 'ECREAD',
  '9c40a48c': 'ECWRITE',
  '9c40a490': 'MMREADB',
  '9c40a494': 'MMREADD',
  '9c40a498': 'MMWRITEB',
  '9c40a49c': 'MMWRITED',
  '9c40a4a0': 'PEREAD',
  '9c40a4a4': 'PEWRITE',
  '9c40a4c0': 'IOREAD',
  '9c40a4c4': 'IOWRITE',
  '9c40a4c8': 'INIOREAD',
  '9c40a4cc': 'INIOWRITE',
  '9c40a4d0': 'TMPREAD1',
  '9c40a4d4': 'TMPREAD2',
  '9c40a4d8': 'TMPREAD3',
  '9c40a4dc': 'TMPWRITE1',
  '9c40a4e0': 'TMPWRITE2',
  '9c40a4e4': 'TMPWRITE3',
  '9c40a500': 'SMAPCTABLE',
  '9c40a504': 'CUSTOMCTL'
};

const EC_NAMES = {
  0x0454: 'ecOEM_EC_VER',
  0x0456: 'ADDR_SystemID',
  0x045b: 'ADDR_SILENTMODE_STATUS_BYTE',
  0x0464: 'ADDR_EC_MAIN_FAN_RPM_BYTE1',
  0x0465: 'ADDR_EC_MAIN_FAN_RPM_BYTE2',
  0x046b: 'ADDR_EC_SECOND_FAN_RPM_BYTE2',
  0x046c: 'ADDR_EC_SECOND_FAN_RPM_BYTE1',
  0x0490: 'ecPowSource',
  0x0494: 'ADDR_BATTERY_ALERT_BYTE',
  0x04a2: 'ecBt1Temperature',
  0x04ab: 'ecBt1RSOC',
  0x0726: 'ADDR_AP_OEM_BYTE9/AC_RECOVERY_BIT_0x08',
  0x0727: 'ADDR_ESHUTTER_STATUS/ADDR_CPU_DOUBLE_FLAG_SUPPORT',
  0x0730: 'ADDR_GAMING_PL1_DEFAULT_VALUE',
  0x0731: 'ADDR_GAMING_PL2_DEFAULT_VALUE',
  0x0732: 'ADDR_GAMING_PL4_DEFAULT_VALUE',
  0x0734: 'ADDR_OFFICE_PL1_DEFAULT_VALUE',
  0x0735: 'ADDR_OFFICE_PL2_DEFAULT_VALUE',
  0x0736: 'ADDR_OFFICE_PL4_DEFAULT_VALUE',
  0x0740: 'ADDR_PROJECT_ID_BYTE',
  0x0743: 'ADDR_ConfigurableTGP_DynamicBoost_CTRL_BYTE',
  0x0744: 'ADDR_ConfigurableTGP_VALUE',
  0x0745: 'ADDR_DynamicBoost_TotalProcessingPowerTarget_VALUE',
  0x0746: 'ADDR_DynamicBoost_MaxinumTGP_VALUE',
  0x0751: 'ADDR_MAFAN_CONTROL_BYTE',
  0x075b: 'ADDR_EC_MAIN_FAN_L_DUTY_BYTE',
  0x075c: 'ADDR_EC_MAIN_FAN_R_DUTY_BYTE',
  0x0765: 'ADDR_SUPPORT_BYTE1',
  0x0766: 'ADDR_SUPPORT_BYTE2',
  0x0767: 'ADDR_TRIGGER_BYTE',
  0x0768: 'ADDR_STAUTS_BYTE',
  0x0769: 'ADDR_RGBKB_LEVEL_R',
  0x076a: 'ADDR_RGBKB_LEVEL_G',
  0x076b: 'ADDR_RGBKB_LEVEL_B',
  0x076c: 'ADDR_RGBKB_LEVEL_DEFAULT_R',
  0x076d: 'ADDR_RGBKB_LEVEL_DEFAULT_G',
  0x076e: 'ADDR_RGBKB_LEVEL_DEFAULT_B',
  0x0783: 'ADDR_PL1_SETTING_VALUE',
  0x0784: 'ADDR_PL2_SETTING_VALUE',
  0x0785: 'ADDR_PL4_SETTING_VALUE',
  0x0786: 'ADDR_TimAP_TccOffset_Setting',
  0x0787: 'ADDR_TimAP_FanSwitchSpeedT100mSec',
  0x078c: 'ADDR_SINGLEKBL_ENABLE',
  0x07a6: 'BATTERY_HEALTH_MODE_BITS_0x30',
  0x07a7: 'ADDR_BATTERYSAVER_PL1_DEFAULT_VALUE',
  0x07a8: 'ADDR_BATTERYSAVER_PL2_DEFAULT_VALUE',
  0x07a9: 'ADDR_BATTERYSAVER_PL4_DEFAULT_VALUE',
  0x07ac: 'SmartBalance',
  0x07b9: 'ADDR_BATTERY_CHARGE_LIMIT_UP',
  0x07c5: 'SINGLEZONE_POWER_PREP',
  0x07cc: 'ADDR_COMPLEX_POWER_STATUS',
  0x07d0: 'ADDR_BATTERY_CHARGE_LIMIT_DOWN',
  0x07d1: 'AP_SSDTempr',
  0x07e8: 'ADDR_EC_DEFAULT_MODE',
  0x07f8: 'PowerLight_LEDPWM',
  0x0f5d: 'ADDR_RAMFAN1P5_TABLE_STATUS1',
  0x0f5e: 'ADDR_RAMFAN1P5_TABLE_STATUS2',
  0x0f5f: 'ADDR_RAMFAN1P5_TABLE_CTRL'
};

function now() {
  return new Date().toISOString();
}

function threadId() {
  try {
    return Process.getCurrentThreadId();
  } catch (_) {
    return -1;
  }
}

function emit(kind, fields) {
  sequence += 1;
  console.log(JSON.stringify(Object.assign({
    ts: now(),
    seq: sequence,
    tid: threadId(),
    kind: kind
  }, fields)));
}

function ptrText(value) {
  try {
    return value.toString();
  } catch (_) {
    return '<invalid>';
  }
}

function hex(value, width) {
  return '0x' + (value >>> 0).toString(16).padStart(width, '0');
}

function ioctlName(code) {
  return IOCTL_NAMES[(code >>> 0).toString(16).padStart(8, '0')] || 'UNKNOWN';
}

function ecName(address) {
  return EC_NAMES[address] || null;
}

function stack(context) {
  try {
    return Thread.backtrace(context, Backtracer.ACCURATE)
      .slice(0, 20)
      .map(function (address) {
        const symbol = DebugSymbol.fromAddress(address);
        const module = Process.findModuleByAddress(address);
        if (symbol && symbol.name)
          return symbol.toString();
        if (module)
          return module.name + '+' + address.sub(module.base);
        return address.toString();
      });
  } catch (error) {
    return ['<backtrace failed: ' + error + '>'];
  }
}

function bytes(pointer, length, cap) {
  if (pointer.isNull() || length === 0)
    return '';
  const safeLength = Math.min(length, cap || 128);
  try {
    return hexdump(pointer, {
      offset: 0,
      length: safeLength,
      header: false,
      ansi: false
    });
  } catch (error) {
    return '<read failed: ' + error + '>';
  }
}

function readU32(pointer, length, offset) {
  if (pointer.isNull() || length < offset + 4)
    return null;
  try {
    return pointer.add(offset).readU32();
  } catch (_) {
    return null;
  }
}

function repeatedRead(source, address, value) {
  const key = source + ':' + address.toString(16);
  const time = Date.now();
  const previous = readCache.get(key);
  if (previous && previous.value === value && time - previous.emittedAt < READ_REPEAT_MS) {
    previous.suppressed += 1;
    return null;
  }
  const suppressed = previous ? previous.suppressed : 0;
  readCache.set(key, { value: value, emittedAt: time, suppressed: 0 });
  return suppressed;
}

function attachOnce(address, name, callbacks) {
  if (address === null)
    return false;
  const key = address.toString();
  if (attached.has(key))
    return true;
  Interceptor.attach(address, callbacks);
  attached.add(key);
  emit('hook-installed', { name: name, address: key });
  return true;
}

function collectManagedFrames(context) {
  const frames = [];
  try {
    Thread.backtrace(context, Backtracer.ACCURATE).slice(0, 24).forEach(function (address) {
      const module = Process.findModuleByAddress(address);
      const moduleName = module === null ? '<jit/unknown>' : module.name;
      const lower = moduleName.toLowerCase();
      // JIT methods are normally outside any loaded module. Keep those frames,
      // plus the GCUService/CLR frames used to cross the managed/native boundary.
      if (module !== null && lower !== 'gcuservice.exe' &&
          lower !== 'coreclr.dll' && lower !== 'clr.dll')
        return;
      frames.push({
        address: address.toString(),
        offset: module === null ? null : address.sub(module.base).toString(),
        module: moduleName,
        symbol: DebugSymbol.fromAddress(address).toString()
      });
    });
  } catch (_) {
  }
  return frames;
}

function emitManagedEcCallers(context, operation, address, value) {
  collectManagedFrames(context).forEach(function (frame) {
    const key = operation + ':' + frame.address + ':' + address;
    if (seenManagedEcFrames.has(key))
      return;
    if (seenManagedEcFrames.size >= managedEcFrameLimit)
      seenManagedEcFrames.clear();
    seenManagedEcFrames.add(key);
    emit('managed-ec-caller', {
      operation: operation,
      address: hex(address, 4),
      value: value === null ? null : hex(value & 0xff, 2),
      caller: frame
    });
  });
}

function readWideString(pointer) {
  if (pointer.isNull())
    return '';
  try {
    return pointer.readUtf16String();
  } catch (_) {
    return '<invalid>';
  }
}

function installFirmwareVariableHook(module, name) {
  const write = name.indexOf('SetFirmwareEnvironmentVariable') === 0;
  const extended = name.indexOf('ExW') !== -1;
  attachOnce(module.findExportByName(name), name, {
    onEnter(args) {
      this.started = Date.now();
      this.variable = readWideString(args[0]);
      this.guid = readWideString(args[1]);
      this.buffer = args[2];
      this.size = args[3].toUInt32();
      this.attributePointer = extended && !write ? args[4] : null;
      this.attributes = extended && write ? args[4].toUInt32() : null;
      this.callstack = stack(this.context);
      if (write)
        this.data = bytes(this.buffer, this.size, 512);
    },
    onLeave(retval) {
      const result = retval.toUInt32();
      let attributes = this.attributes;
      if (!write && this.attributePointer !== null) {
        try {
          attributes = this.attributePointer.isNull() ? null : this.attributePointer.readU32();
        } catch (_) {
        }
      }
      emit(write ? 'firmware-variable-write' : 'firmware-variable-read', {
        api: name,
        variable: this.variable,
        guid: this.guid,
        requestedSize: this.size,
        returnedSize: write ? null : result,
        attributes: attributes,
        data: write ? this.data : bytes(this.buffer, Math.min(result, this.size), 512),
        result: result,
        durationMs: Date.now() - this.started,
        stack: this.callstack
      });
    }
  });
}

function installCreateFileHook(module, exportName, wide) {
  attachOnce(module.findExportByName(exportName), exportName, {
    onEnter(args) {
      this.path = '';
      try {
        this.path = wide ? args[0].readUtf16String() : args[0].readAnsiString();
      } catch (_) {
      }
    },
    onLeave(retval) {
      if (!this.path || !this.path.toLowerCase().includes('acpidriver'))
        return;
      if (retval.isNull() || retval.equals(ptr(-1)))
        return;
      const handle = retval.toString();
      deviceHandles.set(handle, this.path);
      emit('device-open', { handle: handle, path: this.path });
    }
  });
}

function installWin32Hooks() {
  const kernel32 = Process.getModuleByName('kernel32.dll');
  installCreateFileHook(kernel32, 'CreateFileW', true);
  installCreateFileHook(kernel32, 'CreateFileA', false);

  attachOnce(kernel32.findExportByName('CloseHandle'), 'CloseHandle', {
    onEnter(args) {
      const handle = args[0].toString();
      if (deviceHandles.has(handle)) {
        emit('device-close', { handle: handle, path: deviceHandles.get(handle) });
        deviceHandles.delete(handle);
      }
    }
  });

  attachOnce(kernel32.findExportByName('DeviceIoControl'), 'DeviceIoControl', {
    onEnter(args) {
      const handle = args[0].toString();
      const code = args[1].toUInt32();
      const path = deviceHandles.get(handle) || '';
      const acpiIoctl = code === 0x0032c004 ||
        (((code & 0xfffff000) >>> 0) === 0x9c40a000);
      this.trace = path.toLowerCase().includes('acpidriver') || acpiIoctl;
      if (!this.trace)
        return;

      this.started = Date.now();
      this.handle = handle;
      this.code = code;
      this.codeName = ioctlName(code);
      this.path = path || '<opened before attach>';
      this.input = args[2];
      this.inputLength = args[3].toUInt32();
      this.output = args[4];
      this.outputLength = args[5].toUInt32();
      this.bytesReturned = args[6];
      this.address = readU32(this.input, this.inputLength, 0);
      this.value = readU32(this.input, this.inputLength, 4);
      this.callstack = stack(this.context);

      if (this.codeName === 'ECREAD')
        return;
      if (this.codeName === 'ECWRITE')
        return;

      emit('ioctl-enter', {
        handle: this.handle,
        path: this.path,
        code: hex(this.code, 8),
        name: this.codeName,
        inputLength: this.inputLength,
        input: bytes(this.input, this.inputLength),
        outputLength: this.outputLength,
        stack: this.callstack
      });
    },
    onLeave(retval) {
      if (!this.trace)
        return;

      let returned = this.outputLength;
      try {
        if (!this.bytesReturned.isNull())
          returned = this.bytesReturned.readU32();
      } catch (_) {
      }

      const result = retval.toInt32();
      const durationMs = Date.now() - this.started;
      if (this.codeName === 'ECREAD') {
        const value = readU32(this.output, Math.min(returned, this.outputLength), 0);
        if (this.address === null || value === null)
          return;
        const suppressed = repeatedRead('ioctl', this.address, value);
        if (suppressed === null)
          return;
        emit('ec-read', {
          layer: 'ioctl',
          handle: this.handle,
          code: hex(this.code, 8),
          address: hex(this.address, 4),
          addressName: ecName(this.address),
          value: hex(value & 0xff, 2),
          rawValue: hex(value, 8),
          result: result,
          durationMs: durationMs,
          suppressed: suppressed,
          stack: this.callstack
        });
        return;
      }

      if (this.codeName === 'ECWRITE') {
        emit('ec-write', {
          layer: 'ioctl',
          handle: this.handle,
          code: hex(this.code, 8),
          address: this.address === null ? null : hex(this.address, 4),
          addressName: this.address === null ? null : ecName(this.address),
          value: this.value === null ? null : hex(this.value & 0xff, 2),
          rawValue: this.value === null ? null : hex(this.value, 8),
          result: result,
          durationMs: durationMs,
          stack: this.callstack
        });
        return;
      }

      emit('ioctl-leave', {
        handle: this.handle,
        code: hex(this.code, 8),
        name: this.codeName,
        result: result,
        durationMs: durationMs,
        bytesReturned: returned,
        output: bytes(this.output, Math.min(returned, this.outputLength))
      });
    }
  });

  [
    'GetFirmwareEnvironmentVariableW',
    'GetFirmwareEnvironmentVariableExW',
    'SetFirmwareEnvironmentVariableW',
    'SetFirmwareEnvironmentVariableExW'
  ].forEach(function (name) {
    installFirmwareVariableHook(kernel32, name);
  });
}

function installAcpiDllHooks(module) {
  const moduleKey = module.path.toLowerCase();
  if (installedAcpiModules.has(moduleKey))
    return;
  installedAcpiModules.add(moduleKey);
  emit('acpi-module', {
    module: module.name,
    path: module.path,
    base: module.base.toString(),
    size: module.size
  });

  const readAddress = module.findExportByName('ReadEC');
  attachOnce(readAddress, module.name + '!ReadEC', {
    onEnter(args) {
      this.started = Date.now();
      this.address = args[0].toUInt32();
      this.callstack = stack(this.context);
      emitManagedEcCallers(this.context, 'read', this.address, null);
    },
    onLeave(retval) {
      const value = retval.toUInt32();
      const suppressed = repeatedRead('export', this.address, value);
      if (suppressed === null)
        return;
      emit('ec-read', {
        layer: 'export',
        module: module.name,
        address: hex(this.address, 4),
        addressName: ecName(this.address),
        value: hex(value & 0xff, 2),
        rawValue: hex(value, 8),
        durationMs: Date.now() - this.started,
        suppressed: suppressed,
        stack: this.callstack
      });
    }
  });

  const names = [
    'WriteEC',
    'WriteIO',
    'WriteIndexIO',
    'WriteCMOS',
    'WriteMEMB',
    'WritePCI',
    'TempWrite1',
    'TempWrite2',
    'TempWrite3',
    'SMAPCTable'
  ];

  names.forEach(function (name) {
    const address = module.findExportByName(name);
    attachOnce(address, module.name + '!' + name, {
      onEnter(args) {
        this.started = Date.now();
        this.name = name;
        this.values = [0, 1, 2, 3].map(function (index) {
          return ptrText(args[index]);
        });
        this.callstack = stack(this.context);
        if (name === 'WriteEC') {
          this.ecAddress = args[0].toUInt32();
          this.ecValue = args[1].toUInt32();
          emitManagedEcCallers(this.context, 'write', this.ecAddress, this.ecValue);
        }
      },
      onLeave(retval) {
        const fields = {
          layer: 'export',
          module: module.name,
          name: this.name,
          args: this.values,
          result: ptrText(retval),
          durationMs: Date.now() - this.started,
          stack: this.callstack
        };
        if (this.name === 'WriteEC') {
          fields.address = hex(this.ecAddress, 4);
          fields.addressName = ecName(this.ecAddress);
          fields.value = hex(this.ecValue & 0xff, 2);
          fields.rawValue = hex(this.ecValue, 8);
          emit('ec-write', fields);
        } else {
          emit('export-call', fields);
        }
      }
    });
  });
}

function uefiRange(args) {
  const start = args[0].toInt32();
  const end = args[1].toInt32();
  const length = end >= start && end - start < 0x200 ? end - start + 1 : 0;
  return { start: start, end: end, length: length, data: args[2] };
}

function installUefiDllHooks(module) {
  const moduleKey = module.path.toLowerCase();
  if (installedUefiModules.has(moduleKey))
    return;
  installedUefiModules.add(moduleKey);
  emit('uefi-module', {
    module: module.name,
    path: module.path,
    base: module.base.toString(),
    size: module.size
  });

  ['ReadUefi', 'ReadUefiExt', 'ReadUefiGPU'].forEach(function (name) {
    attachOnce(module.findExportByName(name), module.name + '!' + name, {
      onEnter(args) {
        this.started = Date.now();
        this.range = uefiRange(args);
        this.callstack = stack(this.context);
      },
      onLeave(retval) {
        emit('uefi-read', {
          module: module.name,
          name: name,
          startOffset: this.range.start,
          endOffset: this.range.end,
          length: this.range.length,
          data: bytes(this.range.data, this.range.length, 512),
          result: ptrText(retval),
          durationMs: Date.now() - this.started,
          stack: this.callstack
        });
      }
    });
  });

  ['WriteUefi', 'WriteUefiExt'].forEach(function (name) {
    attachOnce(module.findExportByName(name), module.name + '!' + name, {
      onEnter(args) {
        this.started = Date.now();
        this.range = uefiRange(args);
        this.data = bytes(this.range.data, this.range.length, 512);
        this.callstack = stack(this.context);
      },
      onLeave(retval) {
        emit('uefi-write', {
          module: module.name,
          name: name,
          startOffset: this.range.start,
          endOffset: this.range.end,
          length: this.range.length,
          data: this.data,
          result: ptrText(retval),
          durationMs: Date.now() - this.started,
          stack: this.callstack
        });
      }
    });
  });
}

function scanHardwareModules() {
  Process.enumerateModules().forEach(function (module) {
    const name = module.name.toLowerCase();
    if (name === 'acpidriverdll.dll')
      installAcpiDllHooks(module);
    else if (name === 'uefi_firmware.dll')
      installUefiDllHooks(module);
  });
}

installWin32Hooks();
scanHardwareModules();

let observerMode = 'poll';
if (typeof Process.attachModuleObserver === 'function') {
  Process.attachModuleObserver({
    onAdded(module) {
      const name = module.name.toLowerCase();
      if (name === 'acpidriverdll.dll')
        installAcpiDllHooks(module);
      else if (name === 'uefi_firmware.dll')
        installUefiDllHooks(module);
    }
  });
  observerMode = 'native';
} else {
  setInterval(scanHardwareModules, 1000);
}

rpc.exports = {
  marker: function (label, captureId) {
    emit('marker', {
      label: String(label),
      captureId: String(captureId)
    });
    return sequence;
  }
};

emit('ready', {
  pid: Process.id,
  process: Process.mainModule.name,
  moduleObserver: observerMode,
  readRepeatMs: READ_REPEAT_MS,
  note: 'passive trace only; EC, IOCTL and UEFI writes logged; unique managed EC callers emitted for dynamic-address attribution; repeated EC reads de-duplicated'
});
