import http.server,sys,os
S='/home/claude/pogl/site';T='/home/claude/pogl/test'
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s,*a,**k):super().__init__(*a,directory=S,**k)
    def do_GET(s):
        p=s.path.split('?')[0]
        if p in('/','/index.html'):
            b=open(S+'/index.html',encoding='utf8').read().replace('<head>','<head><script src="/__mock.js"></script>').encode();s.send_response(200);s.send_header('Content-Type','text/html; charset=utf-8');s.send_header('Content-Length',str(len(b)));s.end_headers();s.wfile.write(b);return
        if p=='/frame':
            b=b'<body style="margin:0"><iframe id=f sandbox="allow-scripts allow-pointer-lock" style="border:0;width:100vw;height:100vh" src="/?'+s.path.split('?')[-1].encode()+b'"></iframe>';s.send_response(200);s.send_header('Content-Type','text/html');s.end_headers();s.wfile.write(b);return
        if p=='/srcdoc':
            import html
            d=open(S+'/index.html',encoding='utf8').read().replace('<head>','<head><base href="http://127.0.0.1:4330/"><script src="/__mock.js"></script>')
            b=('<body style="margin:0"><iframe sandbox="allow-scripts allow-pointer-lock" style="border:0;width:100vw;height:100vh" srcdoc="'+html.escape(d,True)+'"></iframe>').encode();s.send_response(200);s.send_header('Content-Type','text/html; charset=utf-8');s.end_headers();s.wfile.write(b);return
        if p=='/__mock.js':
            b=open(T+'/mock.js','rb').read();s.send_response(200);s.send_header('Content-Type','text/javascript');s.end_headers();s.wfile.write(b);return
        f=T+p
        if p.startswith('/unity/') and not os.path.exists(S+p) and os.path.exists(f):
            b=open(f,'rb').read();s.send_response(200);s.send_header('Content-Type','text/javascript' if p.endswith('.js') else 'application/octet-stream');s.end_headers();s.wfile.write(b);return
        super().do_GET()
    def end_headers(s):
        s.send_header('Access-Control-Allow-Origin','*');super().end_headers()
    def log_message(s,*a):pass
http.server.ThreadingHTTPServer(('127.0.0.1',4330),H).serve_forever()
