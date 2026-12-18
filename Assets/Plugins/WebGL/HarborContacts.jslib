// Unity's legacy touch snapshot can omit an intermediate release when
// several contacts end between frames. Drain an ordered batch once per frame.
mergeInto(LibraryManager.library, {
  FerryPop_ReadContacts: function (target, limit) {
    var canvas = Module['canvas'];
    if (!window.PointerEvent || !canvas) return -1;
    var events = canvas.ferryContacts;
    if (!events) {
      events = canvas.ferryContacts = [];
      var active = new Set();
      function cancelAll() {
        active.clear();
        events.length = 0;
      }
      function add(event, phase) {
        var id = event.pointerId;
        if (phase === 0) {
          if (event.button !== 0) return;
          active.add(id);
          if (canvas.hasPointerCapture && !canvas.hasPointerCapture(id)) {
            try { canvas.setPointerCapture(id); } catch (_) {}
          }
        } else if (!active.has(id)) return;
        if (phase >= 3) active.delete(id);
        var rect = canvas.getBoundingClientRect();
        if (rect.width <= 0 || rect.height <= 0) return;
        // Keep the first excursion out of a cell, even on a fast drag.
        if (events.length >= limit * 4) {
          for (var k = 0; k < events.length; k += 4) {
            if (events[k + 1] === 1) { events.splice(k, 4); break; }
          }
          if (events.length >= limit * 4) { cancelAll(); return; }
        }
        events.push(id, phase, Math.round((event.clientX-rect.left)*65536/rect.width),
          Math.round((rect.bottom-event.clientY)*65536/rect.height));
      }
      canvas.addEventListener('pointerdown', function (e) { add(e,0); },true);
      canvas.addEventListener('pointermove', function (e) { add(e,1); },true);
      canvas.addEventListener('pointerup', function (e) { add(e,3); },true);
      canvas.addEventListener('pointercancel', function (e) { add(e,4); },true);
      canvas.addEventListener('lostpointercapture', function (e) { add(e,4); },true);
      window.addEventListener('blur',cancelAll);
    }
    var total = events.length / 4;
    if (total) {
      HEAP32.set(events, target >> 2);
      events.length = 0;
    }
    return total;
  }
});
