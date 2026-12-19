//
// SoundFork Speaker Virtual Audio Driver (Render-Only)
// Derived from Microsoft SysVAD sample (Ms-PL).
//

#include "WaveRtMiniport.h"

namespace
{
    KSDATARANGE_AUDIO SpeakerPinDataRanges[] =
    {
        {
            {
                sizeof(KSDATARANGE_AUDIO),
                0,
                0,
                0,
                STATICGUIDOF(KSDATAFORMAT_TYPE_AUDIO),
                STATICGUIDOF(KSDATAFORMAT_SUBTYPE_PCM),
                STATICGUIDOF(KSDATAFORMAT_SPECIFIER_WAVEFORMATEX)
            },
            MaxSpeakerChannels,
            16,
            32,
            44100,
            48000
        },
        {
            {
                sizeof(KSDATARANGE_AUDIO),
                0,
                0,
                0,
                STATICGUIDOF(KSDATAFORMAT_TYPE_AUDIO),
                STATICGUIDOF(KSDATAFORMAT_SUBTYPE_IEEE_FLOAT),
                STATICGUIDOF(KSDATAFORMAT_SPECIFIER_WAVEFORMATEX)
            },
            MaxSpeakerChannels,
            32,
            32,
            44100,
            48000
        }
    };

    PKSDATARANGE SpeakerPinDataRangePointers[] =
    {
        &SpeakerPinDataRanges[0].DataRange,
        &SpeakerPinDataRanges[1].DataRange
    };

    KSDATARANGE BridgePinDataRanges[] =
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

    PKSDATARANGE BridgePinDataRangePointers[] =
    {
        &BridgePinDataRanges[0]
    };

    PCPIN_DESCRIPTOR WaveRtPins[] =
    {
        // Pin 0: Host Render Sink
        {
            1, 1, 0,
            nullptr,
            {
                0,
                nullptr,
                0,
                nullptr,
                SIZEOF_ARRAY(SpeakerPinDataRangePointers),
                SpeakerPinDataRangePointers,
                KSPIN_DATAFLOW_IN,
                KSPIN_COMMUNICATION_SINK,
                &KSCATEGORY_AUDIO,
                nullptr,
                0
            }
        },
        // Pin 1: Bridge Output to Topology
        {
            0, 0, 0,
            nullptr,
            {
                0,
                nullptr,
                0,
                nullptr,
                SIZEOF_ARRAY(BridgePinDataRangePointers),
                BridgePinDataRangePointers,
                KSPIN_DATAFLOW_OUT,
                KSPIN_COMMUNICATION_NONE,
                &KSCATEGORY_AUDIO,
                nullptr,
                0
            }
        }
    };

    PCCONNECTION_DESCRIPTOR WaveRtConnections[] =
    {
        { PCFILTER_NODE, 0, PCFILTER_NODE, 1 }
    };

    PCFILTER_DESCRIPTOR WaveRtFilterDescriptor =
    {
        0,
        nullptr,
        sizeof(PCPIN_DESCRIPTOR),
        SIZEOF_ARRAY(WaveRtPins),
        WaveRtPins,
        sizeof(PCNODE_DESCRIPTOR),
        0,
        nullptr,
        SIZEOF_ARRAY(WaveRtConnections),
        WaveRtConnections,
        0,
        nullptr
    };

