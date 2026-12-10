using System.Text;

namespace ExoAtlas.Infrastructure.Archive;

/// <summary>
/// Minimal RFC 4180 record reader: quoted fields, escaped quotes ("") and line breaks inside quotes.
/// Blank lines and archive comment lines (starting with '#') are skipped.
/// </summary>
public sealed class CsvRecordReader(TextReader reader)
{
    private const char Quote = '"';
    private const char Separator = ',';
    private const char CommentMarker = '#';
    private const int ExpectedFieldCount = 32;

    private readonly StringBuilder _currentField = new();

    public async ValueTask<List<string>?> ReadRecordAsync(CancellationToken cancellationToken)
    {
        var line = await ReadNextDataLineAsync(cancellationToken);
        if (line is null) return null;

        var fields = new List<string>(ExpectedFieldCount);
        _currentField.Clear();
        var insideQuotes = false;

        while (true)
        {
            insideQuotes = ParseLine(line, fields, insideQuotes);
            if (!insideQuotes) break;

            var continuation = await reader.ReadLineAsync(cancellationToken);
            if (continuation is null) break;

            _currentField.Append('\n');
            line = continuation;
        }

        fields.Add(_currentField.ToString());
        return fields;
    }

    private async ValueTask<string?> ReadNextDataLineAsync(CancellationToken cancellationToken)
    {
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length > 0 && line[0] != CommentMarker)
                return line;
        }
        return null;
    }

    private bool ParseLine(string line, List<string> fields, bool insideQuotes)
    {
        for (var position = 0; position < line.Length; position++)
        {
            var character = line[position];
            if (insideQuotes)
            {
                if (character != Quote)
                    _currentField.Append(character);
                else if (position + 1 < line.Length && line[position + 1] == Quote)
                {
                    _currentField.Append(Quote);
                    position++;
                }
                else
                    insideQuotes = false;
            }
            else if (character == Quote)
                insideQuotes = true;
            else if (character == Separator)
            {
                fields.Add(_currentField.ToString());
                _currentField.Clear();
            }
            else
                _currentField.Append(character);
        }
        return insideQuotes;
    }
}
