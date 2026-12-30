using System.Runtime.InteropServices;

namespace Afterimage;

/// Reads sound from Afterimage (32-bit floats) and writes it as an MP3 at 192 kbps.
static class Program
{
    static int Main(string[] args)
    {
        string Argument(string name) => Array.IndexOf(args, "--" + name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : throw new ArgumentException($"--{name} is missing.");
        try
        {
            int channels = int.Parse(Argument("channels")), frame = 4 * channels, have = 0;
            var encoder = new MP3Encoder(int.Parse(Argument("rate")), channels, 192);
            using var input = Console.OpenStandardInput();
            using var file = File.Create(Argument("output"));
            var buffer = new byte[1 << 16];
            for (int n; (n = input.Read(buffer, have, buffer.Length - have)) > 0;)
            {
                have += n;
                int whole = have / frame * frame;
                file.Write(encoder.Encode(MemoryMarshal.Cast<byte, float>(buffer.AsSpan(0, whole))));
                buffer.AsSpan(whole, have - whole).CopyTo(buffer);
                have -= whole;
            }
            file.Write(encoder.Finish());
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