    class SoundForkWaveRtStream final :
        public IMiniportWaveRTStreamNotification,
        public CUnknown
    {
    public:
        DECLARE_STD_UNKNOWN();
        DEFINE_STD_CONSTRUCTOR(SoundForkWaveRtStream);

        ~SoundForkWaveRtStream()
        {
            KeCancelTimer(&_timer);
            KeFlushQueuedDpcs();
            if (_dmaBuffer != nullptr)
            {
                MmFreePagesFromMdl(_dmaBuffer);
                ExFreePool(_dmaBuffer);
                _dmaBuffer = nullptr;
            }
            if (_notificationEvent != nullptr)
            {
                _notificationEvent = nullptr;
            }
        }

        NTSTATUS Init(
            _In_ PPORTWAVERTSTREAM PortStream,
            _In_ PKSDATAFORMAT Format)
        {
            _portStream = PortStream;
            if (Format->FormatSize >= sizeof(KSDATAFORMAT_WAVEFORMATEX))
            {
                auto* wf = reinterpret_cast<PKSDATAFORMAT_WAVEFORMATEX>(Format);
                _bytesPerSecond = wf->WaveFormatEx.nAvgBytesPerSec;
            }
            if (_bytesPerSecond == 0)
            {
                _bytesPerSecond = 48000 * 2 * 4;
            }

            KeInitializeTimerEx(&_timer, NotificationTimer);
            KeInitializeDpc(&_dpc, OnTimerDpc, this);
            return STATUS_SUCCESS;
        }

        STDMETHODIMP AllocateAudioBuffer(
            _In_ ULONG RequestedSize,
            _Out_ PMDL* AudioBufferMdl,
            _Out_ ULONG* ActualSize,
            _Out_ ULONG* OffsetFromFirstPage,
            _Out_ MEMORY_CACHING_TYPE* CacheType) override
        {
            PHYSICAL_ADDRESS low = { 0 };
            PHYSICAL_ADDRESS high = { static_cast<ULONG>(-1), -1 };
            PHYSICAL_ADDRESS skip = { 0 };

            PMDL mdl = MmAllocatePagesForMdlEx(low, high, skip, RequestedSize, MmCached, MM_ALLOCATE_FULLY_REQUIRED);
            if (mdl == nullptr)
            {
                return STATUS_INSUFFICIENT_RESOURCES;
            }

            _dmaBuffer = mdl;
            _bufferSize = RequestedSize;
            *AudioBufferMdl = mdl;
            *ActualSize = RequestedSize;
            *OffsetFromFirstPage = 0;
            *CacheType = MmCached;
            return STATUS_SUCCESS;
        }

        STDMETHODIMP_(VOID) FreeAudioBuffer(_In_opt_ PMDL AudioBufferMdl, _In_ ULONG BufferSize) override
        {
            UNREFERENCED_PARAMETER(BufferSize);
            if (AudioBufferMdl != nullptr && AudioBufferMdl == _dmaBuffer)
            {
                MmFreePagesFromMdl(_dmaBuffer);
                ExFreePool(_dmaBuffer);
                _dmaBuffer = nullptr;
            }
        }

        STDMETHODIMP_(VOID) GetHWLatency(_Out_ KSRTAUDIO_HWLATENCY* HwLatency) override
        {
            HwLatency->FifoSize = 0;
            HwLatency->ChipsetDelay = 0;
            HwLatency->CodecDelay = 0;
        }

        STDMETHODIMP GetPositionRegister(_Out_ KSRTAUDIO_HWREGISTER* Register) override
        {
            UNREFERENCED_PARAMETER(Register);
            return STATUS_NOT_SUPPORTED;
        }

        STDMETHODIMP GetClockRegister(_Out_ KSRTAUDIO_HWREGISTER* Register) override
        {
            UNREFERENCED_PARAMETER(Register);
            return STATUS_NOT_SUPPORTED;
        }

        STDMETHODIMP GetPosition(_Out_ PKSAUDIO_POSITION Position) override
        {
            if (_state == KSSTATE_RUN && _bufferSize > 0)
            {
                LARGE_INTEGER now = KeQueryPerformanceCounter(nullptr);
                LONGLONG elapsedTicks = now.QuadPart - _startQpc.QuadPart;
                LONGLONG bytes = (elapsedTicks * static_cast<LONGLONG>(_bytesPerSecond)) / _qpcFreq.QuadPart;
                ULONGLONG pos = static_cast<ULONGLONG>(bytes) % _bufferSize;
                Position->PlayOffset = pos;
                Position->WriteOffset = pos;
            }
            else
            {
                Position->PlayOffset = 0;
                Position->WriteOffset = 0;
            }

            return STATUS_SUCCESS;
        }

        STDMETHODIMP SetFormat(_In_ KSDATAFORMAT* DataFormat) override
        {
            UNREFERENCED_PARAMETER(DataFormat);
            return STATUS_SUCCESS;
        }

        STDMETHODIMP SetState(_In_ KSSTATE State) override
        {
            _state = State;
            if (State == KSSTATE_RUN)
            {
                _startQpc = KeQueryPerformanceCounter(&_qpcFreq);
                LARGE_INTEGER dueTime;
                dueTime.QuadPart = -100000LL; // 10 ms
                KeSetTimerEx(&_timer, dueTime, 10, &_dpc);
            }
            else
            {
                KeCancelTimer(&_timer);
            }

            return STATUS_SUCCESS;
        }

        STDMETHODIMP AllocateBufferWithNotification(
            _In_ ULONG NotificationCount,
            _In_ ULONG RequestedSize,
            _Out_ PMDL* AudioBufferMdl,
            _Out_ ULONG* ActualSize,
            _Out_ ULONG* OffsetFromFirstPage,
            _Out_ MEMORY_CACHING_TYPE* CacheType) override
        {
            UNREFERENCED_PARAMETER(NotificationCount);
            return AllocateAudioBuffer(RequestedSize, AudioBufferMdl, ActualSize, OffsetFromFirstPage, CacheType);
        }

        STDMETHODIMP_(VOID) FreeBufferWithNotification(_In_ PMDL AudioBufferMdl, _In_ ULONG BufferSize) override
        {
            FreeAudioBuffer(AudioBufferMdl, BufferSize);
        }

        STDMETHODIMP RegisterNotificationEvent(_In_ PKEVENT NotificationEvent) override
        {
            _notificationEvent = NotificationEvent;
            return STATUS_SUCCESS;
        }

        STDMETHODIMP UnregisterNotificationEvent(_In_ PKEVENT NotificationEvent) override
        {
            if (_notificationEvent == NotificationEvent)
            {
                _notificationEvent = nullptr;
            }
            return STATUS_SUCCESS;
        }

    private:
        static void OnTimerDpc(
            _In_ PKDPC Dpc,
            _In_opt_ PVOID DeferredContext,
            _In_opt_ PVOID SystemArgument1,
            _In_opt_ PVOID SystemArgument2)
        {
            UNREFERENCED_PARAMETER(Dpc);
            UNREFERENCED_PARAMETER(SystemArgument1);
            UNREFERENCED_PARAMETER(SystemArgument2);

            auto* self = static_cast<SoundForkWaveRtStream*>(DeferredContext);
            if (self != nullptr && self->_notificationEvent != nullptr)
            {
                KeSetEvent(self->_notificationEvent, 0, FALSE);
            }
        }

        PPORTWAVERTSTREAM _portStream = nullptr;
        PMDL _dmaBuffer = nullptr;
        ULONG _bufferSize = 0;
        ULONG _bytesPerSecond = 0;
        KSSTATE _state = KSSTATE_STOP;
        LARGE_INTEGER _startQpc = {};
        LARGE_INTEGER _qpcFreq = {};
        KTIMER _timer = {};
        KDPC _dpc = {};
        PKEVENT _notificationEvent = nullptr;
    };

