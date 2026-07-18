using System;
using System.IO;

namespace TERRA.Terrain
{
    public sealed class Float32HeightField
    {
        private readonly float[] samples;

        private Float32HeightField(int width, int height, float[] samples)
        {
            Width = width;
            Height = height;
            this.samples = samples;
        }

        public int Width { get; }
        public int Height { get; }

        public float this[int column, int row] => samples[(row * Width) + column];

        public static Float32HeightField LoadLittleEndian(string path, int width, int height)
        {
            if (!BitConverter.IsLittleEndian)
            {
                throw new PlatformNotSupportedException("The Jezero ENVI height field is little-endian.");
            }

            int expectedByteCount = checked(width * height * sizeof(float));
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length != expectedByteCount)
            {
                throw new InvalidDataException(
                    $"Expected {expectedByteCount} bytes for a {width} x {height} Float32 height field, " +
                    $"but found {bytes.Length} bytes at {path}.");
            }

            float[] values = new float[width * height];
            Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length);

            for (int index = 0; index < values.Length; index++)
            {
                float value = values[index];
                if (!float.IsFinite(value) || value < -1.0e30f)
                {
                    throw new InvalidDataException($"Invalid or no-data elevation at sample {index}: {value}.");
                }
            }

            return new Float32HeightField(width, height, values);
        }
    }
}
