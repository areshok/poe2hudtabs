"""Run from the repository root. No live requests or user settings."""
import importlib.util
import os
from pathlib import Path
import tempfile
import time
from unittest.mock import patch

with tempfile.TemporaryDirectory() as directory, patch.object(Path,'home',return_value=Path(directory)):
    calls=[]
    def boot():
        spec=importlib.util.spec_from_file_location('hud','macos/PoE2.py')
        app=importlib.util.module_from_spec(spec)
        spec.loader.exec_module(app)
        app.leagues=lambda:['Standard','Test']
        app.prices=lambda league:(calls.append(league) or {'chaos':['Chaos',1,'Currency']},[])
        return app
    app=boot()
    assert app.market(-1)['values'] and app.priceFile.is_file()
    app=boot()
    app.market(-1)
    assert calls==['Standard']
    app.market(1)
    app.market(0)
    assert calls==['Standard','Test']
    app.permit.set()
    app.market(0)
    assert calls[-1]=='Standard' and len(calls)==3
    old=time.time()-43201
    os.utime(app.priceFile,(old,old))
    app=boot()
    app.market(-1)
    assert len(calls)==4
    app.updated['Standard']=old
    app.savePrices()
    app=boot()
    data=app.priceFile.read_bytes()
    app.leagues=lambda:None
    assert app.market(-1)['failed'] and app.market(-1)['values']
    assert app.priceFile.read_bytes()==data
    app=boot()
    app.market(-1)
    assert len(calls)==5
    app.priceFile.write_text('broken')
    assert boot().market(-1)['values'] and len(calls)==6
    print('Price cache tests passed')
