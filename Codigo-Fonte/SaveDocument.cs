using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace RotaSave
{
    internal sealed class SaveDocument
    {
        internal static readonly string[] Fields = {
            "money_account", "experience_points", "adr", "long_dist", "heavy", "fragile", "urgent", "mechanical"
        };

        private static readonly Regex Units = new Regex(
            @"(?m)^[ \t]*(?<type>economy|bank)[ \t]*:[ \t]*(?<id>[a-zA-Z0-9_.]+)[ \t]*\{[ \t]*\r?\n(?<body>[\s\S]*?)^[ \t]*\}[ \t]*(?=\r?$)",
            RegexOptions.CultureInvariant);
        private readonly string text;
        private readonly Group[] numbers = new Group[Fields.Length];

        internal string Path { get; private set; }
        internal byte[] Original { get; private set; }
        internal long[] Values { get; private set; }
        internal string Format { get { return Encoding.ASCII.GetString(Original, 0, 4); } }

        private SaveDocument(string path, byte[] bytes)
        {
            Path = path;
            Original = bytes;
            text = SaveFormat.Decode(bytes);
            if (!Regex.IsMatch(text, @"\ASiiNunit\s*\{") || !text.TrimEnd().EndsWith("}"))
                throw new InvalidDataException("Estrutura SiiNunit inválida.");
            Match[] units = Units.Matches(text).Cast<Match>().ToArray();
            Match economy = RequireUnique(units.Where(unit => unit.Groups["type"].Value == "economy"), "economia");
            Group bankId = ReadField(economy.Groups["body"], "bank", @"[a-zA-Z0-9_.]+");
            Match bank = RequireUnique(units.Where(unit => unit.Groups["type"].Value == "bank" &&
                unit.Groups["id"].Value == bankId.Value), "banco do jogador");

            Values = new long[Fields.Length];
            for (int index = 0; index < Fields.Length; index++)
            {
                Group section = (index == 0 ? bank : economy).Groups["body"];
                numbers[index] = ReadField(section, Fields[index], @"-?[0-9]+");
                offsets[index] = section.Index + numbers[index].Index;
                long number;
                if (!long.TryParse(numbers[index].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number))
                    throw new InvalidDataException("Valor inválido em " + Fields[index] + ".");
                Values[index] = number;
            }
            Validate(Values);
        }

        internal static SaveDocument Open(string path)
        {
            if (!String.Equals(System.IO.Path.GetFileName(path), "game.sii", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Selecione o arquivo game.sii do save.");
            return new SaveDocument(System.IO.Path.GetFullPath(path), SaveFormat.Read(path));
        }

        private static Match RequireUnique(IEnumerable<Match> matches, string subject)
        {
            Match[] found = matches.Take(2).ToArray();
            if (found.Length != 1) throw new InvalidDataException("Não foi possível identificar " + subject + " no save.");
            return found[0];
        }

        private static Group ReadField(Group body, string key, string valuePattern)
        {
            var pattern = new Regex(@"(?m)^[ \t]*" + Regex.Escape(key) + @"[ \t]*:[ \t]*(?<value>" +
                valuePattern + @")[ \t]*(?:(?://|#)[^\r\n]*)?(?=\r?$)", RegexOptions.CultureInvariant);
            return RequireUnique(pattern.Matches(body.Value).Cast<Match>(), "o campo " + key).Groups["value"];
        }

        private static void Validate(long[] values)
        {
            if (values.Length != Fields.Length || values[1] < 0 || values[1] > int.MaxValue ||
                values[2] < 0 || values[2] > 63 || values.Skip(3).Any(value => value < 0 || value > 6))
                throw new InvalidDataException("XP ou habilidades fora do intervalo aceito pelo editor.");
        }

        internal string Save(long[] values)
        {
            Validate(values);
            if (Values.SequenceEqual(values)) return null;

            var edits = Enumerable.Range(0, Fields.Length).Where(index => values[index] != Values[index])
                .OrderByDescending(index => offsets[index]);
            var result = new StringBuilder(text);
            foreach (int index in edits)
                result.Remove(offsets[index], numbers[index].Length)
                    .Insert(offsets[index], values[index].ToString(CultureInfo.InvariantCulture));

            byte[] bytes = SaveFormat.Utf8.GetBytes(result.ToString());
            var verified = new SaveDocument(Path, bytes);
            if (!verified.Values.SequenceEqual(values))
                throw new InvalidDataException("Falha ao verificar a edição.");
            return Replace(bytes);
        }

        internal string Restore(string backup)
        {
            if (!String.Equals(System.IO.Path.GetDirectoryName(backup), System.IO.Path.GetDirectoryName(Path), StringComparison.OrdinalIgnoreCase) ||
                !System.IO.Path.GetFileName(backup).StartsWith("game.sii.rotasave.", StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(System.IO.Path.GetExtension(backup), ".bak", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Selecione um backup deste slot.");
            byte[] bytes = SaveFormat.Read(backup);
            new SaveDocument(Path, bytes);
            if (Original.SequenceEqual(bytes)) return null;
            return Replace(bytes);
        }

        private string Replace(byte[] bytes)
        {
            using (var mutex = new Mutex(false, @"Local\RotaSave.Write"))
            {
                bool acquired = false;
                try
                {
                    try { acquired = mutex.WaitOne(0); }
                    catch (AbandonedMutexException) { acquired = true; }
                    if (!acquired) throw new IOException("Outra edição já está em andamento.");

                    if (GameIsRunning())
                        throw new IOException("Feche o Euro Truck Simulator 2 antes de alterar o save.");

                    string backup = Path + ".rotasave." + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture)
                        + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".bak";
                    string temporary = Path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            stream.Write(bytes, 0, bytes.Length);
                            stream.Flush(true);
                        }
                        if (GameIsRunning())
                            throw new IOException("Feche o Euro Truck Simulator 2 antes de alterar o save.");
                        if (!Original.SequenceEqual(SaveFormat.Read(Path)))
                            throw new IOException("O save mudou desde que foi aberto. Abra o arquivo novamente.");
                        File.Replace(temporary, Path, backup);
                        return backup;
                    }
                    finally
                    {
                        if (File.Exists(temporary)) File.Delete(temporary);
                    }
                }
                finally
                {
                    if (acquired) mutex.ReleaseMutex();
                }
            }
        }

        private static bool GameIsRunning()
        {
            Process[] processes = Process.GetProcessesByName("eurotrucks2");
            foreach (Process process in processes) process.Dispose();
            return processes.Length > 0;
        }

        private readonly int[] offsets = new int[Fields.Length];
    }

    internal static class Progression
    {
        internal const int MaxLevel = 150;
        private static readonly int[] Steps = {
            200, 500, 700, 900, 1000, 1100, 1300, 1600, 1700, 2100, 2300, 2600, 2700, 2900, 3000,
            3100, 3400, 3700, 4000, 4300, 4600, 4700, 4900, 5200, 5700, 5900, 6000, 6200, 6600, 6800
        };

        private static readonly int[] Thresholds = BuildThresholds();

        private static int[] BuildThresholds()
        {
            var thresholds = new int[MaxLevel + 1];
            for (int level = 1; level <= MaxLevel; level++)
                thresholds[level] = thresholds[level - 1] + Steps[Math.Min(level, Steps.Length) - 1];
            return thresholds;
        }

        internal static int MinimumXp(int level)
        {
            return Thresholds[level];
        }

        internal static int Level(int xp)
        {
            int index = Array.BinarySearch(Thresholds, xp);
            return index >= 0 ? index : ~index - 1;
        }
    }
}
