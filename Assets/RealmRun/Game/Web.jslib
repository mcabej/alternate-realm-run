mergeInto(LibraryManager.library, {
  // Whether the browser is letting Unity's sound out. It does not until the first touch
  RealmRunAudible__deps: ['$WEBAudio'],
  RealmRunAudible: function () { return WEBAudio.contextIsRunning ? 1 : 0; },

  // Tight, crisp web vibration patterns for the 6 Feel cues:
  // 0 Parry, 1 Clash, 2 PerfectParry, 3 Break, 4 Hurt, 5 Boss.
  // Kept short so they feel like physical taps rather than a buzzing phone notification.
  // Safari on iPhone has no navigator.vibrate; iOS 18+ gives a light tick when a switch-style checkbox is clicked.
  RealmRunFeel: function (feel) {
    try {
      var names = ['Parry', 'Clash', 'PerfectParry', 'Break', 'Hurt', 'Boss'];
      var patterns = [16, 24, [16, 35, 28], [18, 28, 38], [32, 28, 44], [30, 50, 50]];
      var name = names[feel] || String(feel);
      var pat = patterns[feel] || 18;
      if (typeof navigator.vibrate === 'function') {
        var ok = navigator.vibrate(pat);
        Module.realmRunBuzzed = (ok ? 'yes' : 'refused') + ' (' + name + ')';
        return;
      }
      if (!/iPhone|iPad|iPod/.test(navigator.userAgent) && !(navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1)) return;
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
      Module.realmRunBuzzed = 'ticked (' + name + ')';
    } catch (e) { Module.realmRunBuzzed = 'failed: ' + e; }
  },

  // What stands in the way of a buzz, for the dev menu
  RealmRunBuzzStatus__deps: ['$lengthBytesUTF8', '$stringToUTF8'],
  RealmRunBuzzStatus: function () {
    var n = navigator, s = typeof n.vibrate === 'function' ? 'Browser can vibrate' : /iPhone|iPad|iPod/.test(n.userAgent) ? 'iPhone: no vibrate, only the switch tick' : 'This browser cannot vibrate';
    if (n.userActivation) s += n.userActivation.hasBeenActive ? '. Page touched' : '. Page not touched yet, so it may refuse';
    s += '. Last: ' + (Module.realmRunBuzzed || 'none yet');
    var size = lengthBytesUTF8(s) + 1, buf = _malloc(size); stringToUTF8(s, buf, size); return buf;
  },
});
