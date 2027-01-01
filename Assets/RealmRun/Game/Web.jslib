mergeInto(LibraryManager.library, {
  // Whether the browser is letting Unity's sound out. It does not until the first touch
  RealmRunAudible__deps: ['$WEBAudio'],
  RealmRunAudible: function () { return WEBAudio.contextIsRunning ? 1 : 0; },

  // Tight, crisp web vibration patterns for the 6 Feel cues (keep in step with Feel in Core/Play/Session.cs):
  // 0 Parry, 1 Clash, 2 PerfectParry, 3 Break, 4 Hurt, 5 Boss.
  // Every pulse is at least 20 ms so weaker motors still register it, while staying short enough to feel like a tap.
  // Safari on iPhone has no navigator.vibrate. Flipping a switch-style checkbox gave a light tick on iOS 17.4–26.4
  // (best effort; Apple patched it in 26.5 and WebKit requires recent user activation).
  RealmRunFeel: function (feel) {
    try {
      var names = ['Parry', 'Clash', 'PerfectParry', 'Break', 'Hurt', 'Boss'];
      var patterns = [20, 25, [20, 35, 30], [20, 28, 40], [35, 28, 45], [30, 50, 50]];
      var name = names[feel] || String(feel);
      var pat = patterns[feel] || 20;
      if (typeof navigator.vibrate === 'function') {
        var ok = navigator.vibrate(pat);
        Module.realmRunBuzzed = (ok ? 'yes' : 'refused') + ' (' + name + ')';
        return;
      }
      var ios = /iPhone|iPad|iPod/.test(navigator.userAgent) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
      if (!ios) { Module.realmRunBuzzed = 'unsupported (' + name + ')'; return; }
      var tick = Module.realmRunTick;
      if (!tick) {
        tick = document.createElement('label');
        tick.setAttribute('aria-hidden', 'true');
        tick.style.cssText = 'position:fixed;left:-100px;top:0;width:1px;height:1px;opacity:0;pointer-events:none;overflow:hidden';
        var box = document.createElement('input'); box.type = 'checkbox'; box.setAttribute('switch', ''); box.tabIndex = -1;
        tick.appendChild(box); document.body.appendChild(tick); Module.realmRunTick = tick;
      }
      tick.click();
      if (Array.isArray(pat)) setTimeout(function () { try { tick.click(); } catch (e) { } }, pat[0] + pat[1]);
      Module.realmRunBuzzed = 'tried the switch tick (' + name + ')';
    } catch (e) { Module.realmRunBuzzed = 'failed: ' + e; }
  },

  // What stands in the way of a buzz, for the dev menu
  RealmRunBuzzStatus__deps: ['$lengthBytesUTF8', '$stringToUTF8'],
  RealmRunBuzzStatus: function () {
    var n = navigator;
    var ios = /iPhone|iPad|iPod/.test(n.userAgent) || (n.platform === 'MacIntel' && n.maxTouchPoints > 1);
    var s = typeof n.vibrate === 'function' ? 'Browser can vibrate' : ios ? 'iOS: no vibrate, best-effort switch tick only' : 'This browser cannot vibrate';
    if (n.userActivation) s += n.userActivation.hasBeenActive ? '. Page touched' : '. Page not touched yet, so it may refuse';
    s += '. Last: ' + (Module.realmRunBuzzed || 'none yet');
    var size = lengthBytesUTF8(s) + 1, buf = _malloc(size); stringToUTF8(s, buf, size); return buf;
  },
});
