import sys
from playwright.sync_api import sync_playwright
W,H,q,out=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3],sys.argv[4]
with sync_playwright() as p:
    b=p.chromium.launch(executable_path='/usr/bin/google-chrome',args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist'])
    g=b.new_context(viewport={'width':W,'height':H},device_scale_factor=1).new_page()
    g.on('console',lambda m:print('  con',m.type,m.text[:400]));g.on('pageerror',lambda e:print('  ERR',str(e)[:600]))
    g.goto('http://127.0.0.1:4330/'+q)
    try:g.wait_for_function('window.__playable',timeout=150000)
    except Exception as e:print('no playable')
    print(g.evaluate('__log.slice(-6)'));g.wait_for_timeout(6000);g.screenshot(path=out);print(g.evaluate('__log.length'))
    b.close()
