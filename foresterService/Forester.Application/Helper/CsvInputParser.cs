using System.Runtime.CompilerServices;
using Forester.Application.Exceptions;
using Forester.Domain.Entities;

namespace Forester.Application.Helper;

public static class CsvInputParser
{
    public static List<UserInput> Parse(IEnumerable<string> lines, bool binaryEncoded = true)
    {
        var result = new List<UserInput>();

        foreach (var line in lines.Where(l => l.Length > 0))
        {
            int[] v = line.Split(',').Select(v => int.Parse(v)).ToArray();
            int[] row = binaryEncoded ? FromBinary(v) : FromCompact(v);

            ValidateInputValues(v, binaryEncoded);

            result.Add(new UserInput()
            {
                Elevation = row[0],
                Aspect = row[1],
                Slope = row[2],
                Horizontal_Distance_To_Hydrology = row[3],
                Vertical_Distance_To_Hydrology = row[4],
                Horizontal_Distance_To_Roadways = row[5],
                Hillshade_9am = row[6],
                Hillshade_Noon = row[7],
                Hillshade_3pm = row[8],
                Horizontal_Distance_To_Fire_Points = row[9],
                Wilderness_Area = row[10],
                Soil_Type = row[11]
            });
        }
        return result;
    }

    private static int[] FromBinary(int[] v)
    {
        if (v.Length != 54 && v.Length != 55) throw new FormatException($"Expected 54 values per row but found {v.Length}");

        ValidateOneHot(v, 10, 4, "Wilderness area");
        ValidateOneHot(v, 14, 40, "Soil type");

        var row = v.Take(10).ToList();
        row.Add(Array.IndexOf(v, 1, 10, 4) - 10 + 1);
        row.Add(Array.IndexOf(v, 1, 14, 40) - 14 + 1);
        return row.ToArray();
    }
    private static int[] FromCompact(int[] v)
    {
        if (v.Length != 12) throw new FormatException($"Expected 12 values but got {v.Length}");
        if (v[10] < 1 || v[10] > 4) throw new FormatException($"The wilderness area value should be between 1 and 4");
        if (v[11] < 1 || v[11] > 40) throw new FormatException($"Soil type values should be between 1 and 40");
        return v;
    }
    private static void ValidateInputValues(int[] v, bool binaryEncoded)
    {
        if (!HillshadeBetween0And255(v[6]) || !HillshadeBetween0And255(v[7]) ||
            !HillshadeBetween0And255(v[8]))
        {
            throw new InvalidInputException("Hillshade values must be between 0 and 255");
        }
        if (v[2] < 0 || v[2] > 360)
        {
            throw new InvalidInputException("Slope values must be between 0 and 360");
        }
        if (binaryEncoded)
        {
            ValidateOneHot(v, 10, 4, "Wilderness Area");
            ValidateOneHot(v, 14, 40, "Soil Type");
        }

    }

    private static void ValidateOneHot(int[] values, int start, int length, string name)
    {
        var block = values.Skip(start).Take(length).ToArray();
        if (block.Any(v => v != 0 && v != 1)) throw new InvalidInputException($"{name} column should contain only values 0 and 1");

        if (block.Count(v => v == 1) != 1) throw new InvalidInputException($"{name} column should only containt one value set to 1 per row");
    }

    private static bool HillshadeBetween0And255(int hillshade)
    {
        return (hillshade >= 0 && hillshade <= 255);
    }
}
