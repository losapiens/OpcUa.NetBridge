using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Opc.Ua;

namespace OpcUa.NetBridge.Internal;

internal sealed class SilentTelemetry(ILoggerFactory? loggerFactory = null)
    : TelemetryContextBase(loggerFactory ?? NullLoggerFactory.Instance);