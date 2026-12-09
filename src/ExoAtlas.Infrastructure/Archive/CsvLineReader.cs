using System.Text;

namespace ExoAtlas.Infrastructure.Archive;

/// <summary>
/// Minimal RFC 4180 record reader over a <see cref="TextReader"/>: quoted fields, escaped quotes ("")
/// and line breaks inside quotes. Reads one record at a time, so memory stays flat for any file size.
/// </summary>
public sealed class CsvLineReader(TextReader reader)
{
    private readonly StringBuilder _field = new();

    public async ValueTask<List<string>?> ReadRecordAsync(CancellationToken ct)
    {
        while (true)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line is null) return null;
            if (line.Length == 0 || line[0] == '#') continue; // blank lines and archive comment lines

            var fields = new List<string>(32);
            _field.Clear();
            var inQuotes = false;
            while (true)
            {
                for (var i = 0; i < line.Length; i++)
                {
                    var c = line[i];
                    if (inQuotes)
                    {
                        if (c == '"')
                        {
                            if (i + 1 < line.Length && line[i + 1] == '"') { _field.Append('"'); i++; }
                            else inQuotes = false;
                        }
                        else _field.Append(c);
                    }
                    else if (c == '"') inQuotes = true;
                    else if (c == ',') { fields.Add(_field.ToString()); _field.Clear(); }
                    else _field.Append(c);
                }

                if (!inQuotes) break;
                var next = await reader.ReadLineAsync(ct);
                if (next is null) break; // unterminated quote at EOF: keep what we have
                _field.Append('\n');
                line = next;
            }

            fields.Add(_field.ToString());
            return fields;
        }
    }
}
