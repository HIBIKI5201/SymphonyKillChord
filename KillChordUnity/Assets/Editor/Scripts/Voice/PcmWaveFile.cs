using System;
using System.IO;
using System.Text;

namespace KillChord.Editor.Voice
{
    /// <summary>
    ///     PCMのWAVファイルを、Assetsへ取り込まずに読むためのクラス。複数チャンネルは平均して1つにまとめる。
    /// </summary>
    internal sealed class PcmWaveFile
    {
        /// <summary> サンプリング周波数。 </summary>
        public int SampleRate { get; }

        /// <summary> 1チャンネルにまとめたサンプル（-1〜1）。 </summary>
        public float[] Samples { get; }

        /// <summary> 長さ（秒）。 </summary>
        public float DurationSeconds => (float)Samples.Length / SampleRate;

        /// <summary>
        ///     WAVファイルを読む。
        /// </summary>
        /// <param name="path"> WAVファイルの絶対パス。 </param>
        /// <returns> 読み込んだ波形。 </returns>
        public static PcmWaveFile Load(string path)
        {
            using BinaryReader reader = new(File.OpenRead(path));
            if (ReadChunkId(reader) != "RIFF" || reader.ReadUInt32() == 0 || ReadChunkId(reader) != "WAVE")
            {
                throw new InvalidDataException($"WAVファイルではありません: {path}");
            }

            int channels = 0;
            int sampleRate = 0;
            int bytesPerSample = 0;

            while (reader.BaseStream.Position + CHUNK_HEADER_SIZE <= reader.BaseStream.Length)
            {
                string id = ReadChunkId(reader);
                uint size = reader.ReadUInt32();
                long nextPosition = reader.BaseStream.Position + size + size % 2;

                if (id == "fmt ")
                {
                    ushort format = reader.ReadUInt16();
                    channels = reader.ReadUInt16();
                    sampleRate = reader.ReadInt32();
                    reader.ReadInt32();
                    reader.ReadUInt16();
                    bytesPerSample = reader.ReadUInt16() / BITS_PER_BYTE;

                    if (format != FORMAT_PCM && format != FORMAT_EXTENSIBLE)
                    {
                        throw new InvalidDataException($"PCM以外のWAVには対応していません: {path}");
                    }
                }
                else if (id == "data")
                {
                    if (channels == 0 || bytesPerSample < 2 || bytesPerSample > 4)
                    {
                        throw new InvalidDataException($"対応していない形式のWAVです: {path}");
                    }

                    byte[] data = reader.ReadBytes((int)size);
                    return new PcmWaveFile(sampleRate, Decode(data, channels, bytesPerSample));
                }

                reader.BaseStream.Position = nextPosition;
            }

            throw new InvalidDataException($"WAVに音声データがありません: {path}");
        }

        /// <summary>
        ///     指定した周波数へ変換したサンプルを返す。
        /// </summary>
        /// <param name="targetSampleRate"> 変換後のサンプリング周波数。 </param>
        /// <returns> 変換したサンプル。 </returns>
        public float[] Resample(int targetSampleRate)
        {
            if (targetSampleRate == SampleRate)
            {
                return Samples;
            }

            float[] resampled = new float[(int)((long)Samples.Length * targetSampleRate / SampleRate)];
            for (int i = 0; i < resampled.Length; i++)
            {
                double position = (double)i * SampleRate / targetSampleRate;
                int index = (int)position;
                float next = index + 1 < Samples.Length ? Samples[index + 1] : 0f;
                resampled[i] = Samples[index] + (next - Samples[index]) * (float)(position - index);
            }

            return resampled;
        }

        private const int CHUNK_HEADER_SIZE = 8;
        private const int CHUNK_ID_SIZE = 4;
        private const int BITS_PER_BYTE = 8;
        private const int INT_SIZE = 4;
        private const ushort FORMAT_PCM = 1;
        private const ushort FORMAT_EXTENSIBLE = 0xFFFE;
        private const double INT_RANGE = 2147483648d;

        /// <summary>
        ///     周波数とサンプルを指定して生成する。
        /// </summary>
        private PcmWaveFile(int sampleRate, float[] samples)
        {
            SampleRate = sampleRate;
            Samples = samples;
        }

        /// <summary>
        ///     チャンクの識別子を読む。
        /// </summary>
        private static string ReadChunkId(BinaryReader reader)
        {
            return Encoding.ASCII.GetString(reader.ReadBytes(CHUNK_ID_SIZE));
        }

        /// <summary>
        ///     16〜32ビットの整数を小数に直し、チャンネルを平均する。
        /// </summary>
        private static float[] Decode(byte[] data, int channels, int bytesPerSample)
        {
            float[] samples = new float[data.Length / (channels * bytesPerSample)];
            int offset = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                double sum = 0d;
                for (int channel = 0; channel < channels; channel++)
                {
                    // 上位の桁に詰めて、ビット数によらず同じ範囲の符号付き整数として扱う。
                    int value = 0;
                    for (int b = 0; b < bytesPerSample; b++)
                    {
                        value |= data[offset++] << (BITS_PER_BYTE * (INT_SIZE - bytesPerSample + b));
                    }

                    sum += value / INT_RANGE;
                }

                samples[i] = (float)(sum / channels);
            }

            return samples;
        }
    }
}
