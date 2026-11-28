//
// SoundFork Speaker Virtual Audio Driver (Render-Only)
// Derived from Microsoft SysVAD sample (Ms-PL).
//

#include "Driver.h"
#include "WaveRtMiniport.h"
#include "TopologyMiniport.h"

namespace
{
    NTSTATUS InstallSubdevice(
        _In_ PDEVICE_OBJECT DeviceObject,
        _In_ PIRP Irp,
        _In_ PWCHAR Name,
        _In_ REFGUID PortClassId,
        _In_ PFNCREATEINSTANCE CreateMiniport,
        _Out_opt_ PUNKNOWN* OutMiniport)
    {
        NTSTATUS status;
        PPORT port = nullptr;
        PUNKNOWN miniport = nullptr;

        status = PcNewPort(&port, PortClassId);
        if (!NT_SUCCESS(status))
        {
            return status;
        }

        status = CreateMiniport(&miniport, nullptr, NonPagedPoolNx, nullptr, GUID_NULL);
        if (!NT_SUCCESS(status))
        {
            port->Release();
            return status;
        }

        status = port->Init(DeviceObject, Irp, miniport, nullptr, nullptr);
        if (NT_SUCCESS(status))
        {
            status = PcRegisterSubdevice(DeviceObject, Name, port);
        }

        if (NT_SUCCESS(status) && OutMiniport != nullptr)
        {
            *OutMiniport = miniport;
            miniport->AddRef();
        }

        miniport->Release();
        port->Release();
        return status;
    }
}

extern "C" NTSTATUS DriverEntry(
    _In_ PDRIVER_OBJECT DriverObject,
    _In_ PUNICODE_STRING RegistryPath)
{
    ExInitializeDriverRuntime(DrvRtPoolNxOptIn);
    return PcInitializeAdapterDriver(
        DriverObject,
        RegistryPath,
        AddDevice);
}

NTSTATUS AddDevice(
    _In_ PDRIVER_OBJECT DriverObject,
    _In_ PDEVICE_OBJECT PhysicalDeviceObject)
{
    return PcAddAdapterDevice(
        DriverObject,
        PhysicalDeviceObject,
        StartDevice,
        2, // WaveSpeaker + TopologySpeaker
        0);
}

NTSTATUS StartDevice(
    _In_ PDEVICE_OBJECT DeviceObject,
    _In_ PIRP Irp,
    _In_ PRESOURCELIST ResourceList)
{
    UNREFERENCED_PARAMETER(ResourceList);

    PUNKNOWN waveUnknown = nullptr;
    PUNKNOWN topoUnknown = nullptr;

    NTSTATUS status = InstallSubdevice(
        DeviceObject,
        Irp,
        L"WaveSpeaker",
        CLSID_PortWaveRT,
        CreateWaveRtMiniport,
        &waveUnknown);

    if (NT_SUCCESS(status))
    {
        status = InstallSubdevice(
            DeviceObject,
            Irp,
            L"TopologySpeaker",
            CLSID_PortTopology,
            CreateTopologyMiniport,
            &topoUnknown);
    }

    if (NT_SUCCESS(status))
    {
        status = PcRegisterPhysicalConnection(
            DeviceObject,
            waveUnknown,
            1, // Bridge pin
            topoUnknown,
            0); // LineIn pin
    }

    if (topoUnknown != nullptr)
    {
        topoUnknown->Release();
    }

    if (waveUnknown != nullptr)
    {
        waveUnknown->Release();
    }

    return status;
}
