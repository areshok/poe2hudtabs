"""Run in a separate process, outside the capture and pricing loops."""
import hashlib, json, os, plistlib, re, subprocess, sys, tempfile, zipfile
from pathlib import Path

REPO = 'areshok/poe2hudtabs'
NAME = 'PoE2HUD-macOS.zip'
APP = Path(__file__).resolve().parents[2]

def version(app):
    info = plistlib.loads((app/'Contents/Info.plist').read_bytes())
    if info['CFBundleIdentifier'] != 'local.poe2hud.menubar':
        raise ValueError('Неверный идентификатор приложения')
    return tuple(map(int, info['CFBundleShortVersionString'].split('.')))

def fetch(url, dest):
    return subprocess.check_output(['/usr/bin/curl','-sSL','--proto','=https','--max-time','180',
        '--max-filesize','33554432','-A','PoE2HUD/1.15','-o',str(dest),'-w','%{http_code}',url])

def install(app, archive, asset, target):
    if 'sha256:'+hashlib.sha256(archive.read_bytes()).hexdigest()!=asset.get('digest'):
        raise ValueError('Ошибка SHA-256')
    with zipfile.ZipFile(archive) as z:
        if sum(i.file_size for i in z.infolist())>64000000 or any(
            Path(i.filename).is_absolute() or '..' in Path(i.filename).parts or
            (i.external_attr>>16)&0o170000==0o120000 for i in z.infolist()):
            raise ValueError('Некорректный архив')
    with tempfile.TemporaryDirectory(dir=app.parent,prefix='.hud-') as tmp:
        subprocess.run(['/usr/bin/ditto','-x','-k',archive,tmp],check=True)
        new=Path(tmp)/'PoE2HUD.app'
        if version(new)!=target or not os.access(new/'Contents/MacOS/PoE2HUD',os.X_OK):
            raise ValueError('Версия файла не совпадает')
        subprocess.run(['/usr/bin/codesign','--verify','--deep','--strict',new],check=True)
        # Keep the last working bundle until the next successful installation.
        backup=app.with_name('.'+app.name+'.previous')
        if backup.exists():
            if version(backup)>version(app):raise ValueError('Проверьте резервную копию')
            backup.rename(Path(tmp)/'previous')
        app.rename(backup)
        try:new.rename(app)
        except OSError:
            backup.rename(app)
            raise

def check():
    with tempfile.TemporaryDirectory() as tmp:
        meta=Path(tmp)/'release.json'
        status=fetch(f'https://api.github.com/repos/{REPO}/releases/latest',meta)
        if status==b'404':return 'Релиз ещё не опубликован'
        if status!=b'200':raise ValueError('GitHub · HTTP '+status.decode())
        release=json.loads(meta.read_bytes())
        tag=release['tag_name']
        if not re.fullmatch(r'v[0-9]+\.[0-9]+\.[0-9]+',tag):raise ValueError('Неизвестный формат версии')
        target=tuple(map(int,tag[1:].split('.')))
        if target<=version(APP):return 'Установлена актуальная версия'
        asset=next(a for a in release['assets'] if a['name']==NAME)
        archive=Path(tmp)/NAME
        if fetch(f'https://github.com/{REPO}/releases/download/{tag}/{NAME}',archive)!=b'200':
            raise ValueError('Ошибка загрузки архива')
        install(APP,archive,asset,target)
        return 'restart'

if __name__=='__main__':
    try:print(check())
    except PermissionError:print('Нет прав на замену .app в этой папке')
    except ValueError as exc:print(str(exc)[:80])
    except Exception:print('Ошибка обновления · повторите позже')