    STDMETHODIMP SoundForkWaveRtStream::NonDelegatingQueryInterface(
        _In_ REFIID Interface,
        _COM_Outptr_ PVOID* Object)
    {
        if (IsEqualGUIDAligned(Interface, IID_IUnknown) ||
            IsEqualGUIDAligned(Interface, IID_IMiniportWaveRTStream) ||
            IsEqualGUIDAligned(Interface, IID_IMiniportWaveRTStreamNotification))
        {
            *Object = static_cast<IMiniportWaveRTStreamNotification*>(this);
            reinterpret_cast<PUNKNOWN>(*Object)->AddRef();
            return STATUS_SUCCESS;
        }

        *Object = nullptr;
        return STATUS_INVALID_PARAMETER;
    }

    class SoundForkWaveRtMiniport final :
        public IMiniportWaveRT,
        public CUnknown
    {
    public:
        DECLARE_STD_UNKNOWN();
        DEFINE_STD_CONSTRUCTOR(SoundForkWaveRtMiniport);

        ~SoundForkWaveRtMiniport()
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
            _In_ PPORTWAVERT Port) override
        {
            UNREFERENCED_PARAMETER(UnknownAdapter);
            UNREFERENCED_PARAMETER(ResourceList);
            _port = Port;
            _port->AddRef();
            return STATUS_SUCCESS;
        }

