// 포글에서 돌 때 바깥 페이지(window.Haedam)와 주고받는 곳. 하는 일은 모두 페이지 쪽에 있어서, 여기는 넘겨주기만 한다.
mergeInto(LibraryManager.library, {
  HaedamStart: function () { var s = window.Haedam.start(), n = lengthBytesUTF8(s) + 1, b = _malloc(n); stringToUTF8(s, b, n); return b; },
  HaedamSave: function (save, set) { window.Haedam.save(UTF8ToString(save), UTF8ToString(set)); },
  HaedamSize: function (name) { return window.Haedam.size(UTF8ToString(name)); },
  HaedamRead: function (name, to, len) { var b = window.Haedam.read(UTF8ToString(name)); if (b) HEAPU8.set(b.subarray(0, len), to); },
  HaedamWant: function (name) { window.Haedam.want(UTF8ToString(name)); },
  HaedamSound: function (name, vol) { window.Haedam.sound(UTF8ToString(name), vol); },
  HaedamLoop: function (name, vol, pitch) { window.Haedam.loop(UTF8ToString(name), vol, pitch); },
  HaedamFeel: function (kind) { window.Haedam.feel(kind); },
  HaedamPass: function () { return window.Haedam.pass(); },
  HaedamOffer: function (place) { window.Haedam.offer(UTF8ToString(place)); },
  HaedamPlayable: function () { window.Haedam.playable(); }
});
