namespace TheUnseenBanner.Companion
{
    /// <summary>Just enough WAV reading for hand-made cue material: the chunks are
    /// walked rather than assumed, because an editor's export carries metadata
    /// (<c>bext</c>, <c>LIST</c>, cue points) between the header and the audio, and
    /// the classic "audio starts at byte 44" shortcut reads that metadata as sound.
    /// </summary>
    internal static class WaveFile
    {
        private const int FormatPcm = 1;
        private const int FormatFloat = 3;
        private const int FormatExtensible = 0xFFFE;

        /// <summary>Read a file as one mono channel at <paramref name="targetRate"/>,
        /// in the -1..1 the mixer works in. Mono because the sonar's own equal-power
        /// pan is what places a cue in the player's head: a stereo recording placing
        /// itself would fight the one thing the cue exists to say, which is which way
        /// the hex lies.</summary>
        internal static double[] ReadMono(string path, int targetRate)
        {
            using FileStream stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);

            if (ReadFourCc(reader) != "RIFF")
                throw new InvalidDataException("not a RIFF file.");
            reader.ReadUInt32(); // Declared size; the chunk walk is the real bound.
            if (ReadFourCc(reader) != "WAVE")
                throw new InvalidDataException("not a WAVE file.");

            int format = 0;
            int channels = 0;
            int sourceRate = 0;
            int bits = 0;
            byte[]? data = null;

            while (stream.Position + 8 <= stream.Length)
            {
                string id = ReadFourCc(reader);
                long size = reader.ReadUInt32();
                // Chunks are word-aligned: an odd size is followed by a pad byte
                // which belongs to no one.
                long next = stream.Position + size + (size % 2);

                if (id == "fmt " && size >= 16)
                {
                    format = reader.ReadUInt16();
                    channels = reader.ReadUInt16();
                    sourceRate = reader.ReadInt32();
                    reader.ReadInt32();  // Byte rate, derivable from the rest.
                    reader.ReadUInt16(); // Block align, likewise.
                    bits = reader.ReadUInt16();

                    // WAVE_FORMAT_EXTENSIBLE hides the real format in the first two
                    // bytes of a sub-format GUID. Read past it, or 32-bit float —
                    // which is what several editors export by default — is taken for
                    // PCM and comes out as noise.
                    if (format == FormatExtensible && size >= 40)
                    {
                        reader.ReadUInt16(); // Extension size.
                        reader.ReadUInt16(); // Valid bits per sample.
                        reader.ReadUInt32(); // Channel mask.
                        format = reader.ReadUInt16();
                    }
                }
                else if (id == "data" && size > 0)
                {
                    data = reader.ReadBytes((int)Math.Min(size, int.MaxValue));
                }

                if (next > stream.Length) break;
                stream.Position = next;
            }

            if (data == null) throw new InvalidDataException("no data chunk.");
            if (channels is < 1 or > 8)
                throw new InvalidDataException($"unsupported channel count {channels}.");
            if (sourceRate is < 1_000 or > 384_000)
                throw new InvalidDataException($"unsupported sample rate {sourceRate}.");

            double[] mono = ToMono(data, format, channels, bits);
            return sourceRate == targetRate ? mono : Resample(mono, sourceRate, targetRate);
        }

        private static double[] ToMono(byte[] data, int format, int channels, int bits)
        {
            int bytesPerSample = bits / 8;
            if (bytesPerSample <= 0 || !IsSupported(format, bits))
            {
                throw new InvalidDataException(
                    $"unsupported format {format} at {bits} bits. " +
                    "Export as 16-bit PCM.");
            }

            int frameBytes = bytesPerSample * channels;
            int frames = data.Length / frameBytes;
            var mono = new double[frames];

            for (int frame = 0; frame < frames; frame++)
            {
                double sum = 0.0;
                int offset = frame * frameBytes;
                for (int channel = 0; channel < channels; channel++)
                {
                    sum += ReadSample(data, offset + channel * bytesPerSample, format, bits);
                }
                mono[frame] = sum / channels;
            }

            return mono;
        }

        private static bool IsSupported(int format, int bits)
        {
            if (format == FormatPcm) return bits is 8 or 16 or 24 or 32;
            if (format == FormatFloat) return bits is 32 or 64;
            return false;
        }

        private static double ReadSample(byte[] data, int offset, int format, int bits)
        {
            if (format == FormatFloat)
            {
                return bits == 32
                    ? BitConverter.ToSingle(data, offset)
                    : BitConverter.ToDouble(data, offset);
            }

            switch (bits)
            {
                // 8-bit PCM is the odd one out in the format: unsigned, centred on
                // 128 rather than on zero.
                case 8: return (data[offset] - 128) / 128.0;
                case 16: return BitConverter.ToInt16(data, offset) / 32_768.0;
                case 24:
                    int value = data[offset] | (data[offset + 1] << 8)
                                             | (data[offset + 2] << 16);
                    // Sign-extend the 24th bit by hand; there is no Int24.
                    if ((value & 0x800000) != 0) value -= 0x1000000;
                    return value / 8_388_608.0;
                default: return BitConverter.ToInt32(data, offset) / 2_147_483_648.0;
            }
        }

        /// <summary>Linear interpolation. These are short, quiet, hand-made cues and
        /// the common case is a file already at 48 kHz, which skips this entirely;
        /// a windowed-sinc resampler would be precision nobody can hear.</summary>
        private static double[] Resample(double[] source, int sourceRate, int targetRate)
        {
            if (source.Length == 0) return source;

            double ratio = targetRate / (double)sourceRate;
            var resampled = new double[Math.Max(1, (int)(source.Length * ratio))];
            for (int index = 0; index < resampled.Length; index++)
            {
                double position = index / ratio;
                int left = (int)position;
                int right = Math.Min(left + 1, source.Length - 1);
                double fraction = position - left;
                if (left >= source.Length) break;
                resampled[index] = source[left] * (1.0 - fraction) + source[right] * fraction;
            }

            return resampled;
        }

        private static string ReadFourCc(BinaryReader reader)
        {
            byte[] bytes = reader.ReadBytes(4);
            if (bytes.Length < 4) return string.Empty;
            return new string(bytes.Select(b => (char)b).ToArray());
        }
    }
}
