mergeInto(LibraryManager.library, {
  // Whether the browser is letting Unity's sound out. It does not until the first touch
  RealmRunAudible__deps: ['$WEBAudio'],
  RealmRunAudible: function () { return WEBAudio.contextIsRunning ? 1 : 0; },
});
