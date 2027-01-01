mergeInto(LibraryManager.library, {
  // Whether the browser is letting Unity's sound out. It does not until the first touch
  RealmRunAudible__deps: ['$WEBAudio'],
  RealmRunAudible: function () { return WEBAudio.contextIsRunning ? 1 : 0; },

  // A short buzz. Android browsers have navigator.vibrate, and it works once the player has touched the page.
  // Safari on iPhone has no vibrate at all, but since iOS 18 flipping a switch-style checkbox gives one light tick, so use that there.
  // It cannot be made longer or stronger, and Apple may stop it at any time; anywhere else it does nothing
  RealmRunBuzz: function (ms) {
    try {
      if (typeof navigator.vibrate === 'function') { navigator.vibrate(ms); return; }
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
    } catch (e) { }
  },
});
