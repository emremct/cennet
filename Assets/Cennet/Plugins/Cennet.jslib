mergeInto(LibraryManager.library, {
  CennetIsFull: function () { return (document.fullscreenElement || document.webkitFullscreenElement) ? 1 : 0; },
  CennetCanFull: function () { var e = document.documentElement; return (e.requestFullscreen || e.webkitRequestFullscreen) && document.fullscreenEnabled !== false ? 1 : 0; },
  CennetFull: function () {
    if (document.fullscreenElement || document.webkitFullscreenElement) { (document.exitFullscreen || document.webkitExitFullscreen).call(document); return; }
    var e = document.documentElement, ask = function () { var f = e.requestFullscreen || e.webkitRequestFullscreen; return f ? f.call(e) : null; };
    // browsers only allow this right after a click or a key; if this moment has passed, the release of the same click will do
    var later = function () { var go = function () { window.removeEventListener("pointerup", go, true); window.removeEventListener("keyup", go, true); if (!document.fullscreenElement) { var q = ask(); if (q && q.catch) q.catch(function () {}); } }; window.addEventListener("pointerup", go, true); window.addEventListener("keyup", go, true); };
    var p = ask(); if (p && p.catch) p.catch(later);
  }
});
