using System.Security.Cryptography;
using System.Text;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    /// <summary>
    /// Adds an AWS Signature Version 4 signature to a request, as Bedrock requires.
    /// </summary>
    /// <param name="req">
    /// The request to sign.
    /// </param>
    /// <param name="uri">
    /// The address the request is sent to.
    /// </param>
    /// <param name="region">
    /// The AWS region.
    /// </param>
    /// <param name="accessKeyId">
    /// AWS access key identifier.
    /// </param>
    /// <param name="secretAccessKey">
    /// AWS secret access key. Treat it as a secret.
    /// </param>
    /// <param name="sessionToken">
    /// AWS session token for temporary credentials, or <c>null</c>.
    /// </param>
    /// <param name="payloadJson">
    /// The request body that will be sent.
    /// </param>
    /// <param name="timestampUtc">
    /// The signing time, or <c>null</c> for now. Used for tests.
    /// </param>
    /// <param name="service">
    /// The AWS service name. Defaults to <c>bedrock</c>.
    /// </param>
    /// <param name="includePayloadHashHeader">
    /// <c>true</c> to add the payload hash header. Defaults to <c>true</c>.
    /// </param>
    internal static void SignBedrockRequestSigV4(
        HttpRequestMessage req,
        Uri uri,
        string region,
        string accessKeyId,
        string secretAccessKey,
        string? sessionToken,
        string payloadJson,
        DateTimeOffset? timestampUtc = null,
        string service = "bedrock",
        bool includePayloadHashHeader = true)
    {
        var now = (timestampUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var amzDate = now.ToString("yyyyMMdd'T'HHmmss'Z'");
        var dateStamp = now.ToString("yyyyMMdd");

        var payloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payloadJson ?? ""))).ToLowerInvariant();
        var hostHeader = uri.IsDefaultPort ? uri.Host : $"{uri.Host}:{uri.Port}";

        req.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
        if (includePayloadHashHeader)
            req.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHash);
        if (!string.IsNullOrWhiteSpace(sessionToken))
            req.Headers.TryAddWithoutValidation("x-amz-security-token", sessionToken);

        var canonicalHeaders = new StringBuilder()
            .Append("host:").Append(hostHeader).Append('\n');
        var signedHeaders = "host";
        if (includePayloadHashHeader)
        {
            canonicalHeaders.Append("x-amz-content-sha256:").Append(payloadHash).Append('\n');
            signedHeaders += ";x-amz-content-sha256";
        }
        canonicalHeaders.Append("x-amz-date:").Append(amzDate).Append('\n');
        signedHeaders += ";x-amz-date";
        if (!string.IsNullOrWhiteSpace(sessionToken))
        {
            canonicalHeaders.Append("x-amz-security-token:").Append(sessionToken).Append('\n');
            signedHeaders += ";x-amz-security-token";
        }

        var canonicalRequest = string.Join(
            '\n',
            req.Method.Method,
            // Non-S3 services sign the path with each segment encoded a second time ("%3A" in a
            // model id becomes "%253A").
            string.Join('/', uri.AbsolutePath.Split('/').Select(segment => Uri.EscapeDataString(segment))),
            uri.Query.TrimStart('?'),
            canonicalHeaders.ToString(),
            signedHeaders,
            payloadHash);

        var credentialScope = $"{dateStamp}/{region}/{service}/aws4_request";
        var stringToSign = string.Join(
            '\n',
            "AWS4-HMAC-SHA256",
            amzDate,
            credentialScope,
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest))).ToLowerInvariant());

        var kDate = HMACSHA256.HashData(Encoding.UTF8.GetBytes($"AWS4{secretAccessKey}"), Encoding.UTF8.GetBytes(dateStamp));
        var kRegion = HMACSHA256.HashData(kDate, Encoding.UTF8.GetBytes(region));
        var kService = HMACSHA256.HashData(kRegion, Encoding.UTF8.GetBytes(service));
        var kSigning = HMACSHA256.HashData(kService, Encoding.UTF8.GetBytes("aws4_request"));
        var signature = Convert.ToHexString(HMACSHA256.HashData(kSigning, Encoding.UTF8.GetBytes(stringToSign))).ToLowerInvariant();

        var authHeader = $"AWS4-HMAC-SHA256 Credential={accessKeyId}/{credentialScope}, SignedHeaders={signedHeaders}, Signature={signature}";
        req.Headers.TryAddWithoutValidation("Authorization", authHeader);
    }
}
