using System.Collections.Generic;
using System.Text;

public static class CsvParser
{
    private const char Quote = '"';
    private const char Separator = ',';
    private const char ByteOrderMark = '﻿';

    public static List<List<string>> Parse(string csv)
    {
        List<List<string>> rows = new List<List<string>>();
        List<string> row = new List<string>();
        StringBuilder cell = new StringBuilder();

        bool isInQuotes = false;
        bool isCellStart = true;
        int start = csv.Length > 0 && csv[0] == ByteOrderMark ? 1 : 0;

        for (int i = start; i < csv.Length; i++)
        {
            char c = csv[i];

            if (isInQuotes)
            {
                if (c != Quote)
                {
                    cell.Append(c);
                    continue;
                }

                if (i + 1 < csv.Length && csv[i + 1] == Quote)
                {
                    cell.Append(Quote);
                    i++;
                    continue;
                }

                isInQuotes = false;
                continue;
            }

            switch (c)
            {
                case Quote when isCellStart:
                    isInQuotes = true;
                    isCellStart = false;
                    break;
                case Separator:
                    EndCell(row, cell);
                    isCellStart = true;
                    break;
                case '\r':
                    break;
                case '\n':
                    EndCell(row, cell);
                    rows.Add(row);
                    row = new List<string>();
                    isCellStart = true;
                    break;
                default:
                    cell.Append(c);
                    isCellStart = false;
                    break;
            }
        }

        if (cell.Length > 0 || row.Count > 0)
        {
            EndCell(row, cell);
            rows.Add(row);
        }

        return rows;
    }

    private static void EndCell(List<string> row, StringBuilder cell)
    {
        row.Add(cell.ToString());
        cell.Clear();
    }
}
