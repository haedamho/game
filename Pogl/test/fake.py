from playwright.sync_api import sync_playwright
with sync_playwright() as p:
    b=p.chromium.launch(executable_path='/usr/bin/google-chrome',args=['--no-sandbox'])
    for name,vp,q in(('phone',(390,844),''),('land',(844,390),'?refuse'),('pc',(1280,720),'?own'),('nosave',(360,640),'?nosave')):
        c=b.new_context(viewport={'width':vp[0],'height':vp[1]},device_scale_factor=2);g=c.new_page();g.on('console',lambda m:print('  console',m.type,m.text));g.on('pageerror',lambda e:print('  ERR',e))
        g.goto('http://127.0.0.1:4330/'+q);g.wait_for_function('window.__playable',timeout=20000)
        print(name,g.evaluate('[__got,__start,__town,__head,Haedam.pass(),__log,document.querySelector("#game").width]'))
        g.evaluate('Haedam.offer("menu")');g.wait_for_timeout(300);g.screenshot(path=f'/tmp/pass_{name}.png')
        if 0:
            g.click('.buy');g.wait_for_timeout(300);print('  buy',g.evaluate('[__msgs,Haedam.pass(),document.querySelector("#pass").hidden]'))
        g.evaluate('__life(false)');g.wait_for_timeout(10);print('  end',g.evaluate('[__msgs,Haedam.size("tank"),Haedam.size("fish64")]'))
    b.close()
