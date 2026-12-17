// The page owns the touch layout. Communicate only through this player's canvas.
mergeInto(LibraryManager.library, {
  CampusTouchPoll: function () {
    var dock = Module.canvas['campusDock'];
    return dock ? dock.poll() : -1;
  },
  CampusTouchExpand: function () {
    Module.canvas['campusDock'].expand();
  },
  CampusTouchShow: function (json) {
    Module.canvas['campusDock'].render(JSON.parse(UTF8ToString(json)));
  },
  CampusTouchPoint: function (x, y) {
    var dock = Module.canvas['campusDock'];
    var point = dock && dock.nextPoint();
    if (!point) return -1;
    HEAPF32[x >> 2] = point.x;
    HEAPF32[y >> 2] = point.y;
    return point.phase;
  }
});
