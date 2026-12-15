# Собирает ElitePitch.unitypackage из папки Assets/ElitePitch (GUID стабильные — обновления перезаписывают файлы)
import os, tarfile, io, hashlib, sys
src = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'ElitePitch')
out = sys.argv[1] if len(sys.argv) > 1 else 'ElitePitch.unitypackage'
def guid(p): return hashlib.md5(('elitepitch:' + p).encode()).hexdigest()
with tarfile.open(out, 'w:gz') as tar:
    def add(name, data):
        ti = tarfile.TarInfo(name); ti.size = len(data); ti.mode = 0o644; tar.addfile(ti, io.BytesIO(data))
    for root, dirs, files in os.walk(src):
        dirs.sort()
        rel = os.path.relpath(root, os.path.dirname(src)).replace(os.sep, '/')
        path = 'Assets/' + rel; g = guid(path)
        add(g + '/asset.meta', f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n".encode())
        add(g + '/pathname', path.encode())
        for f in sorted(files):
            fp = path + '/' + f; g = guid(fp)
            add(g + '/asset', open(os.path.join(root, f), 'rb').read())
            meta = f"fileFormatVersion: 2\nguid: {g}\n"
            add(g + '/asset.meta', meta.encode()); add(g + '/pathname', fp.encode())
print('ok', out)
