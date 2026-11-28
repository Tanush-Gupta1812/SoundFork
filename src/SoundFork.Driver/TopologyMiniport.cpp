//
// SoundFork Speaker Virtual Audio Driver (Render-Only)
// Derived from Microsoft SysVAD sample (Ms-PL).
//

#include "TopologyMiniport.h"

namespace
{
    KSDATARANGE TopoBridgeRanges[] =
    {
        {
            sizeof(KSDATARANGE),
            0,
            0,
            0,
            STATICGUIDOF(KSDATAFORMAT_TYPE_AUDIO),
            STATICGUIDOF(KSDATAFORMAT_SUBTYPE_ANALOG),
            STATICGUIDOF(KSDATAFORMAT_SPECIFIER_NONE)
        }
    };

    PKSDATARANGE TopoBridgeRangePointers[] = { &TopoBridgeRanges[0] };

    PCPIN_DESCRIPTOR TopoPins[] =
    {
        // Pin 0: Bridge In from WaveRT
        {
            0, 0, 0,
            nullptr,
            {
                0, nullptr, 0, nullptr,
                SIZEOF_ARRAY(TopoBridgeRangePointers),
                TopoBridgeRangePointers,
                KSPIN_DATAFLOW_IN,
                KSPIN_COMMUNICATION_NONE,
                &KSCATEGORY_AUDIO,
                nullptr,
                0
            }
        },
        // Pin 1: Physical Speaker Output
        {
            0, 0, 0,
            nullptr,
            {
                0, nullptr, 0, nullptr,
                SIZEOF_ARRAY(TopoBridgeRangePointers),
                TopoBridgeRangePointers,
                KSPIN_DATAFLOW_OUT,
                KSPIN_COMMUNICATION_NONE,
                &KSNODETYPE_SPEAKER,
                nullptr,
                0
            }
        }
    };

    NTSTATUS PropertyHandlerVolume(_In_ PPCPROPERTY_REQUEST PropertyRequest);
    NTSTATUS PropertyHandlerMute(_In_ PPCPROPERTY_REQUEST PropertyRequest);

    PCPROPERTY_ITEM VolumeProperties[] =
    {
        {
            &KSPROPSETID_Audio,
            KSPROPERTY_AUDIO_VOLUMELEVEL,
            KSPROPERTY_TYPE_GET | KSPROPERTY_TYPE_SET | KSPROPERTY_TYPE_BASICSUPPORT,
            PropertyHandlerVolume
        }
    };

    PCPROPERTY_ITEM MuteProperties[] =
    {
        {
            &KSPROPSETID_Audio,
            KSPROPERTY_AUDIO_MUTE,
            KSPROPERTY_TYPE_GET | KSPROPERTY_TYPE_SET | KSPROPERTY_TYPE_BASICSUPPORT,
            PropertyHandlerMute
        }
    };

    PCAUTOMATION_TABLE VolumeAutomation = { SIZEOF_ARRAY(VolumeProperties), sizeof(PCPROPERTY_ITEM), VolumeProperties, 0, 0, nullptr, 0, 0, nullptr };
    PCAUTOMATION_TABLE MuteAutomation = { SIZEOF_ARRAY(MuteProperties), sizeof(PCPROPERTY_ITEM), MuteProperties, 0, 0, nullptr, 0, 0, nullptr };

    PCNODE_DESCRIPTOR TopoNodes[] =
    {
        { 0, &VolumeAutomation, &KSNODETYPE_VOLUME, nullptr },
        { 0, &MuteAutomation, &KSNODETYPE_MUTE, nullptr }
    };

    PCCONNECTION_DESCRIPTOR TopoConnections[] =
    {
        { PCFILTER_NODE, 0, 0, 1 },
        { 0, 0, 1, 1 },
        { 1, 0, PCFILTER_NODE, 1 }
    };

    PCFILTER_DESCRIPTOR TopoFilterDescriptor =
    {
        0, nullptr,
        sizeof(PCPIN_DESCRIPTOR), SIZEOF_ARRAY(TopoPins), TopoPins,
        sizeof(PCNODE_DESCRIPTOR), SIZEOF_ARRAY(TopoNodes), TopoNodes,
        SIZEOF_ARRAY(TopoConnections), TopoConnections,
        0, nullptr
    };

    class SoundForkTopologyMiniport final :
        public IMiniportTopology,
        public CUnknown
    {
    public:
        DECLARE_STD_UNKNOWN();
        DEFINE_STD_CONSTRUCTOR(SoundForkTopologyMiniport);

        ~SoundForkTopologyMiniport()
        {
            if (_port != nullptr)
            {
                _port->Release();
                _port = nullptr;
            }
        }

        STDMETHODIMP Init(
            _In_ PUNKNOWN UnknownAdapter,
            _In_ PRESOURCELIST ResourceList,
            _In_ PPORTTOPOLOGY Port) override
        {
            UNREFERENCED_PARAMETER(UnknownAdapter);
            UNREFERENCED_PARAMETER(ResourceList);
            _port = Port;
            _port->AddRef();
            return STATUS_SUCCESS;
        }

        STDMETHODIMP GetDescription(_Out_ PPCFILTER_DESCRIPTOR* Description) override
        {
            *Description = &TopoFilterDescriptor;
            return STATUS_SUCCESS;
        }

        STDMETHODIMP DataRangeIntersection(
            _In_ ULONG PinId,
            _In_ PKSDATARANGE ClientDataRange,
            _In_ PKSDATARANGE MyDataRange,
            _In_ ULONG OutputBufferLength,
            _Out_writes_bytes_to_opt_(OutputBufferLength, *ResultantFormatLength) PVOID ResultantFormat,
            _Out_ PULONG ResultantFormatLength) override
        {
            UNREFERENCED_PARAMETER(PinId);
            UNREFERENCED_PARAMETER(ClientDataRange);
            UNREFERENCED_PARAMETER(MyDataRange);
            UNREFERENCED_PARAMETER(OutputBufferLength);
            UNREFERENCED_PARAMETER(ResultantFormat);
            *ResultantFormatLength = 0;
            return STATUS_NOT_IMPLEMENTED;
        }

        LONG Volume[MaxSpeakerChannels] = { 0, 0 };
        BOOL Mute = FALSE;

    private:
        PPORTTOPOLOGY _port = nullptr;
    };

