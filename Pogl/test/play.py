import sys,json
from playwright.sync_api import sync_playwright
W,H,q,pre=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3],sys.argv[4]
save={"version":1,"save":{"version":1,"tut":100,"lv":12,"xp":10,"gold":5000,"rod":5,"boat":5,"dur":20,"spot":1,"sel":1,"baits":[0,3,1,0],"bag":[{"n":5,"l":30,"trip":False},{"n":12,"l":25,"trip":False}],"tanks":[{"cap":10,"f":[{"n":i,"l":30} for i in (1,3,8,20)]}]},"set":"snd=2;mus=2"}
steps=json.loads(sys.argv[5])
with sync_playwright() as p:
    b=p.chromium.launch(executable_path='/usr/bin/google-chrome',args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist'])
    c=b.new_context(viewport={'width':W,'height':H},device_scale_factor=1);g=c.new_page()
    g.on('console',lambda m:print('  con',m.type,m.text[:300]) if m.type in('error',) or '해담호' in m.text or 'xception' in m.text else None);g.on('pageerror',lambda e:print('  ERR',str(e)[:900]))
    g.add_init_script("if(!localStorage.s)localStorage.s="+json.dumps(json.dumps(save)))
    g.goto('http://127.0.0.1:4330/'+q);g.wait_for_function('window.__playable',timeout=100000);g.wait_for_timeout(2500)
    for i,s in enumerate(steps):
        if s[0]=='js':print('  js',g.evaluate(s[1]))
        elif s[0]=='buy':g.click('.buy')
        elif s[0]=='down':g.keyboard.down(s[1])
        elif s[0]=='up':g.keyboard.up(s[1])
        elif s[0]=='w':g.wait_for_timeout(s[1])
        elif s[0]=='shot':g.screenshot(path=f'/tmp/{pre}_{s[1]}.png')
        else:
            g.mouse.move(s[0],s[1]);g.mouse.down();g.wait_for_timeout(700);g.mouse.up();g.wait_for_timeout(1500)
    b.close()
