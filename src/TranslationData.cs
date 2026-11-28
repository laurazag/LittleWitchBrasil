using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace LittleWitchBrasil.Runtime
{
    internal sealed class TranslationData
    {
        public readonly Dictionary<string, Dictionary<long, string>> Tables = new Dictionary<string, Dictionary<long, string>>(StringComparer.Ordinal);
        public readonly Dictionary<long, string> Dialogue = new Dictionary<long, string>();
        public readonly Dictionary<string, Dictionary<int, string>> Quests = new Dictionary<string, Dictionary<int, string>>(StringComparer.Ordinal);
        public static long DialogueKey(int conversation, int entry) { return ((long)conversation << 32) | (uint)entry; }
        public static BinaryReader Resource(string name)
        {
            var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LittleWitchBrasil." + name);
            if (stream == null) throw new InvalidDataException("Missing resource " + name);
            return new BinaryReader(new GZipStream(stream, CompressionMode.Decompress), Encoding.UTF8);
        }
        public static string Text(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > 8 * 1024 * 1024) throw new InvalidDataException("Invalid text size");
            byte[] bytes = reader.ReadBytes(count);
            if (bytes.Length != count) throw new EndOfStreamException();
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        public TranslationData()
        {
            using (var r = Resource("strings.bin.gz"))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "LWT1") throw new InvalidDataException("Invalid tables");
                int count = r.ReadInt32();
                if (count != 25) throw new InvalidDataException("Unexpected table count");
                for (int i = 0; i < count; i++)
                {
                    string name = Text(r); int rows = r.ReadInt32();
                    if (rows < 0 || rows > 100000) throw new InvalidDataException("Invalid table length");
                    var entries = new Dictionary<long, string>();
                    for (int j = 0; j < rows; j++) entries.Add(r.ReadInt64(), Text(r));
                    Tables.Add(name, entries);
                }
            }
            using (var r = Resource("dialogue.bin.gz"))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "LWD1") throw new InvalidDataException("Invalid dialogue");
                int count = r.ReadInt32();
                if (count != 48702) throw new InvalidDataException("Unexpected dialogue count");
                for (int i = 0; i < count; i++)
                {
                    int conversation = r.ReadInt32(), entry = r.ReadInt32();
                    Dialogue.Add(DialogueKey(conversation, entry), Text(r));
                }
            }
            using (var r = Resource("quests.bin.gz"))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "LWQ1") throw new InvalidDataException("Invalid quests");
                int count = r.ReadInt32();
                if (count != 19) throw new InvalidDataException("Unexpected quest table count");
                for (int i = 0; i < count; i++)
                {
                    string name = Text(r); int rows = r.ReadInt32();
                    if (rows < 0 || rows > 100000) throw new InvalidDataException("Invalid quest count");
                    var entries = new Dictionary<int, string>();
                    for (int j = 0; j < rows; j++) entries.Add(r.ReadInt32(), Text(r));
                    Quests.Add(name, entries);
                }
            }
        }
    }
}