        STDMETHODIMP GetDescription(_Out_ PPCFILTER_DESCRIPTOR* Description) override
        {
            *Description = &WaveRtFilterDescriptor;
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

        STDMETHODIMP GetDeviceDescription(_Out_ PDEVICE_DESCRIPTION DeviceDescription) override
        {
            RtlZeroMemory(DeviceDescription, sizeof(DEVICE_DESCRIPTION));
            DeviceDescription->Version = DEVICE_DESCRIPTION_VERSION;
            DeviceDescription->Master = TRUE;
            DeviceDescription->ScatterGather = TRUE;
            DeviceDescription->Dma32BitAddresses = TRUE;
            DeviceDescription->Dma64BitAddresses = TRUE;
            DeviceDescription->MaximumLength = 0x100000;
            return STATUS_SUCCESS;
        }

        STDMETHODIMP NewStream(
            _Out_ PMINIPORTWAVERTSTREAM* Stream,
            _In_ PPORTWAVERTSTREAM PortStream,
            _In_ ULONG Pin,
            _In_ BOOLEAN Capture,
            _In_ PKSDATAFORMAT DataFormat) override
        {
            UNREFERENCED_PARAMETER(Pin);
            if (Capture)
            {
                return STATUS_NOT_SUPPORTED;
            }

            auto* stream = new (NonPagedPoolNx, SoundForkPoolTag) SoundForkWaveRtStream(nullptr);
            if (stream == nullptr)
            {
                return STATUS_INSUFFICIENT_RESOURCES;
            }

            stream->AddRef();
            NTSTATUS status = stream->Init(PortStream, DataFormat);
            if (NT_SUCCESS(status))
            {
                *Stream = stream;
            }
            else
            {
                stream->Release();
                *Stream = nullptr;
            }

            return status;
        }

    private:
        PPORTWAVERT _port = nullptr;
    };

    STDMETHODIMP SoundForkWaveRtMiniport::NonDelegatingQueryInterface(
        _In_ REFIID Interface,
        _COM_Outptr_ PVOID* Object)
    {
        if (IsEqualGUIDAligned(Interface, IID_IUnknown) ||
            IsEqualGUIDAligned(Interface, IID_IMiniport) ||
            IsEqualGUIDAligned(Interface, IID_IMiniportWaveRT))
        {
            *Object = static_cast<IMiniportWaveRT*>(this);
            reinterpret_cast<PUNKNOWN>(*Object)->AddRef();
            return STATUS_SUCCESS;
        }

        *Object = nullptr;
        return STATUS_INVALID_PARAMETER;
    }
}

NTSTATUS CreateWaveRtMiniport(
    _Out_ PUNKNOWN* Unknown,
    _In_ REFCLSID ClassId,
    _In_opt_ PUNKNOWN UnknownOuter,
    _In_ POOL_TYPE PoolType)
{
    UNREFERENCED_PARAMETER(ClassId);
    UNREFERENCED_PARAMETER(PoolType);

    auto* miniport = new (NonPagedPoolNx, SoundForkPoolTag) SoundForkWaveRtMiniport(UnknownOuter);
    if (miniport == nullptr)
    {
        return STATUS_INSUFFICIENT_RESOURCES;
    }

    *Unknown = static_cast<IMiniportWaveRT*>(miniport);
    (*Unknown)->AddRef();
    return STATUS_SUCCESS;
}
