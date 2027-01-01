mergeInto(LibraryManager.library, {
  // Whether the browser is letting Unity's sound out. It does not until the first touch
  RealmRunAudible__deps: ['$WEBAudio'],
  RealmRunAudible: function () { return WEBAudio.contextIsRunning ? 1 : 0; },

  // A short buzz. Android browsers have navigator.vibrate, and it works once the player has touched the page.
  // Safari on iPhone has no vibrate at all, but since iOS 18 flipping a switch-style checkbox gives one light tick, so use that there.
  // It cannot be made longer or stronger, and Apple may stop it at any time; anywhere else it does nothing
  RealmRunBuzz: function (ms) {
    try {
      if (typeof navigator.vibrate === 'function') {
        var ok = navigator.vibrate(ms);
        Module.realmRunBuzzed = (ok ? 'yes' : 'refused') + ' (' + ms + 'ms)';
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
      tick.click(); Module.realmRunBuzzed = 'ticked';
    } catch (e) { Module.realmRunBuzzed = 'failed: ' + e; }
  },

  RealmRunBuzzTwice: function (first, gap, second) {
    try {
      if (typeof navigator.vibrate === 'function') {
        var ok = navigator.vibrate([first, gap, second]);
        Module.realmRunBuzzed = (ok ? 'yes' : 'refused') + ' (' + first + '+' + second + 'ms)';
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
      setTimeout(function () { try { tick.click(); } catch (e) { } }, first + gap);
      Module.realmRunBuzzed = 'ticked x2';
    } catch (e) { Module.realmRunBuzzed = 'failed: ' + e; }
  },

  // What stands in the way of a buzz, for the dev menu
  RealmRunBuzzStatus__deps: ['$lengthBytesUTF8', '$stringToUTF8'],
  RealmRunBuzzStatus: function () {
    var n = navigator, s = typeof n.vibrate === 'function' ? 'Browser can vibrate' : /iPhone|iPad|iPod/.test(n.userAgent) ? 'iPhone: no vibrate, only the switch tick' : 'This browser cannot vibrate';
    if (n.userActivation) s += n.userActivation.hasBeenActive ? '. Page touched' : '. Page not touched yet, so it may refuse';
    s += '. Last buzz: ' + (Module.realmRunBuzzed || 'none yet');
    var size = lengthBytesUTF8(s) + 1, buf = _malloc(size); stringToUTF8(s, buf, size); return buf;
  },
});
