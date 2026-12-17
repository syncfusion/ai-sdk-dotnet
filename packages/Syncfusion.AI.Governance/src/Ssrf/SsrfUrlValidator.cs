using System.Net;
using System.Net.Sockets;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Stops requests to internal addresses, such as <c>localhost</c> or private networks, that an
/// agent could be tricked into making.
/// </summary>
/// <remarks>
/// A check alone is not enough, because a name can resolve to a different address later. Use
/// <see cref="SendPinnedAsync"/>, which connects only to the address that was checked.
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// // A stand-in for DNS, so the example needs no network.
/// Task&lt;IReadOnlyList&lt;string&gt;&gt; Resolve(string host, CancellationToken ct) =&gt;
///     Task.FromResult&lt;IReadOnlyList&lt;string&gt;&gt;(
///         host == "internal.test" ? ["10.0.0.5"] : ["93.184.216.34"]);
///
/// var okUrl = new UriBuilder("https", "example.test", 443, "/data").Uri.ToString();
/// var allowed = await SsrfUrlValidator.ValidateAsync(okUrl, Resolve);
/// Console.WriteLine($"{allowed.IsAllowed} {allowed.PinnedAddress}"); // True 93.184.216.34
///
/// var badUrl = new UriBuilder("https", "internal.test", 443, "/admin").Uri.ToString();
/// var blocked = await SsrfUrlValidator.ValidateAsync(badUrl, Resolve);
/// Console.WriteLine($"{blocked.IsAllowed} {blocked.ErrorCode}"); // False DNS_REBINDING_BLOCKED
/// </code>
/// </example>
/// <seealso cref="ApprovalDecisionStatus"/>
public static class SsrfUrlValidator
{
    /// <summary>
    /// The request option that carries the checked IP address.
    /// </summary>
    /// <seealso cref="SsrfUrlValidator"/>
    public static readonly System.Net.Http.HttpRequestOptionsKey<string> PinnedAddressOptionKey = new("Syncfusion.AI.Governance.SsrfPinnedAddress");
    /// <summary>
    /// The request option that carries the original host name.
    /// </summary>
    /// <seealso cref="SsrfUrlValidator"/>
    public static readonly System.Net.Http.HttpRequestOptionsKey<string> OriginalHostOptionKey = new("Syncfusion.AI.Governance.SsrfOriginalHost");

    private static readonly HashSet<string> BlockedHostnames = new(StringComparer.OrdinalIgnoreCase)
    {
        "localhost",
        "metadata.google.internal",
        "169.254.169.254",
        "fd00:ec2::254",
    };

    private static readonly (uint Network, uint Mask)[] BlockedIpv4Cidrs =
    [
        ParseIpv4Cidr("0.0.0.0", 8),
        ParseIpv4Cidr("10.0.0.0", 8),
        ParseIpv4Cidr("100.64.0.0", 10),
        ParseIpv4Cidr("127.0.0.0", 8),
        ParseIpv4Cidr("169.254.0.0", 16),
        ParseIpv4Cidr("172.16.0.0", 12),
        ParseIpv4Cidr("192.0.0.0", 24),
        ParseIpv4Cidr("192.0.2.0", 24),
        ParseIpv4Cidr("192.168.0.0", 16),
        ParseIpv4Cidr("198.18.0.0", 15),
        ParseIpv4Cidr("198.51.100.0", 24),
        ParseIpv4Cidr("203.0.113.0", 24),
        ParseIpv4Cidr("224.0.0.0", 4),
        ParseIpv4Cidr("240.0.0.0", 4),
    ];

    /// <summary>
    /// Checks whether an IP address is private, loopback, link-local or otherwise internal.
    /// </summary>
    /// <param name="ipString">
    /// The address as text, or <c>null</c>.
    /// </param>
    /// <returns>
    /// <c>true</c> if the address must not be called.
    /// </returns>
    /// <seealso cref="SsrfUrlValidator"/>
    public static bool IsBlockedIPAddress(string? ipString)
    {
        if (string.IsNullOrWhiteSpace(ipString)) return true;
        var clean = ipString.Trim().Trim('[', ']');
        if (!IPAddress.TryParse(clean, out var ip))
            return true;

        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = ip.GetAddressBytes();
            var val = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
            return IsBlockedIpv4Uint(val);
        }

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            return IsBlockedIpv6(ip);

