using System;
using System.IO;

namespace TERRA.Terrain
{
    public sealed class Int16HeightField
    {
        private readonly short[] values;

        private Int16HeightField(int columns, int rows, short[] values)
        {
            Columns = columns;
            Rows = rows;
            this.values = values;
        }

        public int Columns { get; }
        public int Rows { get; }
        public float this[int column, int row] => values[(row * Columns) + column];

        public static Int16HeightField LoadBigEndian(string path, int columns, int rows)
        {
            byte[] bytes = File.ReadAllBytes(path);
            int sampleCount = checked(columns * rows);
            int expectedBytes = checked(sampleCount * sizeof(short));
            if (bytes.Length != expectedBytes)
            {
                throw new InvalidDataException(
                    $"Expected {expectedBytes} bytes for a {columns} x {rows} Int16 height field, " +
                    $"but found {bytes.Length} at {path}.");
            }

            short[] samples = new short[sampleCount];
            for (int index = 0; index < sampleCount; index++)
            {
                int byteIndex = index * 2;
                samples[index] = unchecked((short)((bytes[byteIndex] << 8) | bytes[byteIndex + 1]));
            }

            return new Int16HeightField(columns, rows, samples);
        }
    }
}
