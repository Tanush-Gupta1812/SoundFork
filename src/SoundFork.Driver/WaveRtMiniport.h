//
// SoundFork Speaker Virtual Audio Driver (Render-Only)
// Derived from Microsoft SysVAD sample (Ms-PL).
//

#pragma once

#include "Driver.h"

NTSTATUS CreateWaveRtMiniport(
    _Out_ PUNKNOWN* Unknown,
    _In_opt_ REFCLSID ClassId,
    _In_opt_ PUNKNOWN UnknownOuter,
    _When_((PoolType & NonPagedPoolMustSucceed) != 0,
        __drv_reportError("Must succeed pool allocations are forbidden. Allocate instead from a non-must-succeed pool."))
    _In_ POOL_TYPE PoolType,
    _In_opt_ PUNKNOWN UnknownAdapter,
    _In_opt_ PVOID DeviceContext,
    _In_opt_ PENDPOINT_MINIPAIR MiniportPair);

NTSTATUS CreateWaveRtMiniport(
    _Out_ PUNKNOWN* Unknown,
    _In_ REFCLSID ClassId,
    _In_opt_ PUNKNOWN UnknownOuter,
    _In_ POOL_TYPE PoolType);
