"""Build runtime-only data and font deltas from verified local translation assets.

The inputs are private development files; original game files are never copied
into the resulting package. Run with Python 3.12 + UnityPy 1.25.4.
"""
import argparse
from copy import deepcopy
import gzip
import hashlib
import io
import json
from pathlib import Path
import struct


def string(stream, text):
    data = text.encode('utf-8')
    stream.write(struct.pack('<i', len(data)))
    stream.write(data)


def delta(src, dst):
    anchors = {src[p:p+48]: p for p in range(0, len(src)-47, 512) if src[p:p+48].count(0) < 45}
    out = io.BytesIO(); out.write(b'LWB1')
    pending = i = 0
    while i+48 <= len(dst):
        p = anchors.get(dst[i:i+48])
        if p is None:
            i += 1; continue
        limit = min(len(src)-p, len(dst)-i)
        n = step = 48
        while n+step <= limit and src[p+n:p+n+step] == dst[i+n:i+n+step]:
            n += step; step *= 2
        while step > 1:
            step //= 2
            if n+step <= limit and src[p+n:p+n+step] == dst[i+n:i+n+step]: n += step
        while i > pending and p > 0 and src[p-1] == dst[i-1]:
            i -= 1; p -= 1; n += 1
        if pending < i:
            out.write(struct.pack('<i', pending-i)); out.write(dst[pending:i])
        out.write(struct.pack('<ii', n, p))
        pending = i = i+n
    if pending < len(dst):
        out.write(struct.pack('<i', pending-len(dst))); out.write(dst[pending:])
    out.write(struct.pack('<i', 0))
    return out.getvalue()


def write_texts(source, output):
    tables = json.loads((source/'strings.pt-BR.json').read_text(encoding='utf-8'))
    dialogue = json.loads((source/'dialogue.pt-BR.json').read_text(encoding='utf-8'))
    out = io.BytesIO(); out.write(b'LWT1'); out.write(struct.pack('<i', len(tables)))
    for table in tables:
        name = table['name'].removesuffix('_pt-BR')
        string(out, name); out.write(struct.pack('<i', len(table['entries'])))
        seen = set()
        for entry in table['entries']:
            key = int(entry['id']); assert key not in seen; seen.add(key)
            out.write(struct.pack('<q', key)); string(out, entry['text'])
    (output/'strings.bin.gz').write_bytes(gzip.compress(out.getvalue(), mtime=0))
    out = io.BytesIO(); out.write(b'LWD1'); out.write(struct.pack('<i', len(dialogue)))
    seen = set()
    for entry in dialogue:
        key = int(entry['conversation_id']), int(entry['entry_id'])
        assert key not in seen; seen.add(key)
        out.write(struct.pack('<ii', *key)); string(out, entry['text'])
    (output/'dialogue.bin.gz').write_bytes(gzip.compress(out.getvalue(), mtime=0))
    return len(tables), len(dialogue)


