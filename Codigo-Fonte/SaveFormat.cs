using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace RotaSave
{
    internal static class SaveFormat
    {
        internal const int MaxBytes = 128 * 1024 * 1024;
        internal static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        // Public file-format constant used by the simulator's save container.
        private static readonly byte[] ContainerKey = {
            0x2a, 0x5f, 0xcb, 0x17, 0x91, 0xd2, 0x2f, 0xb6, 0x02, 0x45, 0xb3, 0xd8, 0x36, 0x9e, 0xd0, 0xb2,
            0xc2, 0x73, 0x71, 0x56, 0x3f, 0xbf, 0x1f, 0x3c, 0x9e, 0xdf, 0x6b, 0x11, 0x82, 0x5a, 0x5d, 0x0a
        };

        internal static byte[] Read(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length < 4 || stream.Length > MaxBytes)
                    throw new InvalidDataException("O arquivo está vazio, incompleto ou acima do limite de 128 MB.");
                var bytes = new byte[stream.Length];
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int read = stream.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0) throw new EndOfStreamException();
                    offset += read;
                }
                return bytes;
            }
        }

        internal static string Decode(byte[] bytes)
        {
            try
            {
                if (HasMagic(bytes, "ScsC")) bytes = Unwrap(bytes);
                if (HasMagic(bytes, "BSII")) return new BinarySii(bytes).Decode();
                if (HasMagic(bytes, "SiiN") ||
                    (bytes.Length >= 7 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf))
                    return Utf8.GetString(bytes).TrimStart('\uFEFF');
                throw new InvalidDataException("Formato de save desconhecido.");
            }
            catch (CryptographicException)
            {
                throw new InvalidDataException("O conteúdo compactado do save está inválido.");
            }
            catch (EndOfStreamException)
            {
                throw new InvalidDataException("O save está incompleto.");
            }
        }

        private static bool HasMagic(byte[] data, string magic)
        {
            return data.Length >= 4 && Encoding.ASCII.GetString(data, 0, 4) == magic;
        }

        private static byte[] Unwrap(byte[] data)
        {
            const int headerBytes = 56;
            if (data.Length <= headerBytes || (data.Length - headerBytes) % 16 != 0)
                throw new InvalidDataException("Cabeçalho ScsC inválido.");

            int expected = BitConverter.ToInt32(data, 52);
            if (expected < 4 || expected > MaxBytes)
                throw new InvalidDataException("Tamanho do conteúdo ScsC inválido.");

            byte[] packed;
            var iv = new byte[16];
            Buffer.BlockCopy(data, 36, iv, 0, iv.Length);
            using (var aes = Aes.Create())
            {
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.None;
                using (var decryptor = aes.CreateDecryptor(ContainerKey, iv))
                    packed = decryptor.TransformFinalBlock(data, headerBytes, data.Length - headerBytes);
            }

            if ((packed[0] & 15) != 8 || (packed[0] * 256 + packed[1]) % 31 != 0 || (packed[1] & 32) != 0)
                throw new InvalidDataException("Fluxo zlib inválido.");

            using (var compressed = new MemoryStream(packed, 2, packed.Length - 2))
            using (var inflated = new DeflateStream(compressed, CompressionMode.Decompress))
            {
                var bytes = new byte[expected];
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int read = inflated.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0) throw new EndOfStreamException();
                    offset += read;
                }
                if (inflated.ReadByte() != -1)
                    throw new InvalidDataException("O conteúdo excede o tamanho informado pelo save.");
                return bytes;
            }
        }
    }

    internal sealed class BinarySii
    {
        private sealed class Field
        {
            internal uint Type;
            internal string Name;
            internal Dictionary<uint, string> Ordinals;
        }

        private sealed class Layout
        {
            internal string Name;
            internal readonly List<Field> Fields = new List<Field>();
        }

        private static readonly Dictionary<uint, uint> ArrayTypes = new Dictionary<uint, uint> {
            { 2, 1 }, { 4, 3 }, { 6, 5 }, { 8, 7 }, { 10, 9 }, { 18, 17 }, { 24, 23 }, { 26, 25 },
            { 38, 37 }, { 40, 39 }, { 42, 41 }, { 44, 43 }, { 50, 49 }, { 52, 51 }, { 54, 53 },
            { 58, 57 }, { 60, 59 }, { 62, 61 }
        };

        private readonly byte[] data;
        private BinaryReader input;
        private uint version;

        internal BinarySii(byte[] data)
        {
            this.data = data;
        }

        internal string Decode()
        {
            using (input = new BinaryReader(new MemoryStream(data, false)))
            {
                input.ReadUInt32();
                version = input.ReadUInt32();
                if (version < 1 || version > 3)
                    throw new InvalidDataException("Versão BSII ainda sem suporte: " + version);

                var layouts = new Dictionary<uint, Layout>();
                var text = new StringBuilder("SiiNunit\n{\n");
                while (input.BaseStream.Position < data.Length)
                {
                    uint type = input.ReadUInt32();
                    if (type == 0)
                    {
                        if (input.ReadByte() == 0)
                        {
                            if (input.BaseStream.Position != data.Length)
                                throw new InvalidDataException("Dados inesperados após o encerramento do BSII.");
                            return text.Append("}\n").ToString();
                        }
                        uint id = input.ReadUInt32();
                        if (layouts.ContainsKey(id)) throw new InvalidDataException("Esquema BSII repetido.");
                        layouts.Add(id, ReadLayout());
                    }
                    else
                    {
                        Layout layout;
                        if (!layouts.TryGetValue(type, out layout))
                            throw new InvalidDataException("Estrutura BSII desconhecida: " + type);
                        WriteUnit(text, layout);
                        if (text.Length > SaveFormat.MaxBytes)
                            throw new InvalidDataException("O save convertido excede 128 MB.");
                    }
                }
                throw new InvalidDataException("Marcador de encerramento BSII ausente.");
            }
        }

        private Layout ReadLayout()
        {
            var layout = new Layout { Name = Token() };
            uint type;
            while ((type = input.ReadUInt32()) != 0)
            {
                var field = new Field { Type = type, Name = Token() };
                if (type == 55)
                {
                    field.Ordinals = new Dictionary<uint, string>();
                    int count = Count(8);
                    for (int index = 0; index < count; index++)
                        field.Ordinals.Add(input.ReadUInt32(), SaveFormat.Utf8.GetString(StringBytes()));
                }
                layout.Fields.Add(field);
            }
            return layout;
        }

        private void WriteUnit(StringBuilder text, Layout layout)
        {
            string id = Identifier();
            if (id == "null" || id.Length == 0)
                throw new InvalidDataException("Identificador de unidade BSII inválido.");
            text.Append(layout.Name).Append(" : ").Append(id).Append(" {\n");
            foreach (Field field in layout.Fields)
            {
                uint elementType;
                if (!ArrayTypes.TryGetValue(field.Type, out elementType))
                {
                    text.Append(' ').Append(field.Name).Append(": ").Append(Value(field, field.Type, false)).Append('\n');
                    continue;
                }

                int count = Count(1);
                text.Append(' ').Append(field.Name).Append(": ").Append(count).Append('\n');
                for (int index = 0; index < count; index++)
                {
                    text.Append(' ').Append(field.Name).Append('[').Append(index).Append("]: ")
                        .Append(Value(field, elementType, true)).Append('\n');
                }
            }
            text.Append("}\n\n");
        }

        private string Value(Field field, uint type, bool array)
        {
            switch (type)
            {
                case 1: return Quote(StringBytes());
                case 3: return TokenValue(Packed(input.ReadUInt64()));
                case 5: return Float(input.ReadSingle());
                case 7: return FloatVector(2, false);
                case 9: return FloatVector(3, false);
                case 17: return IntVector(3);
                case 23: return FloatVector(4, true);
                case 25: return Placement();
                case 37: return Number(input.ReadInt32());
                case 39:
                case 47: return Unsigned(input.ReadUInt32(), uint.MaxValue, false);
                case 41:
                    short signed = input.ReadInt16();
                    return !array && signed == short.MaxValue ? "nil" : Number(signed);
                case 43: return Unsigned(input.ReadUInt16(), ushort.MaxValue, array);
                case 49: return Number(input.ReadInt64());
                case 51: return Unsigned(input.ReadUInt64(), ulong.MaxValue, array);
                case 53: return input.ReadByte() == 0 ? "false" : "true";
                case 55:
                    uint key = input.ReadUInt32();
                    string value;
                    return TokenValue(field.Ordinals.TryGetValue(key, out value) ? value : "");
                case 57:
                case 59:
                case 61: return Identifier();
                case 65: return IntVector(2);
                default: throw new InvalidDataException("Tipo BSII desconhecido (" + type + ") no campo " + field.Name + ".");
            }
        }

        private string FloatVector(int size, bool quaternion)
        {
            var values = new string[size];
            for (int i = 0; i < size; i++) values[i] = Float(input.ReadSingle());
            if (quaternion)
                return "(" + values[0] + "; " + string.Join(", ", values, 1, size - 1) + ")";
            return "(" + string.Join(", ", values) + ")";
        }

        private string IntVector(int size)
        {
            var items = new string[size];
            for (int index = 0; index < size; index++) items[index] = Number(input.ReadInt32());
            return "(" + string.Join(", ", items) + ")";
        }

        private string Placement()
        {
            float x = input.ReadSingle();
            float y = input.ReadSingle();
            float z = input.ReadSingle();
            if (version > 1)
            {
                int bias = (int)input.ReadSingle();
                x += ((bias & 4095) - 2048) * 512;
                z += (((bias >> 12) & 4095) - 2048) * 512;
            }
            return "(" + Float(x) + ", " + Float(y) + ", " + Float(z) + ") " + FloatVector(4, true);
        }

        private string Identifier()
        {
            int count = input.ReadByte();
            if (count == 0) return "null";
            if (count == 255)
            {
                ulong address = input.ReadUInt64();
                string upper = address >> 48 == 0 ? "" : (address >> 48).ToString("x") + ".";
                uint middle = (uint)((address >> 32) & 65535);
                if (middle != 0) upper += middle.ToString("x") + ".";
                return "_nameless." + upper + ((address >> 16) & 65535).ToString("x4") + "." + (address & 65535).ToString("x4");
            }

            var parts = new string[count];
            for (int index = 0; index < count; index++) parts[index] = Packed(input.ReadUInt64());
            return string.Join(".", parts);
        }

        private static string Packed(ulong value)
        {
            const string alphabet = "0123456789abcdefghijklmnopqrstuvwxyz_";
            var characters = new StringBuilder(12);
            while (value > 0)
            {
                int digit = (int)(value % 38);
                if (digit > 0) characters.Append(alphabet[digit - 1]);
                value /= 38;
            }
            return characters.ToString();
        }

        private int Count(int minimumBytes)
        {
            uint count = input.ReadUInt32();
            if (count > (data.Length - input.BaseStream.Position) / minimumBytes || count > SaveFormat.MaxBytes)
                throw new InvalidDataException("Quantidade BSII fora do limite.");
            return (int)count;
        }

        private byte[] StringBytes()
        {
            return input.ReadBytes(Count(1));
        }

        private string Token()
        {
            string token = SaveFormat.Utf8.GetString(StringBytes());
            if (token.Length == 0 || !System.Text.RegularExpressions.Regex.IsMatch(token, @"^[a-zA-Z0-9_.]+$"))
                throw new InvalidDataException("Nome de campo ou unidade BSII inválido.");
            return token;
        }

        private static string TokenValue(string value)
        {
            return value.Length > 0 && System.Text.RegularExpressions.Regex.IsMatch(value, @"^[a-zA-Z0-9_]+$")
                ? value : Quote(SaveFormat.Utf8.GetBytes(value));
        }

        private static string Quote(byte[] bytes)
        {
            var value = new StringBuilder("\"");
            foreach (byte b in bytes)
            {
                if (b < 32 || b > 126 || b == '"' || b == '\\')
                    value.Append(@"\x").Append(b.ToString("x2"));
                else
                    value.Append((char)b);
            }
            return value.Append('"').ToString();
        }

        private static string Float(float value)
        {
            return "&" + BitConverter.ToUInt32(BitConverter.GetBytes(value), 0).ToString("x8");
        }

        private static string Number(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string Unsigned(ulong value, ulong nil, bool literal)
        {
            return !literal && value == nil ? "nil" : value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
