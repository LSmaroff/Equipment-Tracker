using System.IO;
using System.IO.Compression;

namespace EquipmentTracking.App.Services;

/// <summary>
/// Reads certificates straight from a PIV-compatible card (including DoD CACs) with
/// standard SP 800-73 commands. Certificates are public, so no PIN is needed. Reading
/// the card directly avoids the Windows smart-card provider's certificate cache, which
/// can return a previously read card's certificates for a newly inserted card.
/// </summary>
public static class PivCardReader
{
    private static readonly byte[] SelectPivFull =
        [0x00, 0xA4, 0x04, 0x00, 0x09, 0xA0, 0x00, 0x00, 0x03, 0x08, 0x00, 0x00, 0x10, 0x00, 0x00];

    private static readonly byte[] SelectPivShort =
        [0x00, 0xA4, 0x04, 0x00, 0x05, 0xA0, 0x00, 0x00, 0x03, 0x08, 0x00];

    // PIV Authentication (9A) and Digital Signature (9C) certificate data objects.
    private static readonly byte[][] CertificateObjectTags =
    [
        [0x5F, 0xC1, 0x05],
        [0x5F, 0xC1, 0x0A]
    ];

    public static IReadOnlyList<byte[]> ReadCertificates(
        Func<byte[], byte[]> transmit,
        out string failure)
    {
        ArgumentNullException.ThrowIfNull(transmit);
        failure = string.Empty;

        var (_, selectStatus) = Exchange(transmit, SelectPivFull);
        if (selectStatus != 0x9000)
        {
            (_, selectStatus) = Exchange(transmit, SelectPivShort);
        }

        if (selectStatus != 0x9000)
        {
            failure = $"PIV application not available (status {selectStatus:X4}).";
            return [];
        }

        var certificates = new List<byte[]>();
        var statuses = new List<string>();
        foreach (var tag in CertificateObjectTags)
        {
            byte[] apdu =
            [
                0x00, 0xCB, 0x3F, 0xFF, 0x05, 0x5C, 0x03, tag[0], tag[1], tag[2], 0x00
            ];
            var (data, status) = Exchange(transmit, apdu);
            if (status != 0x9000)
            {
                statuses.Add($"{tag[2]:X2}:{status:X4}");
                continue;
            }

            var certificate = ExtractCertificate(data);
            if (certificate is not null)
            {
                certificates.Add(certificate);
            }
            else
            {
                statuses.Add($"{tag[2]:X2}:unreadable");
            }
        }

        if (certificates.Count == 0)
        {
            failure = "No certificate objects could be read (" + string.Join(", ", statuses) + ").";
        }

        return certificates;
    }

    /// <summary>
    /// Sends one command and follows the ISO 7816 61xx (more data) and 6Cxx (wrong length)
    /// responses. Returns the collected data and the final status word.
    /// </summary>
    public static (byte[] Data, int Status) Exchange(Func<byte[], byte[]> transmit, byte[] apdu)
    {
        var response = transmit(apdu);
        if (response.Length < 2)
        {
            return ([], 0);
        }

        if (response[^2] == 0x6C)
        {
            var retry = (byte[])apdu.Clone();
            retry[^1] = response[^1];
            response = transmit(retry);
            if (response.Length < 2)
            {
                return ([], 0);
            }
        }

        using var data = new MemoryStream();
        var guard = 0;
        while (response.Length >= 2 && response[^2] == 0x61 && guard++ < 512)
        {
            data.Write(response, 0, response.Length - 2);
            response = transmit([0x00, 0xC0, 0x00, 0x00, response[^1]]);
        }

        if (response.Length < 2)
        {
            return ([], 0);
        }

        data.Write(response, 0, response.Length - 2);
        return (data.ToArray(), (response[^2] << 8) | response[^1]);
    }

    /// <summary>
    /// Extracts the DER certificate from a PIV certificate container:
    /// 53 { 70 certificate, 71 CertInfo, FE error-detection }. CertInfo bit 0 means gzip.
    /// </summary>
    public static byte[]? ExtractCertificate(byte[] dataObject)
    {
        if (!TryReadTlv(dataObject, 0, out var outerTag, out var outerStart, out var outerLength) ||
            outerTag != 0x53)
        {
            return null;
        }

        byte[]? certificate = null;
        byte certInfo = 0;
        var offset = outerStart;
        var end = outerStart + outerLength;
        while (offset < end &&
               TryReadTlv(dataObject, offset, out var tag, out var valueStart, out var valueLength) &&
               valueStart + valueLength <= end)
        {
            if (tag == 0x70)
            {
                certificate = dataObject.AsSpan(valueStart, valueLength).ToArray();
            }
            else if (tag == 0x71 && valueLength > 0)
            {
                certInfo = dataObject[valueStart];
            }

            offset = valueStart + valueLength;
        }

        if (certificate is null || certificate.Length == 0)
        {
            return null;
        }

        if ((certInfo & 0x01) == 0)
        {
            return certificate;
        }

        try
        {
            using var input = new GZipStream(new MemoryStream(certificate), CompressionMode.Decompress);
            using var output = new MemoryStream();
            input.CopyTo(output);
            return output.Length > 0 ? output.ToArray() : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private static bool TryReadTlv(
        byte[] buffer,
        int offset,
        out int tag,
        out int valueStart,
        out int valueLength)
    {
        tag = 0;
        valueStart = 0;
        valueLength = 0;
        if (offset + 2 > buffer.Length)
        {
            return false;
        }

        tag = buffer[offset];
        var lengthByte = buffer[offset + 1];
        var position = offset + 2;
        if (lengthByte < 0x80)
        {
            valueLength = lengthByte;
        }
        else if (lengthByte == 0x81 && position + 1 <= buffer.Length)
        {
            valueLength = buffer[position];
            position += 1;
        }
        else if (lengthByte == 0x82 && position + 2 <= buffer.Length)
        {
            valueLength = (buffer[position] << 8) | buffer[position + 1];
            position += 2;
        }
        else if (lengthByte == 0x83 && position + 3 <= buffer.Length)
        {
            valueLength = (buffer[position] << 16) | (buffer[position + 1] << 8) | buffer[position + 2];
            position += 3;
        }
        else
        {
            return false;
        }

        valueStart = position;
        return valueStart + valueLength <= buffer.Length;
    }
}