        return true;
    }

    private static bool IsBlockedIpv6(IPAddress ip)
    {
        var bytes = ip.GetAddressBytes();
        if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || IPAddress.IsLoopback(ip))
            return true;

        // Unspecified ::/128
        if (bytes.All(b => b == 0))
            return true;

        if (IsBlockedIpv6LocalPrefix(bytes) || IsBlockedIpv6ReservedPrefix(bytes))
            return true;

        return IsBlockedIpv6EmbeddedIpv4(bytes);
    }

    private static bool IsBlockedIpv6LocalPrefix(byte[] bytes)
    {
        // fd00:ec2::254 or Unique Local fc00::/7
        if ((bytes[0] & 0xFE) == 0xFC)
            return true;

        // fe80::/10 link-local
        if (bytes[0] == 0xFE && (bytes[1] & 0xC0) == 0x80)
            return true;

        // ff00::/8 multicast
        if (bytes[0] == 0xFF)
            return true;

        return false;
    }

    private static bool IsBlockedIpv6DiscardPrefix(byte[] bytes)
    {
        // 100::/64 discard prefix (RFC 6666)
        if (bytes[0] == 0x01 && bytes[1] == 0x00 && bytes[2] == 0 && bytes[3] == 0 && bytes[4] == 0 && bytes[5] == 0 && bytes[6] == 0 && bytes[7] == 0)
            return true;

        return false;
    }

    private static bool IsBlockedIpv6ReservedPrefix(byte[] bytes)
    {
        if (IsBlockedIpv6DiscardPrefix(bytes))
            return true;

        // 2001:db8::/32 documentation prefix (RFC 3849)
        if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0D && bytes[3] == 0xB8)
            return true;

        // 64:ff9b::/32 NAT64 prefix space (covering RFC 6052 well-known 64:ff9b::/96, RFC 8215
        // local-use 64:ff9b:1::/48, and organizational NAT64 subnets)
        if (bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xFF && bytes[3] == 0x9B)
        {
            return true;
        }

        return false;
    }

    private static bool IsBlockedIpv6EmbeddedIpv4(byte[] bytes)
    {
        // 2002::/16 6to4 prefix wrapping blocked IPv4
        if (bytes[0] == 0x20 && bytes[1] == 0x02)
        {
            var v4Val = ((uint)bytes[2] << 24) | ((uint)bytes[3] << 16) | ((uint)bytes[4] << 8) | bytes[5];
            if (IsBlockedIpv4Uint(v4Val))
                return true;
        }

        // ::ffff:0:0/96 IPv4-mapped IPv6
        var isV4Mapped = true;
        for (var i = 0; i < 10; i++)
        {
            if (bytes[i] != 0) { isV4Mapped = false; break; }
        }
        if (isV4Mapped && bytes[10] == 0xFF && bytes[11] == 0xFF)
        {
            var v4Val = ((uint)bytes[12] << 24) | ((uint)bytes[13] << 16) | ((uint)bytes[14] << 8) | bytes[15];
            return IsBlockedIpv4Uint(v4Val);
        }

        return false;
    }

    /// <summary>
    /// Checks a web address and resolves its name.
    /// </summary>
    /// <param name="url">
    /// The address, or <c>null</c>.
    /// </param>
    /// <param name="dnsResolver">
    /// Resolves a name to addresses, or <c>null</c> for the system resolver.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The result. The address is refused if it is not valid or any resolved address is internal.
    /// </returns>
    /// <seealso cref="SsrfUrlValidator"/>
    /// <seealso cref="SsrfValidationResult"/>
    public static async Task<SsrfValidationResult> ValidateAsync(
        string? url,
        Func<string, CancellationToken, Task<IReadOnlyList<string>>>? dnsResolver = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return new SsrfValidationResult(false, "INVALID_URL", "URL must be a valid absolute URI.");

        if (!string.Equals(uri.Scheme, "http", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
        {
            return new SsrfValidationResult(false, "UNSUPPORTED_PROTOCOL", $"Protocol '{uri.Scheme}:' is not allowed; only http and https are permitted.");
        }

        var host = uri.DnsSafeHost.Trim().TrimEnd('.').ToLowerInvariant();
        if (string.IsNullOrEmpty(host))
            return new SsrfValidationResult(false, "INVALID_HOST", "URL hostname is empty.");

        if (IsBlockedHostname(host))
        {
            return new SsrfValidationResult(false, "BLOCKED_HOSTNAME", $"Hostname '{host}' is blocked by SSRF policy.");
        }

        if (IPAddress.TryParse(host, out var literalIp))
        {
            if (IsBlockedIPAddress(host))
                return new SsrfValidationResult(false, "BLOCKED_IP_CIDR", $"IP address '{host}' is in a private or reserved CIDR range.");
            var canonicalIp = literalIp.ToString();
            return new SsrfValidationResult(true, PinnedAddress: canonicalIp, ResolvedAddresses: [canonicalIp]);
        }

        var (resolvedIps, lookupFailure) = await ResolveHostAsync(host, dnsResolver, ct).ConfigureAwait(false);
        if (lookupFailure is not null)
            return lookupFailure;

        if (resolvedIps is null || resolvedIps.Count == 0)
            return new SsrfValidationResult(false, "DNS_NO_RECORDS", $"DNS resolution returned no A/AAAA records for '{host}'.");

        foreach (var ip in resolvedIps)
        {
            if (IsBlockedIPAddress(ip))
                return new SsrfValidationResult(false, "DNS_REBINDING_BLOCKED", $"DNS record '{ip}' for host '{host}' resolves to a private or reserved CIDR range.");
        }

        return new SsrfValidationResult(true, PinnedAddress: resolvedIps[0], ResolvedAddresses: resolvedIps.ToList());
    }

    private static bool IsBlockedHostname(string host) =>
        BlockedHostnames.Contains(host)
        || host.EndsWith(".localhost", StringComparison.Ordinal)
        || host.EndsWith(".local", StringComparison.Ordinal)
        || host.EndsWith(".internal", StringComparison.Ordinal);

    private static async Task<(IReadOnlyList<string>? ResolvedIps, SsrfValidationResult? Failure)> ResolveHostAsync(
        string host,
        Func<string, CancellationToken, Task<IReadOnlyList<string>>>? dnsResolver,
        CancellationToken ct)
    {
        IReadOnlyList<string> resolvedIps;
        if (dnsResolver is not null)
        {
            resolvedIps = await dnsResolver(host, ct).ConfigureAwait(false);
        }
        else
        {
            try
            {
                var addrs = await Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(false);
                resolvedIps = addrs.Select(a => a.ToString()).ToList();
            }
            catch (Exception ex)
            {
                return (null, new SsrfValidationResult(false, "DNS_LOOKUP_FAILED", $"DNS resolution failed for '{host}': {ex.Message}"));
            }
        }
        return (resolvedIps, null);
    }

    /// <summary>
    /// Creates a handler that connects only to the checked address and does not follow redirects.
    /// </summary>
    /// <param name="dnsResolver">
    /// Resolves a name to addresses, or <c>null</c> for the system resolver.
    /// </param>
    /// <returns>
    /// The handler.
    /// </returns>
    /// <seealso cref="SsrfUrlValidator"/>
    public static System.Net.Http.SocketsHttpHandler CreatePinnedHttpHandler(
        Func<string, CancellationToken, Task<IReadOnlyList<string>>>? dnsResolver = null) =>
        new()
        {
            AllowAutoRedirect = false,
            ConnectCallback = async (context, cancellationToken) =>
            {
                var reqUri = context.InitialRequestMessage?.RequestUri;
                var urlToValidate = reqUri?.ToString()
                    ?? new UriBuilder(Uri.UriSchemeHttp, context.DnsEndPoint.Host, context.DnsEndPoint.Port).Uri.ToString();
                var validation = await ValidateAsync(urlToValidate, dnsResolver, cancellationToken).ConfigureAwait(false);
                if (!validation.IsAllowed || string.IsNullOrWhiteSpace(validation.PinnedAddress))
                {
                    throw new InvalidOperationException(
                        $"SSRF policy blocked connection to '{urlToValidate}' ({validation.ErrorCode}): {validation.ErrorMessage}");
                }

                var pinnedIp = IPAddress.Parse(validation.PinnedAddress);
                if (context.InitialRequestMessage is not null)
                {
                    context.InitialRequestMessage.Options.Set(PinnedAddressOptionKey, pinnedIp.ToString());
                    context.InitialRequestMessage.Options.Set(OriginalHostOptionKey, context.DnsEndPoint.Host);
                }

                var socket = new Socket(pinnedIp.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
                {
                    NoDelay = true,
                };
                try
                {
                    await socket.ConnectAsync(new IPEndPoint(pinnedIp, context.DnsEndPoint.Port), cancellationToken).ConfigureAwait(false);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            },
        };

    /// <summary>
    /// Checks the address of a request and sends it, connecting only to the checked address.
    /// </summary>
    /// <param name="request">
    /// The request.
    /// </param>
    /// <param name="dnsResolver">
    /// Resolves a name to addresses, or <c>null</c> for the system resolver.
    /// </param>
    /// <param name="innerHandler">
    /// The handler that sends the request, or <c>null</c> for a pinned handler.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The response.
    /// </returns>
    /// <seealso cref="SsrfUrlValidator"/>
    public static async Task<System.Net.Http.HttpResponseMessage> SendPinnedAsync(
        System.Net.Http.HttpRequestMessage request,
        Func<string, CancellationToken, Task<IReadOnlyList<string>>>? dnsResolver = null,
        System.Net.Http.HttpMessageHandler? innerHandler = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var url = request.RequestUri?.ToString();
        var validation = await ValidateAsync(url, dnsResolver, ct).ConfigureAwait(false);
        if (!validation.IsAllowed || string.IsNullOrWhiteSpace(validation.PinnedAddress))
        {
            throw new InvalidOperationException(
                $"SSRF policy blocked request to '{url}' ({validation.ErrorCode}): {validation.ErrorMessage}");
        }

        var originalUri = request.RequestUri!;
        var pinnedIp = IPAddress.Parse(validation.PinnedAddress);
        request.Options.Set(PinnedAddressOptionKey, pinnedIp.ToString());
        request.Options.Set(OriginalHostOptionKey, originalUri.DnsSafeHost);
        request.Headers.Host ??= originalUri.IsDefaultPort ? originalUri.Host : $"{originalUri.Host}:{originalUri.Port}";

        if (innerHandler is not null)
        {
            var hostSegment = pinnedIp.AddressFamily == AddressFamily.InterNetworkV6 ? $"[{pinnedIp}]" : pinnedIp.ToString();
            var builder = new UriBuilder(originalUri) { Host = hostSegment };
            request.RequestUri = builder.Uri;
            using var client = new System.Net.Http.HttpClient(innerHandler, disposeHandler: false);
            return await client.SendAsync(request, ct).ConfigureAwait(false);
        }

        using var handler = CreatePinnedHttpHandler((_, _) => Task.FromResult<IReadOnlyList<string>>([validation.PinnedAddress]));
        using var pinnedClient = new System.Net.Http.HttpClient(handler, disposeHandler: true);
        return await pinnedClient.SendAsync(request, ct).ConfigureAwait(false);
    }

    private static bool IsBlockedIpv4Uint(uint val)
    {
        foreach (var (network, mask) in BlockedIpv4Cidrs)
        {
            if ((val & mask) == network)
                return true;
        }
        return false;
    }

    private static (uint Network, uint Mask) ParseIpv4Cidr(string ip, int prefixLength)
    {
        var bytes = IPAddress.Parse(ip).GetAddressBytes();
        var val = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
        var mask = prefixLength == 0 ? 0u : uint.MaxValue << (32 - prefixLength);
        return (val & mask, mask);
    }
}
