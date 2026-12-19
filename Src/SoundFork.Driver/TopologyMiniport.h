//
// SoundFork Speaker Virtual Audio Driver (Render-Only)
// Derived from Microsoft SysVAD sample (Ms-PL).
//

#pragma once

#include "Driver.h"

NTSTATUS CreateTopologyMiniport(
    _Out_ PUNKNOWN* Unknown,
    _In_ REFCLSID ClassId,
    _In_opt_ PUNKNOWN UnknownOuter,
    _In_ POOL_TYPE PoolType);
