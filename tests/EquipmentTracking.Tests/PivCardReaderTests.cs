using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;
using EquipmentTracking.App.ViewModels;

namespace EquipmentTracking.Tests;

public sealed class PivCardReaderTests
{
    [Fact]
    public void ReadsBothCertificatesFromTheCardFollowingResponseChaining()
    {
        var authentication = CreateCertificate("CN=SYNTHETIC.ALPHA.A.1000000001");
        var signature = CreateCertificate("CN=SYNTHETIC.ALPHA.A.1000000001");
        var card = new FakePivCard(
            authentication: Container(authentication, compressed: false),
            signature: Container(signature, compressed: true),
            chunkSize: 200);

        var certificates = PivCardReader.ReadCertificates(card.Transmit, out var failure);

        Assert.Equal(string.Empty, failure);
        Assert.Equal(2, certificates.Count);
        Assert.Equal(authentication, certificates[0]);
        Assert.Equal(signature, certificates[1]);
        Assert.True(card.GetResponseCount > 2, "The fake card should have chained responses.");
    }

    [Fact]
    public void DifferentCardsInTheSameReaderReturnTheirOwnCertificates()
    {
        // Regression for the field report: every customer showed up as the same person.
        // A direct read has no cache, so each card yields its own certificate.
        var first = CreateCertificate("CN=SYNTHETIC.FIRST.A.1000000001");
        var second = CreateCertificate("CN=SYNTHETIC.SECOND.B.1000000002");

        var firstRead = PivCardReader.ReadCertificates(
            new FakePivCard(Container(first, false), null, 250).Transmit,
            out _);
        var secondRead = PivCardReader.ReadCertificates(
            new FakePivCard(Container(second, false), null, 250).Transmit,
            out _);

        Assert.Equal(first, Assert.Single(firstRead));
        Assert.Equal(second, Assert.Single(secondRead));
        Assert.NotEqual(
            X509CertificateLoader.LoadCertificate(firstRead[0]).Thumbprint,
            X509CertificateLoader.LoadCertificate(secondRead[0]).Thumbprint);
    }

    [Fact]
    public void ReportsFailureWhenTheCardHasNoPivApplication()
    {
        var certificates = PivCardReader.ReadCertificates(
            _ => [0x6A, 0x82],
            out var failure);

        Assert.Empty(certificates);
        Assert.Contains("6A82", failure);
    }

    [Fact]
    public void WrongLengthResponseIsRetriedWithTheCardsLength()
    {
        var sent = new List<byte[]>();
        var (data, status) = PivCardReader.Exchange(
            apdu =>
            {
                sent.Add(apdu);
                return sent.Count == 1 ? [0x6C, 0x03] : [0x01, 0x02, 0x03, 0x90, 0x00];
            },
            [0x00, 0xCB, 0x3F, 0xFF, 0x00]);

        Assert.Equal(0x9000, status);
        Assert.Equal(new byte[] { 1, 2, 3 }, data);
        Assert.Equal(0x03, sent[1][^1]);
    }

    [Fact]
    public void MalformedContainersAreRejected()
    {
        Assert.Null(PivCardReader.ExtractCertificate([]));
        Assert.Null(PivCardReader.ExtractCertificate([0x53, 0x05, 0x70]));
        Assert.Null(PivCardReader.ExtractCertificate([0x53, 0x03, 0x71, 0x01, 0x00]));
        Assert.Null(PivCardReader.ExtractCertificate([0x53, 0x06, 0x70, 0x01, 0xAA, 0x71, 0x01, 0x01]));
    }

    [Fact]
    public void RefreshStatusWarnsWhenTheCardMatchesThePreviousIntake()
    {
        var candidate = new CacCertificateCandidate
        {
            ReaderName = "Synthetic Reader 0",
            Subject = "CN=SYNTHETIC.ALPHA.A.1000000001, OU=USAF, O=U.S. Government, C=US"
        };

        var repeated = IntakeViewModel.DescribeCacRefresh(
            1,
            candidate,
            " cn=synthetic.alpha.a.1000000001, ou=usaf, o=u.s. government, c=us ");
        var fresh = IntakeViewModel.DescribeCacRefresh(
            1,
            candidate,
            "CN=SYNTHETIC.OTHER.B.1000000002, OU=USAF, O=U.S. Government, C=US");
        var none = IntakeViewModel.DescribeCacRefresh(0, null, string.Empty);
        var several = IntakeViewModel.DescribeCacRefresh(2, candidate, string.Empty);

        Assert.StartsWith("Check the card", repeated);
        Assert.Contains("Synthetic Reader 0", repeated);
        Assert.StartsWith("Read 1 CAC in Synthetic Reader 0", fresh);
        Assert.StartsWith("No usable smart-card certificate", none);
        Assert.StartsWith("Found 2 CACs", several);
    }

    private static byte[] CreateCertificate(string subject)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(
            subject,
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.Now.AddDays(-1),
            DateTimeOffset.Now.AddYears(1));
        return certificate.RawData;
    }

    private static byte[] Container(byte[] certificate, bool compressed)
    {
        var payload = certificate;
        if (compressed)
        {
            using var output = new MemoryStream();
            using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
            {
                gzip.Write(certificate);
            }
            payload = output.ToArray();
        }

        var inner = new List<byte>();
        inner.AddRange(Tlv(0x70, payload));
        inner.AddRange(Tlv(0x71, [compressed ? (byte)0x01 : (byte)0x00]));
        inner.AddRange(Tlv(0xFE, []));
        return Tlv(0x53, inner.ToArray());
    }

    private static byte[] Tlv(byte tag, byte[] value)
    {
        var result = new List<byte> { tag };
        if (value.Length < 0x80)
        {
            result.Add((byte)value.Length);
        }
        else if (value.Length <= 0xFF)
        {
            result.Add(0x81);
            result.Add((byte)value.Length);
        }
        else
        {
            result.Add(0x82);
            result.Add((byte)(value.Length >> 8));
            result.Add((byte)value.Length);
        }

        result.AddRange(value);
        return result.ToArray();
    }

    private sealed class FakePivCard(byte[]? authentication, byte[]? signature, int chunkSize)
    {
        private byte[] _pending = [];

        public int GetResponseCount { get; private set; }

        public byte[] Transmit(byte[] apdu)
        {
            if (apdu[1] == 0xA4)
            {
                return [0x90, 0x00];
            }

            if (apdu[1] == 0xC0)
            {
                GetResponseCount++;
                return NextChunk();
            }

            if (apdu[1] == 0xCB)
            {
                var objectId = apdu[9];
                var data = objectId switch
                {
                    0x05 => authentication,
                    0x0A => signature,
                    _ => null
                };
                if (data is null)
                {
                    return [0x6A, 0x82];
                }

                _pending = data;
                return NextChunk();
            }

            return [0x6D, 0x00];
        }

        private byte[] NextChunk()
        {
            var take = Math.Min(chunkSize, _pending.Length);
            var chunk = _pending[..take];
            _pending = _pending[take..];
            var status = _pending.Length == 0
                ? new byte[] { 0x90, 0x00 }
                : [0x61, (byte)Math.Min(_pending.Length, 0xFF)];
            return [.. chunk, .. status];
        }
    }
}