    STDMETHODIMP SoundForkTopologyMiniport::NonDelegatingQueryInterface(
        _In_ REFIID Interface,
        _COM_Outptr_ PVOID* Object)
    {
        if (IsEqualGUIDAligned(Interface, IID_IUnknown) ||
            IsEqualGUIDAligned(Interface, IID_IMiniport) ||
            IsEqualGUIDAligned(Interface, IID_IMiniportTopology))
        {
            *Object = static_cast<IMiniportTopology*>(this);
            reinterpret_cast<PUNKNOWN>(*Object)->AddRef();
            return STATUS_SUCCESS;
        }

        *Object = nullptr;
        return STATUS_INVALID_PARAMETER;
    }

    NTSTATUS PropertyHandlerVolume(_In_ PPCPROPERTY_REQUEST PropertyRequest)
    {
        auto* miniport = reinterpret_cast<SoundForkTopologyMiniport*>(PropertyRequest->MajorTarget);
        if (PropertyRequest->Verb & KSPROPERTY_TYPE_BASICSUPPORT)
        {
            if (PropertyRequest->ValueSize >= sizeof(KSPROPERTY_DESCRIPTION))
            {
                auto* desc = static_cast<PKSPROPERTY_DESCRIPTION>(PropertyRequest->Value);
                desc->AccessFlags = KSPROPERTY_TYPE_GET | KSPROPERTY_TYPE_SET | KSPROPERTY_TYPE_BASICSUPPORT;
                desc->DescriptionSize = sizeof(KSPROPERTY_DESCRIPTION);
                desc->PropTypeSet.Set = KSPROPTYPESETID_General;
                desc->PropTypeSet.Id = VT_I4;
                desc->PropTypeSet.Flags = 0;
                desc->MembersListCount = 0;
                PropertyRequest->ValueSize = sizeof(KSPROPERTY_DESCRIPTION);
                return STATUS_SUCCESS;
            }
            return STATUS_BUFFER_TOO_SMALL;
        }

        if (PropertyRequest->ValueSize < sizeof(LONG))
        {
            return STATUS_BUFFER_TOO_SMALL;
        }

        ULONG ch = 0;
        if (PropertyRequest->InstanceSize >= sizeof(ULONG))
        {
            ch = *static_cast<PULONG>(PropertyRequest->Instance);
        }
        if (ch >= MaxSpeakerChannels)
        {
            ch = 0;
        }

        auto* level = static_cast<PLONG>(PropertyRequest->Value);
        if (PropertyRequest->Verb & KSPROPERTY_TYPE_GET)
        {
            *level = miniport->Volume[ch];
            PropertyRequest->ValueSize = sizeof(LONG);
            return STATUS_SUCCESS;
        }
        if (PropertyRequest->Verb & KSPROPERTY_TYPE_SET)
        {
            miniport->Volume[ch] = *level;
            return STATUS_SUCCESS;
        }

        return STATUS_INVALID_PARAMETER;
    }

    NTSTATUS PropertyHandlerMute(_In_ PPCPROPERTY_REQUEST PropertyRequest)
    {
        auto* miniport = reinterpret_cast<SoundForkTopologyMiniport*>(PropertyRequest->MajorTarget);
        if (PropertyRequest->ValueSize < sizeof(BOOL))
        {
            return STATUS_BUFFER_TOO_SMALL;
        }

        auto* mute = static_cast<PBOOL>(PropertyRequest->Value);
        if (PropertyRequest->Verb & KSPROPERTY_TYPE_GET)
        {
            *mute = miniport->Mute;
            PropertyRequest->ValueSize = sizeof(BOOL);
            return STATUS_SUCCESS;
        }
        if (PropertyRequest->Verb & KSPROPERTY_TYPE_SET)
        {
            miniport->Mute = *mute;
            return STATUS_SUCCESS;
        }

        return STATUS_INVALID_PARAMETER;
    }
}

NTSTATUS CreateTopologyMiniport(
    _Out_ PUNKNOWN* Unknown,
    _In_ REFCLSID ClassId,
    _In_opt_ PUNKNOWN UnknownOuter,
    _In_ POOL_TYPE PoolType)
{
    UNREFERENCED_PARAMETER(ClassId);
    UNREFERENCED_PARAMETER(PoolType);

    auto* miniport = new (NonPagedPoolNx, SoundForkPoolTag) SoundForkTopologyMiniport(UnknownOuter);
    if (miniport == nullptr)
    {
        return STATUS_INSUFFICIENT_RESOURCES;
    }

    *Unknown = static_cast<IMiniportTopology*>(miniport);
    (*Unknown)->AddRef();
    return STATUS_SUCCESS;
}
