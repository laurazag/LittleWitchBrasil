using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LittleWitchBrasil.Runtime
{
    internal sealed class RuntimeFonts
    {
        private readonly Dictionary<string, TMP_FontAsset> fonts = new Dictionary<string, TMP_FontAsset>(StringComparer.OrdinalIgnoreCase);
        private readonly List<AssetBundle> bundles = new List<AssetBundle>();
        private readonly HashSet<int> attached = new HashSet<int>();
        private bool creating;
        public int Count { get { return fonts.Count; } }
        private const string Accents = "áàâãéêíóôõúüçÁÀÂÃÉÊÍÓÔÕÚÜÇ";
        public void Load(string gameRoot)
        {
            using (var reader = TranslationData.Resource("fonts.bin.gz"))
            {
                if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "LWF1") throw new InvalidDataException("Invalid font resources");
                int count = reader.ReadInt32();
                if (count != 2) throw new InvalidDataException("Unexpected font resource count");
                for (int i = 0; i < count; i++)
                {
                    string relative = TranslationData.Text(reader);
                    string root = Path.GetFullPath(gameRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    string path = Path.GetFullPath(Path.Combine(root, relative));
                    if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Invalid font path");
                    byte[] before = reader.ReadBytes(32), after = reader.ReadBytes(32);
                    int size = reader.ReadInt32();
                    if (size < 0 || size > 64 * 1024 * 1024) throw new InvalidDataException("Invalid font delta length");
                    byte[] patch = reader.ReadBytes(size);
                    if (patch.Length != size) throw new EndOfStreamException();
                    byte[] source = File.ReadAllBytes(path);
                    if (!Matches(source, before)) throw new InvalidDataException("Font bundle is modified or from another game version: " + relative);
                    byte[] result = ApplyDelta(source, patch);
                    if (!Matches(result, after)) throw new InvalidDataException("Font reconstruction hash mismatch");
                    var bundle = AssetBundle.LoadFromMemory(result);
                    if (bundle == null) throw new InvalidDataException("Unity could not load runtime font bundle");
                    bundles.Add(bundle);
                    foreach (var native in bundle.LoadAllAssets<Font>())
                    {
                        native.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        creating = true;
                        TMP_FontAsset font;
                        try { font = TMP_FontAsset.CreateFontAsset(native, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true); }
                        finally { creating = false; }
                        if (font == null) throw new InvalidDataException("TMP could not create font: " + native.name);
                        font.name = "LittleWitchBrasil." + native.name;
                        font.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        string missing;
                        if (!font.TryAddCharacters(Accents, out missing) && !string.IsNullOrEmpty(missing))
                            throw new InvalidDataException("Missing accented glyphs in " + native.name + ": " + missing);
                        fonts[native.name] = font;
                    }
                }
            }
            foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()) Attach(font);
        }
        public void Attach(TMP_FontAsset font)
        {
            if (creating || fonts.Count == 0 || font == null || font.name.StartsWith("LittleWitchBrasil.") || !attached.Add(font.GetInstanceID())) return;
            TMP_FontAsset fallback = null;
            if (font.sourceFontFile != null) fonts.TryGetValue(font.sourceFontFile.name, out fallback);
            if (fallback == null)
            {
                foreach (var pair in fonts) if (font.name.StartsWith(pair.Key, StringComparison.OrdinalIgnoreCase)) { fallback = pair.Value; break; }
            }
            if (fallback == null) fonts.TryGetValue("Cafe24Dongdong", out fallback);
            if (fallback == null) return;
            if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(fallback)) font.fallbackFontAssetTable.Add(fallback);
        }
        private static bool Matches(byte[] data, byte[] expected)
        {
            using (var hash = SHA256.Create())
            {
                byte[] actual = hash.ComputeHash(data);
                if (actual.Length != expected.Length) return false;
                for (int i = 0; i < actual.Length; i++) if (actual[i] != expected[i]) return false;
                return true;
            }
        }
        internal static byte[] ApplyDelta(byte[] original, byte[] patch)
        {
            using (var reader = new BinaryReader(new MemoryStream(patch)))
            using (var output = new MemoryStream())
            {
                if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "LWB1") throw new InvalidDataException("Invalid font delta");
                while (true)
                {
                    int count = reader.ReadInt32();
                    if (count == 0) break;
                    if (count < 0)
                    {
                        if (count == int.MinValue || -count > patch.Length) throw new InvalidDataException("Invalid literal");
                        byte[] data = reader.ReadBytes(-count);
                        if (data.Length != -count) throw new EndOfStreamException();
                        output.Write(data, 0, data.Length);
                    }
                    else
                    {
                        int offset = reader.ReadInt32();
                        if (offset < 0 || (long)offset + count > original.Length) throw new InvalidDataException("Invalid delta reference");
                        output.Write(original, offset, count);
                    }
                    if (output.Length > 128 * 1024 * 1024) throw new InvalidDataException("Font output too large");
                }
                if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("Trailing delta data");
                return output.ToArray();
            }
        }
    }
}
