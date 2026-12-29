import hashlib, sys, tempfile
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'macos'))
from Update import install, version

archive=Path('PoE2HUD-macOS.zip').resolve()
target=version(Path('dist/macOS/PoE2HUD.app'))
asset={'digest':'sha256:'+hashlib.sha256(archive.read_bytes()).hexdigest()}
with tempfile.TemporaryDirectory() as tmp:
    app=Path(tmp)/'PoE2HUD.app'
    app.mkdir()
    (app/'original').touch()
    for data,ver in [({},target),(asset,(0,0,0))]:
        try:install(app,archive,data,ver)
        except ValueError:pass
        else:raise AssertionError('Accepted mismatched archive')
        assert (app/'original').exists()
    install(app,archive,asset,target)
    assert version(app)==target
    assert (app.parent/'.PoE2HUD.app.previous/original').exists()
    print('Update tests passed')
