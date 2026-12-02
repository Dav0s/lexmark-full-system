using System.Net.Sockets;

namespace LexmarkMonitor.Services;

/// <summary>
/// Lee prtMarkerLifeCount (Printer-MIB, 1.3.6.1.2.1.43.10.2.1.4.1.1) con un GET SNMP v1,
/// comunidad "public". Solo lectura.
/// </summary>
public static class SnmpPageCounter
{
    private static readonly byte[] Oid =
        { 0x06, 0x0C, 0x2B, 0x06, 0x01, 0x02, 0x01, 0x2B, 0x0A, 0x02, 0x01, 0x04, 0x01, 0x01 };

    private static readonly byte[] Request = BuildRequest("public");

    public static async Task<long?> ReadAsync(string ip)
    {
        try
        {
            using var udp = new UdpClient();
            udp.Connect(ip, 161);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await udp.SendAsync(Request, timeout.Token);
            var response = await udp.ReceiveAsync(timeout.Token);
            return Parse(response.Buffer);
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException)
        {
            return null;
        }
    }

    // El valor es el elemento que sigue al OID en la respuesta
    private static long? Parse(byte[] data)
    {
        var index = data.AsSpan().IndexOf(Oid);
        if (index < 0) return null;

        var pos = index + Oid.Length;
        if (pos + 2 > data.Length) return null;

        var tag = data[pos];
        var length = data[pos + 1];
        // INTEGER (0x02) o Counter32 (0x41); cualquier otro es "sin dato"
        if ((tag != 0x02 && tag != 0x41) || length > 8 || pos + 2 + length > data.Length) return null;

        long value = 0;
        for (var i = 0; i < length; i++) value = (value << 8) | data[pos + 2 + i];
        return value;
    }

    private static byte[] BuildRequest(string community)
    {
        static byte[] Tlv(byte tag, params byte[][] parts)
        {
            var body = parts.SelectMany(p => p).ToArray();
            return new[] { tag, (byte)body.Length }.Concat(body).ToArray();
        }

        byte[] zero = { 0x02, 0x01, 0x00 };
        byte[] requestId = { 0x02, 0x01, 0x01 };
        byte[] nullValue = { 0x05, 0x00 };

        var pdu = Tlv(0xA0, requestId, zero, zero, Tlv(0x30, Tlv(0x30, Oid, nullValue)));
        return Tlv(0x30, zero, Tlv(0x04, System.Text.Encoding.ASCII.GetBytes(community)), pdu);
    }
}
