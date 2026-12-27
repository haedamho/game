B=$1; D=/home/claude/pogl/site/unity; mkdir -p $D; cp $B/Out.loader.js $D/haedamho.loader.js; cp $B/Out.framework.js $D/haedamho.framework.js
gzip -9nc $B/Out.data > $D/haedamho.data.bin; gzip -9nc $B/Out.wasm > $D/haedamho.wasm.bin; ls -l $D
python3 /home/claude/pogl/src/strip.py
