//
// SoundFork Speaker Virtual Audio Driver (Render-Only)
// Derived from Microsoft SysVAD sample (Ms-PL).
//

#pragma once

#include <portcls.h>
#include <stdunk.h>
#include <ksdebug.h>

constexpr ULONG SoundForkPoolTag = 'kFSF';
constexpr ULONG MaxSpeakerChannels = 2;

extern "C" DRIVER_INITIALIZE DriverEntry;
NTSTATUS AddDevice(_In_ PDRIVER_OBJECT DriverObject, _In_ PDEVICE_OBJECT PhysicalDeviceObject);
NTSTATUS StartDevice(_In_ PDEVICE_OBJECT DeviceObject, _In_ PIRP Irp, _In_ PRESOURCELIST ResourceList);
