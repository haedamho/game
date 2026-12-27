// 시험용 가짜 포글
(()=>{const q=new URLSearchParams(location.search);const log=window.__log=[];let own=q.has('own');const life=[];
window.__life=v=>life.forEach(f=>f({active:v}));
window.pogl={inShell:!q.has('noshell'),env:'preview',ready:Promise.resolve(),
load:async()=>{if(q.has('nosave'))throw 1;return JSON.parse((()=>{try{return localStorage.getItem('s')}catch{return null}})()||'null')},save:async v=>{log.push(['save',JSON.stringify(v).length]);try{localStorage.setItem('s',JSON.stringify(v))}catch{}},
shop:{list:async()=>({products:[{sku:'captain_pass',name:'선장 패스',priceCoins:300,type:'permanent'}],inventory:own?[{sku:'captain_pass',qty:1}]:[]}),buy:async()=>{if(q.has('refuse'))return{ok:false,error:'cancelled'};own=true;return{ok:true}}},
audio:{play:(n,o)=>{log.push(['play',n,o.volume]);return o.loop?{volume:0,playbackRate:1,pause(){}}:undefined},stop:n=>log.push(['stop',n])},
kit:{haptic:k=>log.push(['haptic',k])},
performance:{snapshot:()=>({deviceTier:'high'}),registerSurface(c,o){const go=()=>{const r=c.getBoundingClientRect(),d=Math.min(devicePixelRatio,1.5);o.resize({width:r.width,height:r.height,pixelWidth:Math.round(r.width*d),pixelHeight:Math.round(r.height*d)})};go();new ResizeObserver(go).observe(c)},onLifecycle:f=>life.push(f),reportPlayable:()=>{log.push(['playable',Math.round(performance.now())]);window.__playable=true},reportFailure:(...a)=>log.push(['fail',...a])}}})()