def write_fonts(originals, patched, output):
    import UnityPy
    out = io.BytesIO(); out.write(b'LWF1'); out.write(struct.pack('<i', 2))
    for filename in ('fonts_assets_all.bundle', 'localization-assets-english(en)_assets_all.bundle'):
        relative = 'LWIW_Data/StreamingAssets/aa/StandaloneWindows64/'+filename
        source = (originals/relative).read_bytes()
        environment = UnityPy.load(str(patched/filename))
        bundle = next(iter(environment.files.values()))
        key, asset = next((k, v) for k, v in bundle.files.items() if hasattr(v, 'objects'))
        index, = [o for o in asset.objects.values() if o.type.name == 'AssetBundle']
        fonts = [o for o in asset.objects.values() if o.type.name == 'Font']
        assert fonts
        metadata = index.read_typetree()
        metadata['m_Container'] = []
        metadata['m_PreloadTable'] = []
        metadata['m_AssetBundleName'] = 'littlewitchbrasil-runtime-'+filename
        for i, obj in enumerate(fonts):
            t = obj.read_typetree()
            for pointer in ('m_DefaultMaterial', 'm_Texture'):
                if pointer in t: t[pointer] = {'m_FileID': 0, 'm_PathID': 0}
            t['m_FallbackFonts'] = []
            obj.save_typetree(t)
            metadata['m_PreloadTable'].append({'m_FileID': 0, 'm_PathID': obj.path_id})
            metadata['m_Container'].append(('assets/littlewitchbrasil/'+t['m_Name'].lower()+'.ttf', {'preloadIndex': i, 'preloadSize': 1, 'asset': {'m_FileID': 0, 'm_PathID': obj.path_id}}))
        asset.objects = {o.path_id: o for o in [index, *fonts]}
        index.save_typetree(metadata)
        del bundle.files[key]
        bundle.files['CAB-'+hashlib.md5(('lwb-runtime-'+filename).encode()).hexdigest()] = asset
        target = bundle.save(packer='none')
        string(out, relative); out.write(hashlib.sha256(source).digest()); out.write(hashlib.sha256(target).digest())
        patch = delta(source, target)
        out.write(struct.pack('<i', len(patch))); out.write(patch)
        # Runtime output remains private build QA, never ship the full bundle.
        print(filename, len(fonts), 'fonts;', len(target), 'runtime bytes;', len(patch), 'delta bytes')
    (output/'fonts.bin.gz').write_bytes(gzip.compress(out.getvalue(), mtime=0))


def write_quests(patched_resources, output):
    import UnityPy
    def number(raw, pos): return struct.unpack_from('<I', raw, pos)[0]
    def text(raw, pos):
        size = number(raw, pos)
        return raw[pos+4:pos+4+size].decode('utf-8'), (pos+4+size+3)&~3
    def vector(raw, pos):
        count = number(raw, pos)
        return list(struct.unpack_from('<'+str(count)+'I', raw, pos+4)), pos+4+count*4
    tables = []
    for obj in UnityPy.load(str(patched_resources)).objects:
        if obj.type.name != 'MonoBehaviour': continue
        raw = obj.get_raw_data()
        if len(raw) < 28 or struct.unpack_from('<iq', raw, 16) != (1, 1227): continue
        name, pos = text(raw, 28)
        languages = []
        count = number(raw, pos); pos += 4
        for _ in range(count):
            value, pos = text(raw, pos); languages.append(value)
        ids, pos = vector(raw, pos)
        row_ids, pos = vector(raw, pos)
        count = number(raw, pos); pos += 4
        assert count == len(row_ids) and 'pt-BR' in languages
        pt = ids[languages.index('pt-BR')]
        entries = []
        for row_id in row_ids:
            field_name, pos = text(raw, pos)
            row_languages, pos = vector(raw, pos)
            n = number(raw, pos); pos += 4
            assert n == len(row_languages)
            values = []
            for _ in range(n):
                value, pos = text(raw, pos); values.append(value)
            if pt in row_languages: entries.append((row_id, values[row_languages.index(pt)]))
        tables.append((name, entries))
    assert len(tables) == 19
    out = io.BytesIO(); out.write(b'LWQ1'); out.write(struct.pack('<i', len(tables)))
    for name, entries in tables:
        string(out, name); out.write(struct.pack('<i', len(entries)))
        for key, value in entries:
            out.write(struct.pack('<i', key)); string(out, value)
    (output/'quests.bin.gz').write_bytes(gzip.compress(out.getvalue(), mtime=0))
    print('Built', len(tables), 'quest text tables')


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('--translation', type=Path, required=True)
    p.add_argument('--originals', type=Path, required=True)
    p.add_argument('--patched-fonts', type=Path, required=True)
    p.add_argument('--patched-resources', type=Path, required=True)
    p.add_argument('--output', type=Path, required=True)
    args = p.parse_args(); args.output.mkdir(parents=True, exist_ok=True)
    tables, fields = write_texts(args.translation, args.output)
    write_fonts(args.originals, args.patched_fonts, args.output)
    write_quests(args.patched_resources, args.output)
    print('Built', tables, 'tables and', fields, 'dialogue fields')
