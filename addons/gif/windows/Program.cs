using System.Globalization;

/// Reads pictures from Afterimage (BGRA) and writes them as a looping GIF.
static class Program
{
    static int Main(string[] args)
    {
        string Argument(string name) => Array.IndexOf(args, "--" + name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : throw new ArgumentException($"--{name} is missing.");
        try
        {
            int width = int.Parse(Argument("width")), height = int.Parse(Argument("height")), count = int.Parse(Argument("count"));
            int delay = (int)Math.Round(100 / double.Parse(Argument("fps"), CultureInfo.InvariantCulture)); // GIF times are in hundredths of a second
            using var input = Console.OpenStandardInput();
            using var g = new BinaryWriter(File.Create(Argument("output")));
            g.Write("GIF89a"u8);
            g.Write((ushort)width);
            g.Write((ushort)height);
            g.Write(new byte[] { 0x70, 0, 0, 0x21, 0xFF, 11 });
            g.Write("NETSCAPE2.0"u8);
            g.Write(new byte[] { 3, 1, 0, 0, 0 }); // loop forever
            var picture = new byte[width * height * 4];
            for (int i = 0; i < count; i++)
            {
                input.ReadExactly(picture);
                var (palette, pixels) = Colors.Pick(picture);
                g.Write(new byte[] { 0x21, 0xF9, 4, 1 << 2 });
                g.Write((ushort)delay);
                g.Write(new byte[] { 0, 0, 0x2C, 0, 0, 0, 0 });
                g.Write((ushort)width);
                g.Write((ushort)height);
                g.Write((byte)0x87); // 256 colors of its own
                g.Write(palette);
                Lzw.Write(g, pixels);
            }
            g.Write((byte)0x3B);
            return 0;
        }
        catch (EndOfStreamException) { Console.Error.WriteLine("The clip ended too soon."); return 1; }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}

/// The 256 colors that fit a picture best: the box of colors with the most to gain is split in two until there are enough.
static class Colors
{
    const int Side = 32; // 5 bits each of red, green and blue

    public static (byte[] Palette, byte[] Pixels) Pick(byte[] bgra)
    {
        int Key(int i) => bgra[i + 2] >> 3 << 10 | bgra[i + 1] >> 3 << 5 | bgra[i] >> 3;
        var count = new int[Side * Side * Side];
        var sum = new long[count.Length * 3];
        for (int i = 0; i < bgra.Length; i += 4)
        {
            int k = Key(i);
            count[k]++;
            for (int c = 0; c < 3; c++) sum[k * 3 + c] += bgra[i + 2 - c];
        }
        double Mean(int k, int c) => sum[k * 3 + c] / (double)count[k];
        // The channel that varies most in a box, and by how much over all its pixels.
        (int[] Keys, int Channel, double Spread) Box(int[] keys)
        {
            double n = keys.Sum(k => (double)count[k]), worst = 0;
            int channel = 0;
            for (int c = 0; c < 3; c++)
            {
                double mean = keys.Sum(k => (double)sum[k * 3 + c]) / n, spread = keys.Sum(k => count[k] * (Mean(k, c) - mean) * (Mean(k, c) - mean));
                if (spread > worst) (worst, channel) = (spread, c);
            }
            return (keys, channel, keys.Length > 1 ? worst : 0);
        }
        var boxes = new List<(int[] Keys, int Channel, double Spread)> { Box(Enumerable.Range(0, count.Length).Where(k => count[k] > 0).ToArray()) };
        while (boxes.Count < 256)
        {
            var box = boxes.MaxBy(b => b.Spread);
            if (box.Spread <= 0) break;
            boxes.Remove(box);
            var sorted = box.Keys.OrderBy(k => Mean(k, box.Channel)).ToArray();
            double mean = sorted.Sum(k => (double)sum[k * 3 + box.Channel]) / sorted.Sum(k => (double)count[k]);
            int at = Math.Clamp(Array.FindIndex(sorted, k => Mean(k, box.Channel) > mean), 1, sorted.Length - 1);
            boxes.Add(Box(sorted[..at]));
            boxes.Add(Box(sorted[at..]));
        }
        var palette = new byte[256 * 3];
        var nearest = new byte[count.Length];
        for (int b = 0; b < boxes.Count; b++)
        {
            double n = boxes[b].Keys.Sum(k => (double)count[k]);
            for (int c = 0; c < 3; c++) palette[b * 3 + c] = (byte)Math.Round(boxes[b].Keys.Sum(k => (double)sum[k * 3 + c]) / n);
            foreach (int k in boxes[b].Keys) nearest[k] = (byte)b;
        }
        var pixels = new byte[bgra.Length / 4];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = nearest[Key(i * 4)];
        return (palette, pixels);
    }
}

/// GIF's compression, for 8-bit pixels.
static class Lzw
{
    public static void Write(BinaryWriter g, byte[] pixels)
    {
        const int clear = 256, end = 257;
        var packed = new List<byte>();
        int bits = 0, held = 0, size = 9, next = 258;
        void Put(int code)
        {
            bits |= code << held;
            for (held += size; held >= 8; held -= 8, bits >>= 8) packed.Add((byte)bits);
        }
        var codes = new Dictionary<int, int>();
        Put(clear);
        int current = pixels[0];
        foreach (byte p in pixels.AsSpan(1))
        {
            int key = current << 8 | p;
            if (codes.TryGetValue(key, out int known)) { current = known; continue; }
            Put(current);
            if (next < 4096)
            {
                codes[key] = next++;
                if (next > 1 << size && size < 12) size++;
            }
            else
            {
                Put(clear);
                codes.Clear();
                (size, next) = (9, 258);
            }
            current = p;
        }
        Put(current);
        Put(end);
        if (held > 0) packed.Add((byte)bits);
        g.Write((byte)8);
        for (int i = 0; i < packed.Count; i += 255)
        {
            int n = Math.Min(255, packed.Count - i);
            g.Write((byte)n);
            g.Write(packed.GetRange(i, n).ToArray());
        }
        g.Write((byte)0);
    }
}
